# API reference

Development base URL is https://localhost:7048. Paths below include the API prefix. Send JSON with Content-Type application/json. After login send Authorization with the value `Bearer <token>`. Never put a token in screenshots or shell history.

## Session

| Method and path | Access and result |
|---|---|
| GET /health | Public liveness, independent of database readiness |
| POST /api/auth/register | fullName, email, password. Creates Developer and returns an empty token |
| POST /api/auth/login | email, password. Returns token, role and email |

JWT lifetime is one hour with 30 seconds of clock skew. A role change requires signing in again. Missing or invalid credentials yield 401. A role mismatch can yield 403. A missing object can yield 404. Check 400 responses for validation errors before retrying.

## Developer workspace

| Method and path | Purpose |
|---|---|
| GET, POST /api/projects | List owned projects or create with name and description. Creation returns 201 |
| GET, PUT, DELETE /api/projects/{id} | Read, replace or delete an owned project |
| GET /api/endpoints?projectId={id} | List owned endpoints, optionally filtered |
| POST /api/endpoints | Create an endpoint |
| PUT, DELETE /api/endpoints/{id} | Replace configuration or remove an endpoint |
| POST /api/tests/run | Execute with endpointId. Inspect isPassed, statusCode, responseTimeMs and incidentId |
| GET /api/tests/history | Complete owned history |
| GET /api/tests/history/page | Filtered history for paged UI |
| GET /api/tests/latest | Latest run per endpoint |
| GET /api/testcases | Signed-in owner's cases |
| GET /api/monitoring/health | Endpoint monitoring configuration |
| PUT /api/monitoring/{id} | Update monitoring configuration |
| GET /api/incidents and /api/incidents/{id} | List or inspect incidents |
| POST /api/incidents/{id}/investigate and /api/incidents/{id}/resolve | Change incident state |
| GET /api/diagnostics?incidentId={id} | Owned reports, optional incident filter |
| GET /api/diagnostics/{incidentId} | Incident diagnostic |
| POST /api/diagnostics/{incidentId}/generate | Request analysis |
| POST /api/diagnostics/{incidentId}/retry/{reportId} | Retry eligible failed report after cooldown |
| GET /api/notifications and /api/notifications/page?page=0 | Full list or first page of items, total and unread |
| GET /api/notifications/unread-count | Unread number |
| PUT /api/notifications/{id}/read and /api/notifications/read-all | Mark read, returns 204 |
| GET /api/dashboard/stats | Developer summary |
| GET /api/knowledge/documents | Authenticated approved article previews |
| POST /api/ai/generate-tests | Supply endpointId for suggestions |

Example POST /api/endpoints body, replacing projectId with a GUID from the project response.

```json
{
  "projectId": "00000000-0000-0000-0000-000000000000",
  "name": "Demo availability",
  "url": "https://httpbin.org/status/200",
  "httpMethod": "GET",
  "expectedStatusCode": 200,
  "timeoutSeconds": 10,
  "responseThresholdMs": 2500,
  "monitoringEnabled": false,
  "monitoringIntervalSeconds": 60
}
```

History pages start at zero and accept search, result, source and sort. Monitoring updates take enabled and intervalSeconds. The runner restricts destinations and disables automatic redirects. Use approved demo URLs without credentials, query strings or fragments. A successful API transport response can still contain a failed endpoint result.

## Admin and events

Under /api/admin, GET dashboard, reports, users, projects, endpoints, incidents, solutions, settings and knowledge. PUT users/{id}/role changes authorization. POST knowledge adds a document and POST knowledge/{id}/index indexes a selected document. Avoid role edits and paid indexing during a read-only demonstration.

Connect a Developer SignalR client to /hubs/monitoring using its access token provider. The subject identifies the recipient. Listen for ApiTestCompleted and NotificationReceived. Reload persisted history and notifications after interruption.
