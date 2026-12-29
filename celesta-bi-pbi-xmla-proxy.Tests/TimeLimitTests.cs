using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

/// <summary>
/// How long a request may take: one attempt at each step, and one limit for all of them.
/// </summary>
public class TimeLimitTests
{
    // Long enough for a healthy conversation with the stand-in, short enough for the suite.
    private static readonly TimeSpan ShortLimit = TimeSpan.FromSeconds(1);

    // What a request may take over its limit on a busy machine, well under the time a hang would last.
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(3);

    public static TheoryData<Action, int> PassingFailures => new()
    {
        { () => throw new TimeoutException("timed out"), StatusCodes.Status504GatewayTimeout },
        { () => throw new TaskCanceledException("A task was canceled."), StatusCodes.Status504GatewayTimeout },
        { () => throw new IOException("connection reset"), StatusCodes.Status502BadGateway },
        { () => throw new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable), StatusCodes.Status502BadGateway },
    };

    [Theory]
    [MemberData(nameof(PassingFailures))]
    public async Task Failed_connection_is_tried_once(Action fail, int expectedStatus)
    {
        var fake = new FakeXmlaConnection(onOpen: _ =>
        {
            fail();
            return null;
        });
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatus);
        fake.OpenCalls.Should().Be(1);
    }

    [Theory]
    [MemberData(nameof(PassingFailures))]
    public async Task Failed_query_is_tried_once(Action fail, int expectedStatus)
    {
        var executions = 0;
        var fake = new FakeXmlaConnection(onExecuteReader: () =>
        {
            executions++;
            fail();
            return null;
        });
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatus);
        executions.Should().Be(1);
    }

    [Fact]
    public async Task Throttled_connection_is_tried_once_and_returns_502()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => throw new XmlaException("The request was throttled.", null!));
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status502BadGateway);
        fake.OpenCalls.Should().Be(1);
    }

    [Fact]
    public async Task Throttled_query_is_tried_once_and_returns_400()
    {
        var executions = 0;
        var fake = new FakeXmlaConnection(onExecuteReader: () =>
        {
            executions++;
            throw new XmlaModelQueryException("The request was throttled.", null!);
        });
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        executions.Should().Be(1);
    }

    [Fact]
    public async Task Request_the_caller_already_left_opens_nothing_and_returns_499()
    {
        var fake = new FakeXmlaConnection();
        var context = HttpContextFactory.CreateValidPostContext();
        context.RequestAborted = new CancellationToken(canceled: true);

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(499);
        fake.OpenCalls.Should().Be(0);
    }

    [Theory]
    [InlineData(Trouble.NoAnswerToOpen)]
    [InlineData(Trouble.NoAnswerToQuery)]
    [InlineData(Trouble.NoAnswerAfterRow)]
    public async Task Hang_returns_504_within_the_limit_and_drops_the_connection(Trouble hang)
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows(""), hang);
        var context = HttpContextFactory.CreateValidPostContext();
        context.Request.Headers["x-pbi-xmla-endpoint"] = server.Endpoint;

        var elapsed = await TimeAsync(new Function(new AdomdXmlaConnectionFactory(), ShortLimit), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        elapsed.Should().BeGreaterThan(ShortLimit * 0.9).And.BeLessThan(ShortLimit + Slack);
        // Where disposing cannot end the call, the client's own limit does, 5 seconds after the function's.
        await server.Dropped.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData(false, StatusCodes.Status200OK, "\"A\":\"1\"")]
    [InlineData(true, StatusCodes.Status400BadRequest, "ModelQueryExecutionError")]
    public async Task Close_that_hangs_keeps_the_answer_within_the_limit(bool refused, int status, string answer)
    {
        using var server = new XmlaStandIn(
            refused ? XmlaStandIn.Fault : XmlaStandIn.Rows("<row><A>1</A></row>"), Trouble.NoAnswerToClose);
        var context = HttpContextFactory.CreateValidPostContext();
        context.Request.Headers["x-pbi-xmla-endpoint"] = server.Endpoint;

        var elapsed = await TimeAsync(new Function(new AdomdXmlaConnectionFactory(), ShortLimit), context);

        context.Response.StatusCode.Should().Be(status);
        (await HttpContextFactory.ReadResponseBodyAsync(context)).Should().Contain(answer);
        elapsed.Should().BeGreaterThan(ShortLimit * 0.9).And.BeLessThan(ShortLimit + Slack);
    }

    [Fact]
    public async Task Power_bi_is_told_to_stop_a_query_5_seconds_after_the_limit()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows("<row><A>1</A></row>"));
        var context = HttpContextFactory.CreateValidPostContext();
        context.Request.Headers["x-pbi-xmla-endpoint"] = server.Endpoint;

        await new Function().HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        server.Queries.Should().ContainSingle().Which.Should().Contain("<Timeout>55</Timeout>");
    }

    [Fact]
    public async Task Queries_that_together_pass_the_limit_return_504()
    {
        var fake = new FakeXmlaConnection(onExecuteReader: () =>
        {
            Thread.Sleep(ShortLimit * 0.4);
            return null;
        });
        var context = HttpContextFactory.CreateContext(
            method: "POST",
            body: """{ "queries": [ { "query": "A" }, { "query": "B" }, { "query": "C" }, { "query": "D" }, { "query": "E" } ] }""",
            headers: HttpContextFactory.BuildRequiredHeaders());

        await new Function(fake.AsFactory(), ShortLimit).HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        // The query running when the limit passes is the last one: nothing more is sent to Power BI.
        await Task.Delay(ShortLimit * 1.5);
        fake.CreateCommandCalls.Should().BeLessThan(5);
    }

    [Fact]
    public async Task Request_after_three_that_hang_gets_its_own_answer()
    {
        using var hang = new ManualResetEventSlim();
        var onPool = false;
        var stuck = new FakeXmlaConnection(onOpen: _ =>
        {
            onPool |= Thread.CurrentThread.IsThreadPoolThread;
            hang.Wait();
            return null;
        });
        for (var i = 0; i < 3; i++)
        {
            var givenUp = HttpContextFactory.CreateValidPostContext();
            await TimeAsync(new Function(stuck.AsFactory(), TimeSpan.FromMilliseconds(100)), givenUp);
            givenUp.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        }

        var healthy = new FakeXmlaConnection(rows: [new Dictionary<string, object> { ["Mine"] = 7 }]);
        var context = HttpContextFactory.CreateValidPostContext();
        await TimeAsync(new Function(healthy.AsFactory(), ShortLimit), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        (await HttpContextFactory.ReadResponseBodyAsync(context)).Should().Contain("\"Mine\":7");
        stuck.OpenCalls.Should().Be(3);
        onPool.Should().BeFalse("calls that hang on the pool would delay the timer that answers");
        hang.Set();
    }

    [Fact]
    public async Task Connection_that_opens_after_the_limit_is_disposed_and_sent_no_query()
    {
        using var hang = new ManualResetEventSlim();
        using var disposals = new SemaphoreSlim(0);
        var fake = new FakeXmlaConnection(
            onOpen: _ =>
            {
                hang.Wait();
                return null;
            },
            onDispose: () => disposals.Release());
        await TimeAsync(
            new Function(fake.AsFactory(), TimeSpan.FromMilliseconds(100)), HttpContextFactory.CreateValidPostContext());
        (await disposals.WaitAsync(Slack)).Should().BeTrue("the connection is disposed when the limit passes");

        hang.Set();

        (await disposals.WaitAsync(Slack)).Should().BeTrue("one that opened since is disposed too");
        fake.CreateCommandCalls.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Clean_up_that_fails_or_hangs_does_not_change_the_answer(bool fails)
    {
        using var hang = new ManualResetEventSlim();
        var fake = new FakeXmlaConnection(
            onExecuteReader: () =>
            {
                hang.Wait();
                return null;
            },
            onDispose: () =>
            {
                if (fails)
                {
                    throw new IOException("already closed");
                }

                hang.Wait();
            });
        var context = HttpContextFactory.CreateValidPostContext();

        var elapsed = await TimeAsync(new Function(fake.AsFactory(), ShortLimit), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        elapsed.Should().BeLessThan(ShortLimit + Slack);
        hang.Set();
    }

    [Fact]
    public async Task Clean_up_that_fails_after_a_good_answer_keeps_it()
    {
        var fake = new FakeXmlaConnection(onDispose: () => throw new IOException("already closed"));
        var context = HttpContextFactory.CreateValidPostContext();

        await TimeAsync(new Function(fake.AsFactory(), ShortLimit), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        fake.Disposed.Should().BeTrue();
    }

    [Fact]
    public async Task Caller_that_leaves_during_a_hang_returns_499_before_the_limit()
    {
        using var hang = new ManualResetEventSlim();
        using var caller = new CancellationTokenSource();
        var fake = new FakeXmlaConnection(onOpen: _ =>
        {
            caller.Cancel();
            hang.Wait();
            return null;
        });
        var context = HttpContextFactory.CreateValidPostContext();
        context.RequestAborted = caller.Token;

        var elapsed = await TimeAsync(new Function(fake.AsFactory(), TimeSpan.FromSeconds(30)), context);

        context.Response.StatusCode.Should().Be(499);
        elapsed.Should().BeLessThan(Slack);
        hang.Set();
    }

    private static async Task<TimeSpan> TimeAsync(Function sut, HttpContext context)
    {
        var watch = Stopwatch.StartNew();
        // A hang that nothing stops fails the test in place of blocking the suite.
        await Task.Run(() => sut.HandleAsync(context)).WaitAsync(TimeSpan.FromSeconds(8));
        return watch.Elapsed;
    }
}
