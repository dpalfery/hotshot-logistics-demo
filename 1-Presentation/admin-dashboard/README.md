# Admin dashboard

Next.js App Router UI for dispatchers: jobs, drivers, tracking, billing, and Azure AD sign-in.

**Boundary:** browser client of the API. No direct SQL. Not a Vercel app in this repository.

**Entry point:** `src/app/`. Dev server: `npm run dev` (HTTPS).

Detailed documentation:

- [Onboarding](../../6-Docs/admin-dashboard/onboarding.md)
- [Architecture](../../6-Docs/admin-dashboard/architecture.md)

The overview uses the [job status summary contract](../HotshotLogistics.Api/README.md#job-status-summary) for the Jobs by Status cards. The dashboard reads once when it opens, applies SignalR snapshots as they arrive, and reads again after reconnecting.

The dashboard derives the `/realtime` hub URL from `NEXT_PUBLIC_API_BASE_URL` when it is absolute. Set `NEXT_PUBLIC_SIGNALR_URL` when the hub is served at a different origin.
