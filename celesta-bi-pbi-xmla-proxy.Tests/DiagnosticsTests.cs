using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

public class DiagnosticsTests
{
    [Fact]
    public async Task Request_id_header_present_on_501()
    {
        var sut = new Function();
        var context = HttpContextFactory.CreateContext(method: "GET");

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status501NotImplemented);
        context.Response.Headers.TryGetValue("x-request-id", out var requestId).Should().BeTrue();
        Guid.TryParse(requestId.ToString(), out _).Should().BeTrue("the request id should be a GUID");
    }

    [Fact]
    public async Task Request_id_header_present_on_validation_400()
    {
        var sut = new Function();
        var headers = HttpContextFactory.BuildRequiredHeaders();
        headers.Remove("x-pbi-client-secret");
        var context = HttpContextFactory.CreateContext(
            method: "POST",
            body: """{ "queries": [ { "query": "EVALUATE ROW(\"A\", 1)" } ] }""",
            headers: headers);

        await sut.HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.Headers.TryGetValue("x-request-id", out var requestId).Should().BeTrue();
        Guid.TryParse(requestId.ToString(), out _).Should().BeTrue("the request id should be a GUID");
    }

    [Fact]
    public async Task Validation_path_emits_warning_structured_log()
    {
        // Parallelism is disabled via xunit.runner.json, so swapping Console.Out is safe.
        var sut = new Function();
        var headers = HttpContextFactory.BuildRequiredHeaders();
        headers.Remove("x-pbi-tenant-id");
        var context = HttpContextFactory.CreateContext(
            method: "POST",
            body: """{ "queries": [ { "query": "EVALUATE ROW(\"A\", 1)" } ] }""",
            headers: headers);

        var originalOut = Console.Out;
        using var captured = new StringWriter();
        Console.SetOut(captured);
        try
        {
            await sut.HandleAsync(context);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var output = captured.ToString();
        output.Should().Contain("\"severity\":\"WARNING\"");
        output.Should().Contain("\"phase\":\"body_parse\"");
    }

    [Fact]
    public async Task Exception_without_a_message_is_logged_by_its_type()
    {
        var output = await LogWhenOpen(_ => throw new NoMessageException());

        output.Should().Contain("\"exceptionMessage\":\"NoMessageException\"");
    }

    [Theory]
    [InlineData(1000, "")]
    [InlineData(1001, "...")]
    public async Task Exception_message_is_cut_at_1000_characters_in_the_log(int length, string ending)
    {
        var output = await LogWhenOpen(_ => throw new InvalidOperationException(new string('a', length)));

        output.Should().Contain($"\"exceptionMessage\":\"{new string('a', 1000)}{ending}\"");
    }

    [Fact]
    public async Task Response_that_cannot_be_written_keeps_its_status()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => throw new InvalidOperationException("boom"));
        var context = HttpContextFactory.CreateValidPostContext();
        context.Response.Body = new MemoryStream([], writable: false);

        await new Function(fake.AsFactory()).HandleAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }

    private static Task<string> LogWhenOpen(Func<int, Exception?> onOpen)
    {
        var sut = new Function(new FakeXmlaConnection(onOpen).AsFactory());
        return ConsoleCapture.RunAsync(() => sut.HandleAsync(HttpContextFactory.CreateValidPostContext()));
    }

    private sealed class NoMessageException : Exception
    {
        public NoMessageException()
        {
        }

        public NoMessageException(string message) : base(message)
        {
        }

        public NoMessageException(string message, Exception inner) : base(message, inner)
        {
        }

        public override string Message => null!;
    }
}
