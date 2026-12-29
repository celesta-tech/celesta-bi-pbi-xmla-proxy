using Google.Cloud.Functions.Framework;
using Microsoft.AspNetCore.Http;
using System;
using System.Threading;
using System.Threading.Tasks;
using Celesta.Bi.Pbi.XmlaProxy.Xmla;
using System.Text.Json;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Celesta.Bi.Pbi.XmlaProxy;

#nullable enable annotations
public sealed class ExecuteQueryRequestPayload
{
    [Required, MinLength(1)]
    public List<QueryItem> Queries { get; init; }

    [EmailAddress]
    public string? ImpersonatedUserName { get; init; }

}
#nullable restore annotations

public sealed class QueryItem
{
    [Required, MinLength(1)]
    public string Query { get; init; }
}

public class Function : IHttpFunction
{
    // How long a request waits for Power BI, from opening the connection to closing it. A platform ends a request after
    // 60 seconds by default: ten are left to start, to read the request and to answer.
    private static readonly TimeSpan PowerBiLimit = TimeSpan.FromSeconds(50);

    // Power BI is told to stop a query this long after the limit. With the same limit its own timeout could come first,
    // as the error of a refused query, and the caller would not know that it can try again.
    private static readonly TimeSpan PowerBiMargin = TimeSpan.FromSeconds(5);

    private readonly IXmlaConnectionFactory _connectionFactory;
    private readonly TimeSpan _limit;

    /// <summary>Production constructor used by the Functions Framework: connects via real ADOMD.</summary>
    public Function() : this(new AdomdXmlaConnectionFactory())
    {
    }

    /// <summary>
    /// Test seam: injects an XMLA connection factory (e.g. a fake) without a live endpoint, and a shorter limit.
    /// </summary>
    internal Function(IXmlaConnectionFactory connectionFactory, TimeSpan? limit = null)
    {
        _connectionFactory = connectionFactory;
        _limit = limit ?? PowerBiLimit;
    }

    // ASP.NET Core's StatusCodes class does not define 499 (it is a non-standard
    // "Client Closed Request" code, originally from nginx), so we declare it here.
    private const int Status499ClientClosedRequest = 499;

    // Canonical structured-logging severities, promoted by Cloud Logging.
    private const string SeverityInfo = "INFO";
    private const string SeverityWarning = "WARNING";
    private const string SeverityError = "ERROR";

    // The PBI executeQueries payload uses lowercase property names; accept them case-insensitively.
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Mimic the PowerBI service endpoint to execute DAX queries against a PowerBI dataset using XMLA endpoint.
    /// POST https://api.powerbi.com/v1.0/myorg/datasets/{datasetId}/executeQueries
    /// </summary>
    public async Task HandleAsync(HttpContext context)
    {
        // A per-request correlation id, generated before anything else so it can be
        // attached to every structured log line and returned to the caller. It is set
        // as the x-request-id response header immediately, on every code path.
        var requestId = Guid.NewGuid().ToString();
        context.Response.Headers["x-request-id"] = requestId;

        Log(SeverityInfo, "XMLA proxy request received.", requestId, "handler_entry");

        // Accept POST method only
        if (!HttpMethods.IsPost(context.Request.Method))
        {
            Log(SeverityWarning,
                $"Rejected non-POST method '{context.Request.Method}'.",
                requestId, "response");
            context.Response.StatusCode = StatusCodes.Status501NotImplemented;
            return;
        }


        // The response will be in JSON format, always.
        context.Response.ContentType = "application/json";
        // By default and if any error happens, we return a 400 Bad Request response
        context.Response.StatusCode = StatusCodes.Status400BadRequest;

        // Get the necessary parameters from request headers.
        // If any of these are missing, return a 400 Bad Request response
        // Expected headers:
        // - x-pbi-tenant-id : The Azure tenant ID, can be found in the Azure portal under Microsoft Entra Id > Overview > Tenant ID
        // - x-pbi-client-id : The client ID of the Azure AD app, can be found/created in the Azure portal under App registrations > bi-ci-powerbi-xmla-client > Overview > Application (client) ID
        // - x-pbi-client-secret : The client secret of the Azure AD app, can be found/created in the Azure portal under App registrations > bi-ci-powerbi-xmla-client > Certificates & secrets
        // - x-pbi-xmla-endpoint : The XMLA endpoint URL, can be found in the PowerBI portal under Workspace settings > License info > Connection link
        // - x-pbi-dataset-name : The name of the semantic model to send the query against
        if (!context.Request.Headers.TryGetValue("x-pbi-tenant-id", out var tenantId))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid header", detail: "x-pbi-tenant-id header is required");
            return;
        }

        if (!context.Request.Headers.TryGetValue("x-pbi-client-id", out var clientId))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid header", detail: "x-pbi-client-id header is required");
            return;
        }

        if (!context.Request.Headers.TryGetValue("x-pbi-client-secret", out var clientSecret))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid header", detail: "x-pbi-client-secret header is required");
            return;
        }

        if (!context.Request.Headers.TryGetValue("x-pbi-xmla-endpoint", out var xmlaEndpoint))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid header", detail: "x-pbi-xmla-endpoint header is required");
            return;
        }

        if (!context.Request.Headers.TryGetValue("x-pbi-dataset-name", out var datasetName))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid header", detail: "x-pbi-dataset-name header is required");
            return;
        }

        string bodyRaw;
        using (var reader = new StreamReader(context.Request.Body))
        {
            bodyRaw = await reader.ReadToEndAsync();
        }

        // Get the necessary parameters from request body.
        // The body must have a JSON object with the following properties:
        // - queries: an array of query objects with at least one "query" property containing the DAX query to execute
        // - impersonatedUserName: optional user to impersonate (can be omitted, null, or empty)
        // If queries are missing, return a 400 Bad Request response
        if (string.IsNullOrWhiteSpace(bodyRaw))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid body", detail: "Request body is required");
            return;
        }

        // The Power BI executeQueries contract uses lowercase property names (queries/query),
        // so deserialization must be case-insensitive to accept a standard payload.
        // Malformed JSON is a client error (400), not an unhandled server error (500).
        ExecuteQueryRequestPayload body;
        try
        {
            body = JsonSerializer.Deserialize<ExecuteQueryRequestPayload>(bodyRaw, JsonOptions);
        }
        catch (JsonException)
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid body", detail: "Request body is not valid JSON");
            return;
        }

        if (body?.Queries == null || body.Queries.Count == 0)
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid body", detail: "Request body must contain at least one Query");
            return;
        }

        // Validate every query, not just the first: a null item or null/empty query text must be
        // rejected here rather than slip through and fail (500) when the command is built.
        if (body.Queries.Any(queryItem => string.IsNullOrWhiteSpace(queryItem?.Query)))
        {
            await WriteValidationFailureAsync(context, requestId,
                error: "Invalid body", detail: "Each query must contain a non-empty Query");
            return;
        }

        Log(SeverityInfo,
            $"Request body parsed: {body.Queries.Count} query(ies).",
            requestId, "body_parse");

        // Create ADOMD connection.
        // EffectiveUserName is only included when a non-empty impersonatedUserName is provided.
        string connectionString = $"Data Source={xmlaEndpoint};User ID=app:{clientId}@{tenantId};Password={clientSecret};Catalog={datasetName};";
        if (!string.IsNullOrWhiteSpace(body.ImpersonatedUserName))
        {
            connectionString += $"EffectiveUserName={body.ImpersonatedUserName};";
        }
        IXmlaConnection connection = _connectionFactory.Create(connectionString, _limit + PowerBiMargin);

        try
        {
            context.RequestAborted.ThrowIfCancellationRequested();
            var (results, allGood) = await QueryWithinLimitAsync(
                connection, body.Queries, requestId, context.RequestAborted);

            // The powerbi executeQueries response return 200 OK only if all queries are sucessful
            // If any query fails, the response is 400 Bad Request
            if (allGood)
                context.Response.StatusCode = StatusCodes.Status200OK;

            // Finally returning the response
            var response = new
            {
                results
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            Log(SeverityInfo,
                $"Response sent with status {context.Response.StatusCode}.",
                requestId, "response");
            return;
        }
        catch (Exception ex)
        {
            var callerAborted = context.RequestAborted.IsCancellationRequested;
            var statusCode = ClassifyTopLevelStatusCode(ex, callerAborted);
            context.Response.StatusCode = statusCode;

            if (statusCode == Status499ClientClosedRequest)
            {
                // The caller disconnected before we finished. Setting the status code is
                // sufficient: no body is written, so there is nothing here that can fail.
                Log(SeverityInfo,
                    "Caller closed the request before completion.",
                    requestId, "error",
                    exceptionType: ex.GetType().FullName, exceptionMessage: GetShortExceptionMessage(ex));
                return;
            }

            Log(SeverityError,
                "An unhandled error occurred while processing the request.",
                requestId, "error",
                exceptionType: ex.GetType().FullName, exceptionMessage: GetShortExceptionMessage(ex));

            var errorResponse = new
            {
                error = "An unhandled error occurred",
                detail = $"{ex.Message}",
                requestId,
                exceptionType = ex.GetType().FullName
            };
            try
            {
                await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse));
            }
            catch
            {
                // Intentionally ignored: the client may have disconnected mid-write.
            }
            return;
        }
    }

    /// <summary>
    /// Runs the whole conversation with Power BI and waits for it until the limit passes or the caller leaves. No setting
    /// of the client ends every hang, so a call that hangs is left behind and the request answers without it.
    /// </summary>
    private async Task<(List<object> Results, bool AllGood)> QueryWithinLimitAsync(
        IXmlaConnection connection, List<QueryItem> queries, string requestId, CancellationToken callerLeft)
    {
        var givenUp = new CancellationTokenSource();
        var work = RunOnItsOwnThread(() => Query(connection, queries, requestId, givenUp.Token));
        try
        {
            return await work.WaitAsync(_limit, callerLeft);
        }
        catch when (!work.IsCompleted)
        {
            givenUp.Cancel();
            // Ends a call that waits for an answer. It can hang or fail as well, so nothing waits for it.
            _ = RunOnItsOwnThread(() => TryDispose(connection));
            throw;
        }
    }

    // Not a thread of the pool: calls that hang there would delay the timer that has to answer.
    private static Task<T> RunOnItsOwnThread<T>(Func<T> work)
        => Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private static bool TryDispose(IXmlaConnection connection)
    {
        try
        {
            connection.Dispose();
            return true;
        }
        catch
        {
            // The client throws when this ends an unanswered request. The answer never depends on it.
            return false;
        }
    }

    /// <summary>
    /// Opens the connection, runs the queries, closes it and disposes of it. Once given up on, it sends nothing more and
    /// logs nothing more.
    /// </summary>
    private static (List<object> Results, bool AllGood) Query(
        IXmlaConnection connection, List<QueryItem> queries, string requestId, CancellationToken givenUp)
    {
        try
        {
            // Opening the connection to Pbi XMLA endpoint
            connection.Open();
            givenUp.ThrowIfCancellationRequested();

            Log(SeverityInfo, "XMLA connection opened.", requestId, "connection_open");

            var allGood = true;

            // Now we process the query one by one.
            // The result object, will be return in the response body
            // The format return matches the PowerBI executeQueries response
            // Refer to https://learn.microsoft.com/en-us/rest/api/power-bi/datasets/execute-queries for more information
            var results = new List<object>();
            for (var queryIndex = 0; queryIndex < queries.Count; queryIndex++)
            {
                var queryItem = queries[queryIndex];
                var operationName = $"query execution ({queryIndex + 1}/{queries.Count})";
                using var command = connection.CreateCommand(queryItem.Query);
                try
                {
                    using var reader = command.ExecuteReader();
                    var rows = new List<Dictionary<string, object>>();

                    while (reader.Read())
                    {
                        var row = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            row[reader.GetName(i)] = reader.GetValue(i);
                        }
                        rows.Add(row);
                    }

                    givenUp.ThrowIfCancellationRequested();
                    results.Add(new
                    {
                        tables = new[]
                        {
                            new { rows }
                        }
                    });

                    Log(SeverityInfo,
                        $"Query {queryIndex + 1}/{queries.Count} executed: {rows.Count} row(s).",
                        requestId, "query_execution", operationName: operationName);
                }
                catch (XmlaModelQueryException ex)
                {
                    givenUp.ThrowIfCancellationRequested();
                    allGood = false;
                    results.Add(new
                    {
                        error = new
                        {
                            code = "ModelQueryExecutionError",
                            message = ex.Message
                        }
                    });
                    Log(SeverityWarning,
                        $"Query {queryIndex + 1}/{queries.Count} returned a model error.",
                        requestId, "query_execution", operationName: operationName,
                        exceptionType: ex.GetType().FullName, exceptionMessage: GetShortExceptionMessage(ex));
                }
                catch (XmlaException ex) when (ex is not XmlaConnectionException)
                {
                    givenUp.ThrowIfCancellationRequested();
                    allGood = false;
                    results.Add(new
                    {
                        error = new
                        {
                            code = "AdomdException",
                            message = ex.Message
                        }
                    });
                    Log(SeverityWarning,
                        $"Query {queryIndex + 1}/{queries.Count} failed with an ADOMD error.",
                        requestId, "query_execution", operationName: operationName,
                        exceptionType: ex.GetType().FullName, exceptionMessage: GetShortExceptionMessage(ex));
                }
            }

            // Closing the connection to Pbi XMLA endpoint
            connection.Close();
            givenUp.ThrowIfCancellationRequested();
            Log(SeverityInfo, "XMLA connection closed.", requestId, "connection_close");
            return (results, allGood);
        }
        finally
        {
            TryDispose(connection);
        }
    }

    private static async Task WriteValidationFailureAsync(
        HttpContext context, string requestId, string error, string detail)
    {
        Log(SeverityWarning, $"{error}: {detail}", requestId, "body_parse");
        var errorResponse = new { error, detail };
        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse));
    }

    /// <summary>
    /// Maps a top-level (unhandled) exception to an HTTP status code. Ordered, first match
    /// wins, and TYPE-DRIVEN only: the text of a message never decides a status.
    /// </summary>
    private static int ClassifyTopLevelStatusCode(Exception ex, bool callerAborted)
    {
        // 1. Caller closed the connection while a cancellation propagated -> 499.
        if (callerAborted && TryGetExceptionInChain<OperationCanceledException>(ex, out _))
        {
            return Status499ClientClosedRequest;
        }

        // 2. A timeout, or a (non-caller) cancellation, surfaced as a gateway timeout -> 504.
        if (TryGetExceptionInChain<TimeoutException>(ex, out _)
            || TryGetExceptionInChain<OperationCanceledException>(ex, out _))
        {
            return StatusCodes.Status504GatewayTimeout;
        }

        // 3. Dependency/transport faults (translated XMLA errors, sockets, IO, HTTP) -> 502
        //    Bad Gateway.
        if (TryGetExceptionInChain<XmlaException>(ex, out _)
            || TryGetExceptionInChain<System.Net.Sockets.SocketException>(ex, out _)
            || TryGetExceptionInChain<IOException>(ex, out _)
            || TryGetExceptionInChain<System.Net.Http.HttpRequestException>(ex, out _))
        {
            return StatusCodes.Status502BadGateway;
        }

        // 4. Anything else -> 500.
        return StatusCodes.Status500InternalServerError;
    }

    /// <summary>
    /// Writes a single-line JSON log entry to stdout for Cloud Logging. The "severity" and
    /// "message" fields are promoted by Cloud Logging. Message/exception text is stripped of
    /// CR/LF so each entry stays on one line. The connection string, secrets and raw headers
    /// are never passed in by callers and must never be logged.
    /// </summary>
    private static void Log(
        string severity,
        string message,
        string requestId,
        string phase,
        string operationName = null,
        string exceptionType = null,
        string exceptionMessage = null)
    {
        var entry = new Dictionary<string, object>
        {
            ["severity"] = severity,
            ["message"] = StripNewlines(message),
            ["requestId"] = requestId,
            ["phase"] = phase
        };

        if (operationName != null) entry["operationName"] = operationName;
        if (exceptionType != null) entry["exceptionType"] = exceptionType;
        if (exceptionMessage != null) entry["exceptionMessage"] = StripNewlines(exceptionMessage);

        Console.WriteLine(JsonSerializer.Serialize(entry));
    }

    private static string StripNewlines(string value)
        => value?.Replace("\r", " ").Replace("\n", " ");

    private static string GetShortExceptionMessage(Exception ex)
    {
        var message = ex.Message ?? ex.GetType().Name;
        return message.Length <= 220 ? message : $"{message[..220]}...";
    }

    private static bool TryGetExceptionInChain<TException>(Exception ex, out TException matchingException)
        where TException : Exception
    {
        Exception current = ex;
        while (current != null)
        {
            if (current is TException typedException)
            {
                matchingException = typedException;
                return true;
            }

            current = current.InnerException;
        }

        matchingException = null;
        return false;
    }
}
