# Digital Queue — Phase 1

One facility, date-only bookings, SQL Server, .NET 10.

```text
DigitalQueue.slnx
DigitalQueue/                Controllers, Services/Interfaces, Services, Models, Program, settings
  references                 DigitalQueue.Data + DigitalQueue.Common
DigitalQueue.Data/           Entities, Configurations, Repositories/Interfaces, Repositories,
                             DigitalQueueDbContext, Migrations
  references                 DigitalQueue.Common
DigitalQueue.Common/         Enums (UserRole, TokenStatus)
```

## Local setup on Windows

Install the .NET 10 SDK and SQL Server. Open PowerShell at the repository root and run `Set-Location BE`. Run the commands below from that folder.

### Configure the API

Open [DigitalQueue/appsettings.json](DigitalQueue/appsettings.json). Set `ConnectionStrings:DigitalQueue` to your local SQL Server instance and development database, using Windows authentication. For a default local instance, use the following connection string.

```text
Server=localhost;Database=DigitalQueueTokenManagement;Integrated Security=True;TrustServerCertificate=True
```

Use `localhost\SQLEXPRESS` for a local instance named `SQLEXPRESS`. Keep `Urls` set to `http://localhost:5000` for the default API address. Set `Jwt:Key` to a unique Base64 signing key. You can generate one in PowerShell as follows.

```powershell
$keyBytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $rng.GetBytes($keyBytes)
    [Convert]::ToBase64String($keyBytes)
} finally {
    $rng.Dispose()
}
```

Copy the result into `Jwt:Key` and keep it out of commits. Changing the signing key, issuer, or audience invalidates existing tokens.

### Apply database migrations

```powershell
dotnet build DigitalQueue.slnx
if (!(Test-Path .\.tools\dotnet-ef.exe)) {
    dotnet tool install dotnet-ef --version 10.0.5 --tool-path .tools
}
.\.tools\dotnet-ef.exe dbcontext info --no-build --project DigitalQueue.Data --startup-project DigitalQueue
```

Confirm the server and database shown by `dbcontext info`. To create or update that local database and then check migration status, run the following commands.

```powershell
.\.tools\dotnet-ef.exe database update --no-build --project DigitalQueue.Data --startup-project DigitalQueue
.\.tools\dotnet-ef.exe migrations list --no-build --project DigitalQueue.Data --startup-project DigitalQueue
```

A successful migration list should show no entries marked `(Pending)`. If EF reports that it cannot access the database, check that SQL Server is running, the server name matches the instance, and your Windows account has access. `dbcontext info` displays the configured target without testing connectivity.

### Create the first administrator

After migrations succeed, add or update the `Admin` section in `DigitalQueue/appsettings.json`. Use `admin@example.test` for the local account or choose your own email. Replace the password placeholder with a unique password of 10–128 characters.

```json
"Admin": {
  "Name": "Local Administrator",
  "Email": "admin@example.test",
  "Password": "<your local password>"
}
```

```powershell
dotnet run --project DigitalQueue --no-build -- --provision-admin
```

When the command prints `Administrator created.`, clear `Admin:Password` in `appsettings.json`. The account and its hashed password are stored in SQL Server. Run the provisioning command once per account.

### Start and test the API

```powershell
dotnet run --project DigitalQueue --launch-profile DigitalQueue
```

Open [Swagger UI](http://localhost:5000/swagger/index.html). Use the admin email and password with `POST /api/auth/login`, then paste the returned `accessToken` into **Authorize**.

### Generate a migration after model changes

Choose a descriptive migration name and review the generated files before applying the migration. The existing migrations are sufficient for a fresh setup. The [model snapshot](DigitalQueue.Data/Migrations/DigitalQueueDbContextModelSnapshot.cs) tracks the schema used to generate the next migration.

```powershell
.\.tools\dotnet-ef.exe migrations add DescribeYourModelChange --project DigitalQueue.Data --startup-project DigitalQueue
```

### Starter services and counters

City General Hospital is the current example provider. The `database update` command adds its missing starter services and counters, even when the schema is already up to date. It matches services by code within the hospital and counters by name within the service. New services are open seven days a week with a daily limit of 30 tokens. Existing service and counter settings are preserved.

| Code | Service | Starter counters |
| --- | --- | --- |
| HOSP-001 | General Consultation | Consultation Room 1, Consultation Room 2 |
| HOSP-002 | Dental Consultation | Dental Room 1 |
| HOSP-003 | Eye Checkup | Vision Screening Room 1 |
| HOSP-004 | Blood Test | Sample Collection 1, Sample Collection 2 |
| HOSP-005 | Pharmacy | Prescription Pickup 1, Prescription Pickup 2 |
| HOSP-006 | Billing | Billing Desk 1, Billing Desk 2 |

Provision the first administrator separately using the command above. The administrator creates staff and assigns them to counters after signing in. Starter counters have no staff assignments.


## Operation and decisions

1. Sign in as Admin. Create an open service with a positive daily capacity, create its counters, create Staff and assign counter IDs. Assignment updates replace the list. Use 0 Sunday, 1 Monday through 6 Saturday. Changes that would invalidate issued capacity or close a booked day are rejected. Cancel eligible bookings before closing a service. Busy counters cannot be reassigned or disabled.
2. Register customers, check availability and book today through +15 inclusive. The facility zone defaults to Asia/Kolkata (override FacilityTimeZone). Audit timestamps are UTC. Cancelled tokens free capacity but never return their number. Completed and skipped tokens consume capacity.
3. Staff use assigned active counters. Call the lowest Waiting number today, then start and complete, or skip with a reason. Staff cancellations also require a reason. Advance bookings activate on demand on their date. No automatic no-show conversion or rollover; previous dates are not called. Already claimed work can be finished across midnight.
4. Use queue and token pages starting at 1 (50 records each). GET /api/staff lists staff and assigned IDs for administration in addition to the documented routes. Reports accept date and optional serviceId/counterId. Staff totals cover currently assigned services. Counter filters exclude unassigned tokens; historical service follows the token.
5. Position is one plus the lower Waiting count. Approximate minutes = customers ahead × mean of up to 20 recent positive same-service completed durations / active counters, with at least 3 samples. Null means unavailable. This assumes comparable throughput, not remaining time on busy counters or staffing levels. It is not a guarantee. Reports use start-to-completion and actual Waiting-entry-to-call times, not advance booking time.

The MVC transaction filter uses SQL Server serializable isolation and a shared scoped DbContext. Assignment, account, availability, sequence, FIFO and occupancy reads stay protected through commit. Unique service/date/number, filtered active-booking and occupied-counter indexes backstop writes. History and state commit together. Duplicate writes and SQL deadlock victims return 409; refresh before retrying. No automatic replay.

Login is a read-only operation outside the serializable transaction. Each API process limits login to 30 requests per source IP and five attempts per normalized email and source IP per 60-second window. Limited requests receive HTTP 429 with `Retry-After`. Requests from a different IP have their own account allowance. Behind a reverse proxy, configure trusted forwarded headers to preserve the client IP.

## SQL Server acceptance checks

Run these checks manually on a disposable development database. This repository does not run SQL Server integration tests, builds, or dependency audits automatically on pull requests. A successful local build verifies compilation. To verify concurrency and rollback, exercise simultaneous requests and failures against SQL Server.

On a fresh approved database, verify these with separate authenticated API sessions:

- Reject invalid credentials, inactive accounts, customer role escalation, other customers' history and unassigned staff actions.
- Test yesterday, today, +15, +16, closed days and duplicate bookings. Cancel and rebook: the next number increases. Restart the API and verify persistence.
- Race two customers for one remaining place; exactly one succeeds. Race two counters for one Waiting token, then two callers on one counter. Check one live claim, FIFO and one history event per successful transition.
- On the booked date, refresh twice: one system activation. Reject completion before start and skip without reason. Confirm completion/skip releases the counter and terminal tokens cannot be recalled.
- Compare report counts to issued tokens including cancellations. Check counter filters, null summaries without data, and ETA after three timed completions.

## Deferred

Separate Level 1 smart-rule and queue-validation enhancements, holiday exceptions and missed-day automation require a later decision. Level 2 forecasting, analytics, priority, time slots, notifications, real-time push, multiple facilities and web/mobile clients are outside this phase. The four supplied Markdown documents define this implementation; the original PDF was not in the supplied folder.

Suggested commit: `Implement Phase 1 digital queue API and SQL Server persistence`

Suggested PR: **Digital Queue: Phase 1 core application** — Adds authenticated customer, staff and admin workflows, atomic token allocation, FIFO processing, history, baseline estimates, daily reports and the initial EF migration. Include local SQL Server acceptance results before merge.

## Provider appointments

Apply the ProviderAppointments migration using the local setup above before running the API. An administrator can add counters and assign staff to starter or custom counters.

A provider is a service-specific counter, not the hospital entity. Customers can choose any provider (date-only FIFO) or select a named provider and a facility-local time. GET /api/services/{serviceId}/providers?date=YYYY-MM-DD returns remaining capacity and available times. POST /api/tokens accepts optional providerId and appointmentTime (HH:mm:ss) together. Cancelling releases the slot. The time is a preferred arrival time, not a call-time guarantee: call-next uses token order among shared and matching provider tickets for today.

Provider and administrator accounts use the existing Staff and Admin roles. Choose a service, provider and date for queue controls. Daily totals are scoped to the service and access rights, while search and status filters apply to the displayed page. Tracking refreshes every ten seconds.
