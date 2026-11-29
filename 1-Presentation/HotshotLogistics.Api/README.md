# HotshotLogistics.Api

ASP.NET Core Web API for Hotshot Logistics. Hosting model unresolved — see `6-Docs/devops/deployment-architecture.md` (DR2).

**Boundary:** HTTP and SignalR only. Business rules live in Application/Domain. Data access is native ADO.NET (Entity Framework is prohibited).

**Entry point:** `Program.cs` in this directory. Launch URLs: `https://localhost:5001` and `http://localhost:5000`.

Detailed documentation:

- [Onboarding](../../6-Docs/api/onboarding.md)
- [Architecture](../../6-Docs/api/architecture.md)

## Job status summary

`GET /api/job/status-summary` is available to authenticated Admin, Manager, and Driver clients. It returns one JSON object with exactly four non-negative integer counts:

```json
{"pending":12,"assigned":4,"enRoute":7,"received":0}
```

The four counts come from one consistent read of the same jobs the job list uses. They add up to the total at that moment; an empty status is `0`. No job records are returned. The endpoint and response schema are also in the API's Swagger contract.

The `/realtime` hub sends `JobStatusSummaryUpdated` to connected Admin and Manager clients after a change that can affect the counts. Its single argument has the same shape. Admin and Manager clients can invoke `JoinAdminDashboard` before their initial or reconnect read to confirm the connection is in the dashboard group.
