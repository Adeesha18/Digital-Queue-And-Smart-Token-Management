# Digital Queue — API

One organization per deployment, shared FIFO and optional counter appointments, SQL Server, .NET 10.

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

Install the .NET 10 SDK, SQL Server and Node.js 24. In the first PowerShell terminal, start at the repository root. Install frontend dependencies before the first migration because the migration script builds both applications and stops if either build fails.

```powershell
npm.cmd --prefix FE ci
Set-Location BE
```

Run the remaining backend commands from this folder.

### Configure the API

Open [DigitalQueue/appsettings.json](DigitalQueue/appsettings.json) and update the existing sections with the values below. Keep the other settings in the file. Replace the JWT key and administrator password placeholders before use.

```json
{
  "ConnectionStrings": {
    "DigitalQueue": "Server=localhost;Database=DigitalQueueTokenManagement;Integrated Security=True;TrustServerCertificate=True;Connection Timeout=30"
  },
  "Jwt": {
    "Key": "<generated Base64 signing key>",
    "Issuer": "DigitalQueue",
    "Audience": "ConsoleClient",
    "AccessTokenExpirationMinutes": 600,
    "ClockSkewSeconds": 0
  },
  "Admin": {
    "Name": "Local Administrator",
    "Email": "admin@example.test",
    "Password": "<your local password>"
  },
  "Urls": "http://localhost:5000"
}
```

Set `Server` and `Database` to your local SQL Server instance and development database. The example uses Windows authentication. For SQL Server Express, use `Server=localhost\\SQLEXPRESS` inside the JSON string. For LocalDB, use `Server=(localdb)\\MSSQLLocalDB`. JSON requires two backslashes to represent one in the connection string.

Both `Jwt:Issuer` and `Jwt:Audience` must be nonempty. Generate a unique Base64-encoded signing key from at least 32 random bytes. Run the following in PowerShell and paste the output into `Jwt:Key`.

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

Database and JWT settings are read from this file only, for both API startup and EF tooling. Environment variables, user secrets and appsettings.local.json do not override these values. Restart after editing. Keep the real file private; do not stage local credentials. [AppCostant.cs](DigitalQueue.Common/Constant/AppCostant.cs) contains key names and shared non-secret application constants only.

### Apply database migrations

**Upgrade warning:** The current migration chain starts at `20261227180126_Initial_Migration`. It creates tables, not an incremental upgrade from earlier versions. If an existing database has different migration history, back it up and reconcile its schema and history before updating. Do not drop the database or rerun the initial migration over existing tables.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet build DigitalQueue.slnx
if (!(Test-Path .\.tools\dotnet-ef.exe)) {
    dotnet tool install dotnet-ef --version 10.0.5 --tool-path .tools
}
.\.tools\dotnet-ef.exe dbcontext info --no-build --project DigitalQueue.Data --startup-project DigitalQueue
```

Confirm the server and database shown by `dbcontext info`. For an existing database, check for pending migrations first:

```powershell
.\.tools\dotnet-ef.exe migrations list --no-build --project DigitalQueue.Data --startup-project DigitalQueue
```

To skip demo services, set `$env:SeedDemo = "false"` before the first update.

For a new database or pending migrations, run the update and verify the result.

```powershell
.\Migrate.ps1 Update
.\.tools\dotnet-ef.exe migrations list --no-build --project DigitalQueue.Data --startup-project DigitalQueue
```

A successful migration list should show no entries marked `(Pending)`. If EF reports that it cannot access the database, check that SQL Server is running, the server name matches the instance, and your Windows account has access. `dbcontext info` displays the configured target without testing connectivity.

**SQL Server error 53 or Named Pipes error 40:** `dbcontext info` shows configuration, not proof of connectivity. Check that SQL Server is running and the server name matches the instance hosting your database. Use `localhost` for the default SQL Server instance. SQL Server Express LocalDB is separate: its default instance is `(localdb)\MSSQLLocalDB`, not `LocalDB`.

### Create the first administrator

After migrations succeed, use the `Admin` settings from the configuration example to provision your local account. Choose your own email if needed and use a unique password of 10–128 characters.

```powershell
dotnet run --project DigitalQueue --no-build -- --provision-admin
```

When the command prints `Administrator created.`, clear `Admin:Password` in `appsettings.json`. The account and its hashed password are stored in SQL Server. Run the provisioning command once per account.

### Start and test the API

```powershell
dotnet run --project DigitalQueue --launch-profile DigitalQueue
```

Leave the API running on [localhost:5000](http://localhost:5000) and [start the frontend](../FE/README.md#local-setup) in a second terminal. Create staff accounts from the admin portal.

Open [Swagger UI](http://localhost:5000/swagger/index.html). Use the admin email and password with `POST /api/auth/login`, then paste the returned `accessToken` into **Authorize**.

### Migration commands

Choose a descriptive migration name and review the generated files before applying the migration. The existing migrations are sufficient for a fresh setup. The [model snapshot](DigitalQueue.Data/Migrations/DigitalQueueDbContextModelSnapshot.cs) tracks the schema used to generate the next migration.

```powershell
# Add a migration after changing the model
.\Migrate.ps1 Add -Name DescribeYourModelChange

# Apply pending migrations
.\Migrate.ps1 Update

# List migrations and their applied or pending status
.\.tools\dotnet-ef.exe migrations list --project DigitalQueue.Data --startup-project DigitalQueue

# Remove the latest migration if it has not been applied
.\.tools\dotnet-ef.exe migrations remove --project DigitalQueue.Data --startup-project DigitalQueue
```

Run these commands from `BE` after installing the local EF tool as shown above. The current migration list contains `20261227180126_Initial_Migration`.

If the latest migration is already applied to your local development database, inspect its `Down` method and back up any data you need before rolling back. Run `database update` with the previous migration ID, then run `migrations remove` from the block above. The target `0` rolls back all migrations and can drop tables and data created by the initial migration.

```powershell
# Replace PreviousMigrationId with the ID shown by migrations list
.\.tools\dotnet-ef.exe database update PreviousMigrationId --project DigitalQueue.Data --startup-project DigitalQueue
```

Run `.\Migrate.ps1 Check` to build the backend solution and frontend without invoking EF. After reviewing a generated migration, run `.\Migrate.ps1 Update` to rebuild both projects and apply it. Either build failing stops the command before EF runs.

### Starter services and counters

Development enables SeedDemo. On every `database update` once migrations are up to date, `StarterDataSeeder` idempotently seeds any missing starter data: the **General Hospital** organization (Mon–Sat 09:00–18:00, Sun closed), any missing weekday rows, and (when no services exist yet) General Consultation (15 min), Dental Consultation (30 min), Laboratory Services (10 min), Pharmacy (5 min), Billing and Payments (5 min) and Health Checkup (20 min) with their counters and lunch break. Fresh installations default to General Hospital. Production does not seed sample services. Set SeedDemo=false to disable examples explicitly.

The initial schema includes organization working days, named holidays and per-service duration. The seeder does not convert legacy data or migration histories.

Provision the first administrator separately using the command above. The administrator creates staff and assigns them to counters after signing in. Starter counters have no staff assignments.


## Operation and decisions

1. Sign in as Admin. Create an open service with a positive daily capacity, create its counters, create Staff and assign counter IDs. Assignment updates replace the list. Use 0 Sunday, 1 Monday through 6 Saturday. Changes that would invalidate issued capacity or close a booked day are rejected. Cancel eligible bookings before closing a service. Busy counters cannot be reassigned or disabled.
2. Register customers, check availability and book through the configured advance window (default +15 inclusive). The facility zone defaults to Asia/Kolkata (override FacilityTimeZone). Audit timestamps are UTC. Cancelled tokens free capacity but never return their number. Completed and skipped tokens consume capacity.
3. Staff use assigned active counters. Call the lowest Waiting number today, then start and complete, or skip with a reason. Staff cancellations also require a reason. Advance bookings activate on demand on their date. No automatic no-show conversion or rollover; previous dates are not called. Already claimed work can be finished across midnight.
4. Use queue and token pages starting at 1 (50 records each). GET /api/staff lists staff and assigned IDs for administration in addition to the documented routes. Reports accept date and optional serviceId/counterId. Staff totals cover currently assigned services. Counter filters exclude unassigned tokens; historical service follows the token.
5. Position is one plus the number of earlier eligible waiting entries. The tracker simulates FIFO on online counters, accounting for reservations, remaining work, local hours and breaks. After five positive samples it uses the mean of up to 20 recent durations rounded up, otherwise the service duration or organization default. A null estimate means no prediction is available, not zero. The appointment grid always uses configured duration.

## Calendar and tracking API

- GET /api/organization exposes public contact details. Admins use GET/PUT /api/organization/settings (returns `settings` and `timeZones`; category is fixed to Hospital). Settings manage a single organization's profile, time zone, working days with optional day-wise opening/closing hours, named holidays (`{ name, date }`), advance booking window, token padding, prefix, and appointment toggle. Average service duration is configured per service only. Time zone, holiday, and hour changes that conflict with existing services, counters, or active bookings return 409 with conflict details.
- POST/PUT service requests require a unique alphabetic prefix, mandatory `estimatedDurationMinutes`, and `inheritOrganizationHours` (when `false`, supply distinct `openDays` and matching `schedule` entries within organization weekday hours; when `true`, organization days and hours apply automatically while keeping service breaks). PUT also requires the current version. `GET /api/services/performance` returns configured vs. actual average duration (when at least 5 samples exist), active counters, and today's waiting count. `GET /api/services/booking-window` includes upcoming named holidays. `GET /api/services/{id}/providers?date=YYYY-MM-DD` returns availability, holiday/closure reason, working hours, average duration, waiting count, available counters, live estimated wait, next break, and bookable slots.
- PATCH /api/counters/{id}/availability takes offline, opens, closes, breaks and version. Staff can only toggle their assigned counter; admin hours must stay within service operating hours and additional breaks are combined. Busy counters must finish first.
- GET /api/tokens/{id}/position returns a full authorized snapshot. SignalR /hubs/queue uses bearer headers over long polling, not query-string credentials. Only affected users receive empty QueueChanged notifications after commit. Clients refetch on reconnect and periodically for clock-driven changes. Use a single API instance.
- From BE, run `dotnet test DigitalQueue.slnx` to run the xUnit scheduling, waiting-time and organization tests. No database is required.

The MVC transaction filter uses SQL Server serializable isolation and a shared scoped DbContext. Assignment, account, availability, sequence, FIFO and occupancy reads stay protected through commit. Unique service/date/number, filtered active-booking and occupied-counter indexes backstop writes. History and state commit together. Duplicate writes and SQL deadlock victims return 409; refresh before retrying. No automatic replay.

Login is a read-only operation outside the serializable transaction. Each API process limits login to 30 requests per source IP and five attempts per normalized email and source IP per 60-second window. Limited requests receive HTTP 429 with `Retry-After`. Requests from a different IP have their own account allowance. Behind a reverse proxy, configure trusted forwarded headers to preserve the client IP.

## SQL Server acceptance checks

Run these checks manually on a disposable development database. This repository does not run SQL Server integration tests, builds, or dependency audits automatically on pull requests. A successful local build verifies compilation. To verify concurrency and rollback, exercise simultaneous requests and failures against SQL Server.

On a fresh approved database, verify these with separate authenticated API sessions:

- Reject invalid credentials, inactive accounts, customer role escalation, other customers' history and unassigned staff actions.
- Test yesterday, today, +15, +16, closed days and duplicate bookings. Cancel and rebook: the next number increases. Restart the API and verify persistence.
- Race two customers for one remaining place; exactly one succeeds. Race two counters for one Waiting token, then two callers on one counter. Check one live claim, FIFO and one history event per successful transition.
- On the booked date, refresh twice: one system activation. Reject completion before start and skip without reason. Confirm completion/skip releases the counter and terminal tokens cannot be recalled.
- Compare report counts to issued tokens including cancellations. Check counter filters, null summaries without data, and ETA after five timed completions.

## Provider appointments

Apply the current migration to a fresh database using the local setup above before running the API. An administrator can add counters and assign staff to starter or custom counters.

A provider is a service-specific counter, not the hospital entity. Customers can choose any provider (date-only FIFO) or select a named provider and a facility-local time. GET /api/services/{serviceId}/providers?date=YYYY-MM-DD returns remaining capacity and available times. POST /api/tokens accepts optional providerId and appointmentTime (HH:mm:ss) together. Cancelling releases the slot. The time is a preferred arrival time, not a call-time guarantee: call-next uses token order among shared and matching provider tickets for today.

Provider and administrator accounts use the existing Staff and Admin roles. Choose a service, provider and date for queue controls. Daily totals are scoped to the service and access rights, while search and status filters apply to the displayed page. Tracking uses SignalR with a 15-second snapshot fallback.
