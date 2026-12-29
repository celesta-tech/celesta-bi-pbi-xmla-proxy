using Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using FluentAssertions;
using Microsoft.AnalysisServices.AdomdClient;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests;

/// <summary>
/// The adapter over the real ADOMD client, against a stand-in server: which of our exceptions each kind
/// of answer becomes.
/// </summary>
public class AdomdAdapterTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public void Rows_are_read_in_order_with_their_column_names()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows("<row><A>1</A></row><row><A>2</A></row>"));

        ReadAll(server).Should().Equal(("A", "1"), ("A", "2"));
    }

    [Fact]
    public void Fault_becomes_a_model_query_error()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Fault);

        var read = () => ReadAll(server);

        read.Should().ThrowExactly<XmlaModelQueryException>()
            .WithMessage("*bad query*").WithInnerExceptionExactly<AdomdErrorResponseException>();
    }

    [Fact]
    public void Error_after_the_first_row_becomes_a_model_query_error()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows("<row><A>1</A></row>" + XmlaStandIn.ErrorAfterRows));

        var read = () => ReadAll(server);

        read.Should().ThrowExactly<XmlaModelQueryException>().WithInnerExceptionExactly<AdomdErrorResponseException>();
    }

    [Fact]
    public void Unrecognised_row_becomes_an_xmla_error()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows("<row><A>1</A></row><unknown/>"));

        var read = () => ReadAll(server);

        read.Should().ThrowExactly<XmlaException>().WithInnerException<AdomdException>();
    }

    [Fact]
    public void Refused_connection_becomes_an_xmla_error()
    {
        var endpoint = $"http://127.0.0.1:{XmlaStandIn.FreePort()}/";
        using var connection = new AdomdXmlaConnectionFactory().Create(XmlaStandIn.ConnectionStringFor(endpoint), Timeout);

        var open = connection.Open;

        open.Should().ThrowExactly<XmlaException>().WithInnerExceptionExactly<AdomdConnectionException>();
    }

    [Fact]
    public async Task Query_answered_by_the_server_returns_200_with_rows()
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows("<row><A>1</A></row>"));

        var (status, body) = await CallFunctionAsync(server);

        status.Should().Be(StatusCodes.Status200OK);
        JsonDocument.Parse(body).RootElement.GetProperty("results")[0].GetProperty("tables")[0]
            .GetProperty("rows")[0].GetProperty("A").GetString().Should().Be("1");
    }

    [Theory]
    [InlineData(Trouble.ResetOnQuery)]
    [InlineData(Trouble.ResetAfterRow)]
    [InlineData(Trouble.UnauthorizedOnQuery)]
    [InlineData(Trouble.ThrottledOnQuery)]
    [InlineData(Trouble.UnavailableOnQuery)]
    public async Task Connection_that_breaks_during_a_query_returns_502(Trouble trouble)
    {
        using var server = new XmlaStandIn(XmlaStandIn.Rows(""), trouble);

        var (status, body) = await CallFunctionAsync(server);

        status.Should().Be(StatusCodes.Status502BadGateway);
        JsonDocument.Parse(body).RootElement.EnumerateObject().Select(field => field.Name)
            .Should().Equal("error", "detail", "requestId", "exceptionType");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Query_power_bi_refuses_returns_400_with_its_error(bool afterRow)
    {
        using var server = new XmlaStandIn(
            afterRow ? XmlaStandIn.Rows("<row><A>1</A></row>" + XmlaStandIn.ErrorAfterRows) : XmlaStandIn.Fault);

        var (status, body) = await CallFunctionAsync(server);

        status.Should().Be(StatusCodes.Status400BadRequest);
        var error = JsonDocument.Parse(body).RootElement.GetProperty("results")[0].GetProperty("error");
        error.GetProperty("code").GetString().Should().Be("ModelQueryExecutionError");
        error.GetProperty("message").GetString().Should().Contain("bad query");
    }

    [Fact]
    public async Task Unrecognised_answer_returns_400_with_its_error()
    {
        // Closing the connection fails after such an answer to the last query. The query's own error is what the caller gets.
        using var server = new XmlaStandIn("<unknown/>");

        var (status, body) = await CallFunctionAsync(server);

        status.Should().Be(StatusCodes.Status400BadRequest);
        JsonDocument.Parse(body).RootElement.GetProperty("results")[0].GetProperty("error").GetProperty("code").GetString()
            .Should().Be("AdomdException");
    }

    private static List<(string, object)> ReadAll(XmlaStandIn server)
    {
        using var connection = new AdomdXmlaConnectionFactory().Create(server.ConnectionString, Timeout);
        connection.Open();
        using var command = connection.CreateCommand("EVALUATE T");
        using var reader = command.ExecuteReader();
        var values = new List<(string, object)>();
        while (reader.Read())
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values.Add((reader.GetName(i), reader.GetValue(i)));
            }
        }

        connection.Close();
        return values;
    }

    private static async Task<(int Status, string Body)> CallFunctionAsync(XmlaStandIn server)
    {
        var headers = HttpContextFactory.BuildRequiredHeaders();
        headers["x-pbi-xmla-endpoint"] = server.Endpoint;
        var context = HttpContextFactory.CreateContext(
            method: "POST",
            body: """{ "queries": [ { "query": "EVALUATE T" } ] }""",
            headers: headers);

        await new Function().HandleAsync(context);

        return (context.Response.StatusCode, await HttpContextFactory.ReadResponseBodyAsync(context));
    }
}
