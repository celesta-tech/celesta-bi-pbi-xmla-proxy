# celesta-bi-pbi-xmla-proxy

A Google Cloud Function that acts as a proxy for Power BI XMLA endpoints, enabling secure execution of DAX queries against Power BI datasets with Service Principale authentication and supporting user impersonation.

It is primarily designed to enable RLS testing, which is otherwise not natively supported by the PowerBI service API.

To change it, start with [the development process](.sdd/README.md).

## Overview

This function mimics the Power BI service endpoint `POST https://api.powerbi.com/v1.0/myorg/datasets/{datasetId}/executeQueries` by connecting to Power BI datasets through their XMLA endpoints using Azure AD authentication.

## Prerequisite
- The PowerBI workspace containing the dataset must be premium-enabled.
- The service principal must have the `Build` privilege on the queries dataset.

## Functionality

The `Function.cs` implements an HTTP-triggered Google Cloud Function that:

- **Accepts DAX Queries**: Processes POST requests containing DAX queries to execute against Power BI semantic models
- **User Impersonation**: Supports executing queries on behalf of specific users using the `EffectiveUserName` parameter
- **Azure AD Authentication**: Uses client credentials (tenant ID, client ID, client secret) for secure authentication
- **XMLA Connectivity**: Connects to Power BI datasets via their XMLA endpoints using ADOMD.NET
- **Power BI API Compatibility**: Returns responses in the same format as the official Power BI executeQueries API

## Required Headers

- `x-pbi-tenant-id`: The Azure tenant ID, can be found in the Azure portal under Microsoft Entra Id > Overview > Tenant ID
- `x-pbi-client-id`: The client ID of the Azure AD app, can be found/created in the Azure portal under App registrations > bi-ci-powerbi-xmla-client > Overview > Application (client) ID 
- `x-pbi-client-secret`: The client secret of the Azure AD app, can be found/created in the Azure portal under App registrations > bi-ci-powerbi-xmla-client > Certificates & secrets
- `x-pbi-xmla-endpoint`: The XMLA endpoint URL, can be found in the PowerBI portal under Workspace settings > License info > Connection link
- `x-pbi-dataset-name`: The name of the semantic model to send the query against

## Request Body

```json
{
  "queries": [
    {
      "query": "EVALUATE 'Table'"
    }
  ],
  "impersonatedUserName": null
}
```

`impersonatedUserName` is optional and can be omitted, `null`, or an empty string (`""`).

## Response Format

Returns JSON responses matching the Power BI executeQueries API format, with query results organized in tables and rows structure. Handles both successful query execution and error scenarios with appropriate HTTP status codes.

Every response — success, validation failure, or error — carries an `x-request-id` header containing a per-request GUID. The same id appears in the structured logs (see below) and, for `5xx` responses, in the JSON body, so a caller can correlate a failed call with its server-side logs.

### HTTP status codes

| Status | Meaning |
| --- | --- |
| `200 OK` | All queries executed successfully. |
| `400 Bad Request` | Request validation failed (missing/invalid header or body), **or** Power BI refused at least one query, or an answer could not be read and is not one of those under `500` (the PBI-compatible per-query error contract; the `results[]` array reports which queries failed). |
| `499 Client Closed Request` | The caller disconnected before the response completed. No body is returned. |
| `500 Internal Server Error` | An unclassified unhandled error. An answer of an unknown shape can give it too: when another query follows it, when it is empty and has no content type, or when it ends right after `</root>`. |
| `501 Not Implemented` | The request used a method other than `POST`. |
| `502 Bad Gateway` | The connection to the XMLA endpoint could not be opened, or broke while a query ran or its answer was read. No `results` are returned, not even of the queries that had succeeded. |
| `504 Gateway Timeout` | Power BI did not answer within [the time limit](#time-limit), or the operation was cancelled by something other than the caller. |

`5xx` responses use the body shape `{ "error", "detail", "requestId", "exceptionType" }`. Top-level status classification is **type-driven** (based on the exception type in the chain), not derived from message text.

### Time limit

The function waits for Power BI for at most 50 seconds in a request. That covers opening the connection, every query and reading the answers. What is still unanswered then is given up, and the caller gets a `504`. When every query has its answer and only closing the connection hangs or fails, the caller still gets that answer, within the same 50 seconds.

Each query also carries a limit of 55 seconds, which asks Power BI to stop a query the function has given up on.

Do not deploy the function with a request timeout under the platform's default of 60 seconds. The platform would then end the request first, with an answer of its own.

### Structured logging

The function writes single-line JSON log entries to stdout, which Cloud Logging ingests directly. The `severity` and `message` fields are promoted by Cloud Logging.

| Field | On | Value |
| --- | --- | --- |
| `severity`, `message`, `requestId`, `phase` | Every line | |
| `workspace` | Every line of a valid request | The last part of the XMLA endpoint. Absent when the endpoint has none |
| `dataset` | Every line of a valid request | The `x-pbi-dataset-name` header |
| `accountCode` | Every line of a valid request with an impersonated user | A code for the user ([below](#finding-an-account)) |
| `operationName`, `queryNumber` | The lines about a query | The query's position in the request. `queryNumber` starts at 1 |
| `durationMs` | The line that ends a step, and the last line of the request | The time of the step, or of the whole request |
| `exceptionType`, `exceptionMessage` | Failures | The message is cut at 1,000 characters |

Phases (`phase`): `handler_entry`, `body_parse`, `connection_open`, `query_execution`, `connection_close`, `response`, `error`. A step that fails or never ends has a line in its own phase, followed by the `error` line of the request. After a `connection_close` that fails, the last line is the `response` one.

Severities: `INFO` for normal phases and the `499` case; `WARNING` for validation failures (`400`/`501`) and for the step that failed; `ERROR` for the last line of a `5xx`.

The connection string, the `x-pbi-client-secret` header and raw request headers are never logged. In every logged text, `[email]` replaces the impersonated user and any word with an `@`, or its URL-encoded form `%40`, in it. A fixed text replaces three kinds of message, in the log and in the response: any failure to create the connection, an argument error while it opens, and a message that holds the client secret.

#### Finding an account

`accountCode` is the same for every request with the same user and the same client secret. It cannot be turned back into the address. To find a known account in the log, compute its code from the address in lower case, with the client secret in the variable `CLIENT_SECRET`:

```shell
printf %s 'user@example.com' | openssl dgst -sha256 -hmac "$CLIENT_SECRET" | sed 's/.*= //' | cut -c1-12
```

### Retries

The function tries each step once and never retries: that is the caller's decision. `502` and `504` mean that the same request may succeed later. `400` and `500` mean that sending it again unchanged is not expected to help.

## Deployment on GCP
```shell
## Change project
gcloud config set project YOUR_PROJECT

## Change region at your convenience
gcloud functions deploy executeQueries --gen2 --region=europe-west2 --runtime=dotnet8 --source=. --entry-point=Celesta.Bi.Pbi.XmlaProxy.Function --trigger-http

## Grant access to a service account
gcloud functions add-iam-policy-binding my-xmla-proxy --region=europe-west2 --member=serviceAccount:MY-SERVICE-ACCOUNT@YOUR_PROJECT.iam.gserviceaccount.com --role=roles/cloudfunctions.invoker

```

## Releases & versioning

This repo does not deploy itself. Instead, each release publishes an **immutable, versioned source artifact** that the Terraform deploy pipeline pins and deploys.

### Versioning scheme

Releases are cut as plain semver git tags of the form `vX.Y.Z` (e.g. `v0.1.0`). Pushing such a tag triggers the [`release` workflow](.github/workflows/release.yml), which:

1. runs `dotnet test` — no artifact is published for a failing commit;
2. packages the deployable **source zip** from the tagged tree, in the layout the GCP .NET buildpack expects: a single `.csproj` plus `Function.cs` at the zip root, with the test project, the `.sln`, `.github/` and the development process (`.sdd/`, `.claude/`, `CLAUDE.md`, `.editorconfig`) excluded;
3. publishes the zip as an immutable asset on a GitHub Release for that tag. The tag and its asset are created exactly once.

### Runtime contract

The published artifact commits to the contract the deploy pipeline pins against:

- **Entry point:** `Celesta.Bi.Pbi.XmlaProxy.Function` — the fully-qualified class implementing `IHttpFunction`, selected via Terraform `build_config.entry_point` / gcloud `--entry-point` (not a `FUNCTION_TARGET` environment variable).
- **Runtime:** `dotnet8`.

Deploying the zip is the responsibility of the private Terraform module, which mirrors the pinned version into a GCS source bucket at apply time.
