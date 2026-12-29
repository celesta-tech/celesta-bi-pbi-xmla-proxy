using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

/// <summary>
/// How long a request may take: one attempt at each step, whatever the failure.
/// </summary>
public class TimeLimitTests
{
    public static TheoryData<Exception, int> PassingFailures => new()
    {
        { new TimeoutException("timed out"), StatusCodes.Status504GatewayTimeout },
        { new TaskCanceledException("A task was canceled."), StatusCodes.Status504GatewayTimeout },
        { new IOException("connection reset"), StatusCodes.Status502BadGateway },
        { new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable), StatusCodes.Status502BadGateway },
    };

    [Theory]
    [MemberData(nameof(PassingFailures))]
    public async Task Failed_connection_is_tried_once(Exception failure, int expectedStatus)
    {
        var fake = new FakeXmlaConnection(onOpen: _ => failure);
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatus);
        fake.OpenCalls.Should().Be(1);
    }

    [Theory]
    [MemberData(nameof(PassingFailures))]
    public async Task Failed_query_is_tried_once(Exception failure, int expectedStatus)
    {
        var executions = 0;
        var fake = new FakeXmlaConnection(onExecuteReader: () =>
        {
            executions++;
            return failure;
        });
        var context = HttpContextFactory.CreateValidPostContext();

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(expectedStatus);
        executions.Should().Be(1);
    }

    [Fact]
    public async Task Throttled_connection_is_tried_once_and_returns_502()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => new XmlaException("The request was throttled.", null!));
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
            return new XmlaModelQueryException("The request was throttled.", null!);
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
}
