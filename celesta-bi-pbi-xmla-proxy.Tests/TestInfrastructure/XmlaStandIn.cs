using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;

/// <summary>What the stand-in does in place of answering normally.</summary>
public enum Trouble
{
    None,
    NoAnswerToOpen,
    NoAnswerToQuery,
    NoAnswerAfterRow,
    NoAnswerToClose,
    ResetOnQuery,
    ResetAfterRow,
    UnauthorizedOnQuery,
    ThrottledOnQuery,
    UnavailableOnQuery,
}

/// <summary>
/// A server on the loopback address that answers the real ADOMD client with fixed XMLA, so the adapter
/// is tested offline. It answers what the client asks to open a session, and <paramref name="queryAnswer"/>
/// to every query, unless <paramref name="trouble"/> says otherwise. The shapes come from the XMLA
/// specification, not from a recorded Power BI session.
/// </summary>
internal sealed class XmlaStandIn : IDisposable
{
    public const string Fault =
        """<soap:Fault><faultcode>XMLAnalysisError.0xc1090009</faultcode><faultstring>bad query</faultstring><detail><Error ErrorCode="3238658057" Description="bad query" Source="stand-in" HelpFile=""/></detail></soap:Fault>""";

    public const string ErrorAfterRows =
        """<Exception xmlns="urn:schemas-microsoft-com:xml-analysis:exception"/><Messages xmlns="urn:schemas-microsoft-com:xml-analysis:exception"><Error ErrorCode="3238658057" Description="bad query" Source="stand-in" HelpFile=""/></Messages>""";

    private const string Xmla = "urn:schemas-microsoft-com:xml-analysis";

    private readonly WebApplication _server;
    private readonly string _queryAnswer;
    private readonly Trouble _trouble;
    private readonly TaskCompletionSource _dropped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public XmlaStandIn(string queryAnswer, Trouble trouble = Trouble.None)
    {
        _queryAnswer = queryAnswer;
        _trouble = trouble;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
        _server = builder.Build();
        _server.Run(AnswerAsync);
        _server.StartAsync().GetAwaiter().GetResult();
        Endpoint = $"{_server.Urls.Single()}/";
    }

    public string Endpoint { get; }

    /// <summary>Every query received, as the client sent it.</summary>
    public ConcurrentQueue<string> Queries { get; } = new();

    /// <summary>Ends when the client drops a connection it was given no answer on.</summary>
    public Task Dropped => _dropped.Task;

    public string ConnectionString => ConnectionStringFor(Endpoint);

    public static string ConnectionStringFor(string endpoint) => $"Data Source={endpoint};User ID=u;Password=p;Catalog=c;";

    /// <summary>A query's answer: a rowset with the one column A, and <paramref name="content"/> in it.</summary>
    public static string Rows(string content)
        => $"""<ExecuteResponse xmlns="{Xmla}"><return>{Rowset(["A"], content)}</return></ExecuteResponse>""";

    public static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    // Already cancelled, because a normal stop waits for the open requests, and some of these never end.
    public void Dispose() => _server.StopAsync(new CancellationToken(canceled: true)).GetAwaiter().GetResult();

    private async Task AnswerAsync(HttpContext request)
    {
        using var reader = new StreamReader(request.Request.Body);
        var body = await reader.ReadToEndAsync();
        var isQuery = body.Contains("EVALUATE");
        if (isQuery)
        {
            Queries.Enqueue(body);
        }

        switch (_trouble)
        {
            case Trouble.NoAnswerToOpen:
            case Trouble.NoAnswerToQuery when isQuery:
            case Trouble.NoAnswerToClose when body.Contains("<EndSession"):
                await HoldAsync(request);
                return;
            case Trouble.NoAnswerAfterRow when isQuery:
                await SendOneRowAsync(request);
                await HoldAsync(request);
                return;
            case Trouble.ResetOnQuery when isQuery:
                request.Abort();
                return;
            case Trouble.ResetAfterRow when isQuery:
                await SendOneRowAsync(request);
                request.Abort();
                return;
            case Trouble.UnauthorizedOnQuery when isQuery:
                request.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            case Trouble.ThrottledOnQuery when isQuery:
                request.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            case Trouble.UnavailableOnQuery when isQuery:
                request.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
        }

        var answer = body switch
        {
            _ when body.Contains("<Discover") => Properties(),
            _ when isQuery => _queryAnswer,
            _ => Empty(),
        };
        var bytes = Encoding.UTF8.GetBytes(Envelope(answer));
        request.Response.ContentType = "text/xml";
        request.Response.ContentLength = bytes.Length;
        await request.Response.Body.WriteAsync(bytes);
    }

    private async Task HoldAsync(HttpContext request)
    {
        await Task.Delay(Timeout.Infinite, request.RequestAborted).ContinueWith(_ => { }, TaskScheduler.Default);
        _dropped.TrySetResult();
    }

    private static async Task SendOneRowAsync(HttpContext request)
    {
        const string row = "<row><A>1</A></row>";
        var whole = Envelope(Rows(row));
        request.Response.ContentType = "text/xml";
        await request.Response.WriteAsync(whole[..(whole.IndexOf(row, StringComparison.Ordinal) + row.Length)]);
        await request.Response.Body.FlushAsync();
    }

    private static string Envelope(string answer)
        => $"""<soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Header><Session xmlns="{Xmla}" SessionId="s1"/></soap:Header><soap:Body>{answer}</soap:Body></soap:Envelope>""";

    private static string Empty()
        => $"""<ExecuteResponse xmlns="{Xmla}"><return><root xmlns="{Xmla}:empty"/></return></ExecuteResponse>""";

    // One rowset answers both of the client's discovery requests: the server's properties and its data sources.
    private static string Properties()
    {
        string[] columns = ["PropertyName", "Value", "DataSourceName", "DataSourceInfo"];
        const string rows =
            "<row><PropertyName>ProviderVersion</PropertyName><Value>16.0.0.0</Value><DataSourceName>stand-in</DataSourceName><DataSourceInfo>stand-in</DataSourceInfo></row>"
            + "<row><PropertyName>DBMSVersion</PropertyName><Value>16.0.0.0</Value></row>"
            + "<row><PropertyName>Catalog</PropertyName><Value>c</Value></row>";
        return $"""<DiscoverResponse xmlns="{Xmla}"><return>{Rowset(columns, rows)}</return></DiscoverResponse>""";
    }

    private static string Rowset(string[] columns, string content)
    {
        var fields = new StringBuilder();
        foreach (var column in columns)
        {
            fields.Append(CultureInfo.InvariantCulture, $"""<xsd:element sql:field="{column}" name="{column}" type="xsd:string" minOccurs="0"/>""");
        }

        return $"""<root xmlns="{Xmla}:rowset" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"><xsd:schema targetNamespace="{Xmla}:rowset" xmlns:sql="urn:schemas-microsoft-com:xml-sql" elementFormDefault="qualified" xmlns:xsd="http://www.w3.org/2001/XMLSchema"><xsd:element name="root"><xsd:complexType><xsd:sequence minOccurs="0" maxOccurs="unbounded"><xsd:element name="row" type="row"/></xsd:sequence></xsd:complexType></xsd:element><xsd:complexType name="row"><xsd:sequence>{fields}</xsd:sequence></xsd:complexType></xsd:schema>{content}</root>""";
    }
}
