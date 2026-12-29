using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;

/// <summary>
/// A server on the loopback address that answers the real ADOMD client with fixed XMLA, so the adapter
/// is tested offline. It answers what the client asks to open a session, and <paramref name="queryAnswer"/>
/// to every query. The shapes come from the XMLA specification, not from a recorded Power BI session.
/// </summary>
internal sealed class XmlaStandIn : IDisposable
{
    public const string Fault =
        """<soap:Fault><faultcode>XMLAnalysisError.0xc1090009</faultcode><faultstring>bad query</faultstring><detail><Error ErrorCode="3238658057" Description="bad query" Source="stand-in" HelpFile=""/></detail></soap:Fault>""";

    public const string ErrorAfterRows =
        """<Exception xmlns="urn:schemas-microsoft-com:xml-analysis:exception"/><Messages xmlns="urn:schemas-microsoft-com:xml-analysis:exception"><Error ErrorCode="3238658057" Description="bad query" Source="stand-in" HelpFile=""/></Messages>""";

    private const string Xmla = "urn:schemas-microsoft-com:xml-analysis";

    private readonly HttpListener _listener = new();
    private readonly string _queryAnswer;

    public XmlaStandIn(string queryAnswer)
    {
        _queryAnswer = queryAnswer;
        Endpoint = $"http://127.0.0.1:{FreePort()}/";
        _listener.Prefixes.Add(Endpoint);
        _listener.Start();
        _ = Task.Run(AnswerAsync);
    }

    public string Endpoint { get; }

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

    public void Dispose() => _listener.Close();

    private async Task AnswerAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext request;
            try
            {
                request = await _listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return; // Disposed.
            }

            using var reader = new StreamReader(request.Request.InputStream);
            var body = await reader.ReadToEndAsync();
            var answer = body switch
            {
                _ when body.Contains("<Discover") => Properties(),
                _ when body.Contains("EVALUATE") => _queryAnswer,
                _ => Empty(),
            };
            var envelope =
                $"""<soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Header><Session xmlns="{Xmla}" SessionId="s1"/></soap:Header><soap:Body>{answer}</soap:Body></soap:Envelope>""";
            request.Response.ContentType = "text/xml";
            request.Response.Close(Encoding.UTF8.GetBytes(envelope), willBlock: true);
        }
    }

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
