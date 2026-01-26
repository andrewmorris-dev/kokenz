# Health Checks

Kokenz uses ASP.NET Core health checks for readiness and alerting. The admin
endpoint returns detailed results and the publisher logs non-healthy checks for
Azure Monitor alerts.

## Endpoints

- `/alive`: liveness only (mapped in Development by ServiceDefaults).
- `/admin/health`: readiness (mapped when `Health:Admin:Enabled` is true).

`/admin/health` returns JSON with each check and sends `503` when any check is
Degraded or Unhealthy.

## Configuration

```json
{
  "Health": {
    "Admin": {
      "Enabled": false,
      "Path": "/admin/health",
      "Policy": "RequireAdmin",
      "IncludeExceptionDetails": false
    },
    "Publisher": {
      "Delay": "00:00:05",
      "Period": "00:01:00"
    }
  }
}
```

## Azure Monitor alerting

Use an availability test to poll `/admin/health`. To get specific failures, use
log alerts on the health check publisher output.

Example Kusto query:
```kusto
traces
| where message startswith "HealthCheck failed"
| project timestamp, message, customDimensions
```
