using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

/// <summary>
/// What an operator reads: the fields of each line, and what never appears in one.
/// </summary>
public class LogTests
{
    private const string Common = "severity,message,requestId,phase";
    private const string Valid = "severity,message,requestId,workspace,dataset,accountCode,phase";

    // From: printf %s 'user@example.com' | openssl dgst -sha256 -hmac 'client-secret'
    private const string UserCode = "bfef818fa3bd";

    [Fact]
    public async Task Successful_request_logs_its_queries_and_times()
    {
        var context = CreateContext(user: "user@example.com", queries: 2);

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        lines.Select(Shape).Should().Equal(
            $"INFO handler_entry {Common}",
            $"INFO body_parse {Valid}",
            $"INFO connection_open {Valid},durationMs",
            $"INFO query_execution {Valid},operationName,queryNumber,durationMs",
            $"INFO query_execution {Valid},operationName,queryNumber,durationMs",
            $"INFO connection_close {Valid},durationMs",
            $"INFO response {Valid},durationMs");
        lines.Skip(1).Should().OnlyContain(line =>
            Text(line, "workspace") == "workspace"
            && Text(line, "dataset") == "dataset-name"
            && Text(line, "accountCode") == UserCode);
        lines.Where(line => Text(line, "phase") == "query_execution").Select(line => line.GetProperty("queryNumber").GetInt32())
            .Should().Equal(1, 2);
        lines.Select(line => Text(line, "requestId")).Distinct().Should().Equal(context.Response.Headers["x-request-id"].ToString());
    }

    [Fact]
    public async Task Refused_query_is_logged_with_its_number_and_the_message()
    {
        var calls = 0;
        var fake = new FakeXmlaConnection(
            onExecuteReader: () => ++calls == 2 ? throw new XmlaModelQueryException("bad query", null!) : null);

        var lines = await LogOf(fake.AsFactory(), CreateContext(queries: 2));

        var refused = lines.Single(line => Text(line, "severity") == "WARNING");
        Shape(refused).Should().Be(
            "WARNING query_execution severity,message,requestId,workspace,dataset,phase,operationName,queryNumber,durationMs,exceptionType,exceptionMessage");
        refused.GetProperty("queryNumber").GetInt32().Should().Be(2);
        Text(refused, "exceptionMessage").Should().Be("bad query");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_that_fails_or_hangs_is_logged_with_the_step(bool fails)
    {
        using var hang = new ManualResetEventSlim();
        using var disposals = new SemaphoreSlim(0);
        var fake = new FakeXmlaConnection(
            onClose: () =>
            {
                if (fails)
                {
                    throw new IOException("reset");
                }

                hang.Wait();
            },
            onDispose: () => disposals.Release());
        var sut = new Function(fake.AsFactory(), TimeSpan.FromMilliseconds(300));
        var context = CreateContext(user: "user@example.com");

        var lines = Parse(await ConsoleCapture.RunAsync(() => sut.HandleAsync(context)));

        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        lines.TakeLast(2).Select(Shape).Should().Equal(
            $"WARNING connection_close {Valid},durationMs,exceptionType,exceptionMessage",
            $"INFO response {Valid},durationMs");
        Text(lines[^2], "exceptionType").Should().Be(fails ? "System.IO.IOException" : "System.TimeoutException");
        (await disposals.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeTrue("the connection is disposed all the same");
        hang.Set();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hang_is_logged_with_the_step_and_nothing_follows_it(bool refused)
    {
        using var hang = new ManualResetEventSlim();
        using var disposals = new SemaphoreSlim(0);
        var fake = new FakeXmlaConnection(
            onExecuteReader: () =>
            {
                hang.Wait();
                if (refused)
                {
                    throw new XmlaModelQueryException("too late", null!);
                }

                throw new XmlaException("too late", null!);
            },
            onDispose: () => disposals.Release());
        var sut = new Function(fake.AsFactory(), TimeSpan.FromMilliseconds(300));

        var lines = Parse(await ConsoleCapture.RunAsync(async () =>
        {
            await sut.HandleAsync(CreateContext(user: "user@example.com", queries: 2));
            (await disposals.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeTrue("the connection is disposed at the limit");
            hang.Set();
            (await disposals.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeTrue("the call that hung has ended");
        }));

        lines.TakeLast(2).Select(Shape).Should().Equal(
            $"WARNING query_execution {Valid},operationName,queryNumber,durationMs,exceptionType,exceptionMessage",
            $"ERROR error {Valid},durationMs,exceptionType,exceptionMessage");
        lines[^2].GetProperty("queryNumber").GetInt32().Should().Be(1);
        lines[^2].GetProperty("durationMs").GetInt64().Should().BeInRange(200, 5000);
        lines[^1].GetProperty("durationMs").GetInt64().Should().BeInRange(200, 5000);
        Text(lines[^1], "exceptionType").Should().Be("System.TimeoutException");
    }

    [Fact]
    public async Task Failure_while_opening_is_logged_with_the_step()
    {
        var fake = new FakeXmlaConnection(onOpen: _ => throw new IOException("reset"));

        var lines = await LogOf(fake.AsFactory(), CreateContext());

        lines.TakeLast(2).Select(line => $"{Text(line, "severity")} {Text(line, "phase")} {Text(line, "exceptionMessage")}")
            .Should().Equal("WARNING connection_open reset", "ERROR error reset");
        lines[^2].TryGetProperty("queryNumber", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Caller_that_left_is_logged_as_information()
    {
        using var caller = new CancellationTokenSource();
        var fake = new FakeXmlaConnection(onOpen: _ =>
        {
            caller.Cancel();
            throw new OperationCanceledException("left");
        });
        var context = CreateContext();
        context.RequestAborted = caller.Token;

        var lines = await LogOf(fake.AsFactory(), context);

        lines.Should().OnlyContain(line => Text(line, "severity") == "INFO");
        lines.TakeLast(2).Select(line => Text(line, "phase")).Should().Equal("connection_open", "error");
    }

    [Fact]
    public async Task Invalid_request_logs_its_time_and_nothing_it_sent()
    {
        var context = CreateContext();
        context.Request.Headers.Remove("x-pbi-dataset-name");

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        lines.Select(Shape).Should().Equal($"INFO handler_entry {Common}", $"WARNING body_parse {Common},durationMs");
    }

    [Fact]
    public async Task Rejected_method_logs_its_time()
    {
        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), HttpContextFactory.CreateContext(method: "GET"));

        lines.Select(Shape).Should().Equal($"INFO handler_entry {Common}", $"WARNING response {Common},durationMs");
    }

    [Theory]
    [InlineData("The user other.person@example.com has no access", "The user [email] has no access")]
    [InlineData("The user 'O'Neil@example.com' has no access", "The user [email] has no access")]
    [InlineData("see https://host/path?user=other%40example.com&x=1", "see https://host/path?user=[email]&x=1")]
    [InlineData("<b>other@example.com</b>", "<b>[email]</b>")]
    [InlineData("a@example.com;b@example.com", "[email];[email]")]
    [InlineData("DOMAIN\\Someone has no access", "[email] has no access")]
    [InlineData("domain%5Csomeone has no access", "[email] has no access")]
    [InlineData("nothing to remove", "nothing to remove")]
    public async Task Address_in_a_message_is_not_logged(string message, string logged)
    {
        var fake = new FakeXmlaConnection(onExecuteReader: () => throw new XmlaModelQueryException(message, null!));
        var context = CreateContext(user: "domain\\\\someone");

        var lines = await LogOf(fake.AsFactory(), context);

        Text(lines.Single(line => Text(line, "severity") == "WARNING"), "exceptionMessage").Should().Be(logged);
        // The caller still gets Power BI's own message.
        var body = JsonDocument.Parse(await HttpContextFactory.ReadResponseBodyAsync(context)).RootElement;
        body.GetProperty("results")[0].GetProperty("error").GetProperty("message").GetString().Should().Be(message);
    }

    [Fact]
    public async Task Address_across_the_cut_is_not_logged_in_part()
    {
        var message = new string('a', 990) + " other.person@example.com";
        var fake = new FakeXmlaConnection(onOpen: _ => throw new IOException(message));

        var lines = await LogOf(fake.AsFactory(), CreateContext());

        Text(lines[^1], "exceptionMessage").Should().Be(new string('a', 990) + " [email]");
    }

    [Fact]
    public async Task Address_in_the_workspace_or_the_model_is_not_logged()
    {
        var context = CreateContext();
        context.Request.Headers["x-pbi-xmla-endpoint"] = "powerbi://host/v1.0/myorg/Of%20one%40example.com";
        context.Request.Headers["x-pbi-dataset-name"] = "Model of two@example.com";

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        Text(lines[^1], "workspace").Should().Be("Of [email]");
        Text(lines[^1], "dataset").Should().Be("Model of [email]");
    }

    [Theory]
    [InlineData("powerbi://host/v1.0/myorg/Sales%20and%20stock", "Sales and stock")]
    [InlineData("powerbi://host/v1.0/myorg/Sales/", "Sales")]
    [InlineData("powerbi://host", null)]
    [InlineData("not an address", null)]
    public async Task Workspace_is_the_last_part_of_the_endpoint(string endpoint, string? workspace)
    {
        var context = CreateContext();
        context.Request.Headers["x-pbi-xmla-endpoint"] = endpoint;

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        (lines[^1].TryGetProperty("workspace", out var logged) ? logged.GetString() : null).Should().Be(workspace);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("two\r\nlines", "two  lines")]
    public async Task Model_name_is_logged_on_one_line(string dataset, string logged)
    {
        var context = CreateContext();
        context.Request.Headers["x-pbi-dataset-name"] = dataset;

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        Text(lines[^1], "dataset").Should().Be(logged);
    }

    [Fact]
    public async Task Long_model_name_is_cut()
    {
        var context = CreateContext();
        context.Request.Headers["x-pbi-dataset-name"] = new string('m', 5000);

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        Text(lines[^1], "dataset").Should().Be(new string('m', 1000) + "...");
    }

    [Fact]
    public async Task Model_name_that_repeats_the_secret_is_withheld()
    {
        var context = CreateContext();
        context.Request.Headers["x-pbi-dataset-name"] = "model client-secret";

        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), context);

        Text(lines[^1], "dataset").Should().Be("The message is withheld.");
    }

    [Fact]
    public async Task Account_code_is_the_same_for_one_user_and_secret_only()
    {
        (await CodeOf(" User@Example.com ", "client-secret")).Should().Be(UserCode);
        (await CodeOf("other@example.com", "client-secret")).Should().MatchRegex("^[0-9a-f]{12}$").And.NotBe(UserCode);
        (await CodeOf("user@example.com", "another-secret")).Should().MatchRegex("^[0-9a-f]{12}$").And.NotBe(UserCode);
        (await CodeOf("", "client-secret")).Should().BeNull();
    }

    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NaN)]
    public async Task Number_that_json_cannot_carry_is_named_in_the_log_and_the_response(double number)
    {
        var fake = new FakeXmlaConnection(rows: [new Dictionary<string, object> { ["A"] = number }]);
        var context = CreateContext();

        var lines = await LogOf(fake.AsFactory(), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var body = JsonDocument.Parse(await HttpContextFactory.ReadResponseBodyAsync(context)).RootElement;
        body.GetProperty("detail").GetString().Should().Contain("infinity");
        Text(lines[^1], "exceptionMessage").Should().Contain("infinity");
    }

    [Theory]
    [InlineData(true, "The message is withheld.")]
    [InlineData(false, "The value 'x' is not supported.")]
    public async Task Argument_error_is_withheld_only_while_the_connection_opens(bool whileOpening, string expected)
    {
        Exception? Failure() => throw new ArgumentException("The value 'x' is not supported.");
        var fake = whileOpening ? new FakeXmlaConnection(onOpen: _ => Failure()) : new FakeXmlaConnection(onExecuteReader: Failure);
        var context = CreateContext();

        var lines = await LogOf(fake.AsFactory(), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var body = JsonDocument.Parse(await HttpContextFactory.ReadResponseBodyAsync(context)).RootElement;
        body.GetProperty("detail").GetString().Should().Be(expected);
        lines.TakeLast(2).Select(line => Text(line, "exceptionMessage")).Should().Equal(expected, expected);
    }

    [Fact]
    public async Task Connection_that_cannot_be_created_returns_500_with_a_fixed_text()
    {
        var context = CreateContext(user: "user@example.com");

        var lines = await LogOf(new FailingFactory(), context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var body = await HttpContextFactory.ReadResponseBodyAsync(context);
        var error = JsonDocument.Parse(body).RootElement;
        error.GetProperty("detail").GetString().Should().Be("The connection could not be created.");
        error.GetProperty("exceptionType").GetString().Should().Be("System.FormatException");
        lines.TakeLast(2).Select(line => $"{Text(line, "phase")} {Text(line, "exceptionType")} {Text(line, "exceptionMessage")}")
            .Should().Equal(
                "connection_open System.FormatException The connection could not be created.",
                "error System.FormatException The connection could not be created.");
        ShouldHoldNoSetting(body, lines);
    }

    public static TheoryData<Action<string>> FailuresThatHoldTheSecret => new()
    {
        settings => throw new IOException(settings),
        settings => throw new XmlaException(settings, null!),
        settings => throw new XmlaConnectionException(settings, null!),
        settings => throw new XmlaModelQueryException(settings, null!),
        settings => throw new IOException(Uri.EscapeDataString(settings)),
        settings => throw new ArgumentException(settings),
    };

    [Theory]
    [MemberData(nameof(FailuresThatHoldTheSecret))]
    public async Task Message_that_holds_the_secret_is_withheld(Action<string> fail)
    {
        foreach (var whileOpening in new[] { true, false })
        {
            FakeXmlaConnectionFactory? factory = null;
            Exception? Failure()
            {
                fail(factory!.ConnectionString!);
                return null;
            }

            factory = (whileOpening
                ? new FakeXmlaConnection(onOpen: _ => Failure())
                : new FakeXmlaConnection(onExecuteReader: Failure)).AsFactory();
            var context = CreateContext(user: "user@example.com", secret: "client secret");

            var lines = await LogOf(factory, context);

            var body = await HttpContextFactory.ReadResponseBodyAsync(context);
            body.Should().Contain("The message is withheld.");
            lines.Should().Contain(line => HasText(line, "exceptionMessage", "The message is withheld."));
            ShouldHoldNoSetting(body, lines);
        }
    }

    private static void ShouldHoldNoSetting(string body, IEnumerable<JsonElement> lines)
    {
        foreach (var text in lines.Select(line => line.GetRawText()).Append(body))
        {
            text.Should().NotContainAny(
                "client-secret", "client secret", "client%20secret", "Password", "client-id", "tenant-id", "user@example.com");
        }
    }

    private static async Task<string?> CodeOf(string user, string secret)
    {
        var lines = await LogOf(new FakeXmlaConnection().AsFactory(), CreateContext(user, secret: secret));
        return lines[^1].TryGetProperty("accountCode", out var code) ? code.GetString() : null;
    }

    private static DefaultHttpContext CreateContext(string user = "", int queries = 1, string secret = "client-secret")
    {
        var headers = HttpContextFactory.BuildRequiredHeaders();
        headers["x-pbi-client-secret"] = secret;
        var items = string.Join(", ", Enumerable.Repeat("""{ "query": "EVALUATE T" }""", queries));
        return HttpContextFactory.CreateContext(
            method: "POST",
            body: $$"""{ "queries": [ {{items}} ], "impersonatedUserName": "{{user}}" }""",
            headers: headers);
    }

    private static async Task<List<JsonElement>> LogOf(IXmlaConnectionFactory factory, HttpContext context)
        => Parse(await ConsoleCapture.RunAsync(() => new Function(factory).HandleAsync(context)));

    private static List<JsonElement> Parse(string output)
        => output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonDocument.Parse(line).RootElement).ToList();

    private static string Shape(JsonElement line)
        => $"{Text(line, "severity")} {Text(line, "phase")} {string.Join(',', line.EnumerateObject().Select(field => field.Name))}";

    private static string? Text(JsonElement line, string field) => line.GetProperty(field).GetString();

    private static bool HasText(JsonElement line, string field, string text)
        => line.TryGetProperty(field, out var value) && value.GetString() == text;

    private sealed class FailingFactory : IXmlaConnectionFactory
    {
        public IXmlaConnection Create(string connectionString, TimeSpan timeout) => throw new FormatException(connectionString);
    }
}
