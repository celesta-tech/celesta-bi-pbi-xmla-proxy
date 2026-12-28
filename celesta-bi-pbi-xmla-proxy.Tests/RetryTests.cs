using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

/// <summary>
/// Retry behaviour, driven black-box through HandleAsync with a fake connection whose Open()
/// fails in controlled ways. (MaxAttempts is forced to 3 with 1s backoff by TestEnvironment.)
/// </summary>
public class RetryTests
{
    [Fact]
    public async Task Dependency_cancellation_retries_then_succeeds()
    {
        // A dependency-side cancellation (caller token NOT aborted) is transient: fail twice, then succeed.
        var fake = new FakeXmlaConnection(
            onOpen: attempt => attempt <= 2 ? new TaskCanceledException("A task was canceled.") : null);
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        fake.OpenCalls.Should().Be(3);
    }

    [Fact]
    public async Task Transient_failure_exhausts_retries_and_returns_504()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => new TimeoutException("always times out"));
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        fake.OpenCalls.Should().Be(3);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_retried_and_returns_499()
    {
        // Even though the failure would be transient, a caller-aborted request must not retry.
        var fake = new FakeXmlaConnection(onOpen: _ => new TimeoutException("would be transient"));
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();
        context.RequestAborted = new CancellationToken(canceled: true);

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(499);
        fake.OpenCalls.Should().Be(0); // the loop-top guard throws before the operation runs
    }

    [Fact]
    public async Task Non_transient_open_error_is_not_retried_and_returns_500()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => new InvalidOperationException("boom"));
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        fake.OpenCalls.Should().Be(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 3)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 3)]
    [InlineData(HttpStatusCode.NotFound, 1)]
    [InlineData(null, 1)]
    public async Task Http_failure_is_retried_only_on_a_transient_status(HttpStatusCode? status, int expectedOpens)
    {
        var fake = new FakeXmlaConnection(onOpen: _ => throw new HttpRequestException("refused", null, status));
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status502BadGateway);
        fake.OpenCalls.Should().Be(expectedOpens);
    }

    [Theory]
    [InlineData("The request was throttled.", 3)]
    [InlineData("The server answered 503.", 3)]
    [InlineData("The server answered 5030.", 1)]
    [InlineData("The model does not exist.", 1)]
    public async Task Xmla_failure_is_retried_only_on_a_transient_message(string message, int expectedOpens)
    {
        var fake = new FakeXmlaConnection(onOpen: _ => throw new XmlaException(message, null!));
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status502BadGateway);
        fake.OpenCalls.Should().Be(expectedOpens);
    }

    [Fact]
    public async Task Transient_query_failure_is_retried_on_the_same_connection()
    {
        var executions = 0;
        var fake = new FakeXmlaConnection(onExecuteReader: () => ++executions < 3 ? throw new IOException("reset") : null);
        var sut = new Function(fake.AsFactory());
        var context = HttpContextFactory.CreateValidPostContext();

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        executions.Should().Be(3);
        fake.OpenCalls.Should().Be(1);
    }

    [Fact]
    public async Task Invalid_backoff_entry_is_skipped()
    {
        // TestEnvironment sets "1,not-a-number,1": both delays are the valid one second, not the 5s default.
        var fake = new FakeXmlaConnection(onOpen: _ => throw new TimeoutException("always times out"));
        var sut = new Function(fake.AsFactory());

        var output = await ConsoleCapture.RunAsync(() => sut.HandleAsync(HttpContextFactory.CreateValidPostContext()));

        Regex.Matches(output, @"retrying in 1[.,]\ds").Should().HaveCount(2);
    }
}
