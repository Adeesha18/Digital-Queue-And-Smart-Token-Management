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

## Local setup (PowerShell, from the BE folder)

Install the .NET 10 SDK and SQL Server. Use an **approved, new local development database**. This example uses the default local instance with Windows authentication. Change the instance name if needed. Do not point these commands at an existing shared database. TrustServerCertificate is for local development only.

Set `ConnectionStrings:DigitalQueue` in Development user secrets or the ignored `DigitalQueue/appsettings.local.json` file. For deployed environments, set `ConnectionStrings__DigitalQueue` through your deployment's secret store. For a local database with Windows authentication, use a connection string such as `Server=localhost;Database=DigitalQueueTokenManagement;Integrated Security=True;TrustServerCertificate=True`.

Supply a unique, stable signing key through `Jwt__Key` or Development user secrets. For a new local setup, generate and store it with PowerShell 7. Startup requires a Base64 key containing at least 32 random bytes. Use `Jwt:AccessTokenExpirationMinutes` to set how long new tokens last (60 minutes by default).

The default token issuer is `DigitalQueue` and the audience is `DigitalQueue.Clients`. Set `Jwt__Issuer` and `Jwt__Audience` if your deployment uses different values. Changing either value invalidates existing tokens that use the old value.

```powershell
dotnet user-secrets set 'Jwt:Key' ([Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))) --project DigitalQueue
```

```powershell
dotnet restore DigitalQueue.slnx
dotnet build DigitalQueue.slnx --no-restore
if (!(Test-Path .tools/dotnet-ef.exe)) {
    dotnet tool install dotnet-ef --version 10.0.5 --tool-path .tools
}
.\.tools\dotnet-ef.exe dbcontext info --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

### Database migrations

Verify the server and database printed by `dbcontext info` above. Stay in `BE` to list and apply pending migrations before starting the API. See the [local run guide](../README.md#run-locally-powershell) for connection troubleshooting and startup commands.

```powershell
.\.tools\dotnet-ef.exe migrations list --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
.\.tools\dotnet-ef.exe database update --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

When you change the EF model, replace `YourMigrationName` with a descriptive name, generate the migration, and review the generated files before applying it. The [model snapshot](DigitalQueue.Data/Migrations/DigitalQueueDbContextModelSnapshot.cs) tracks the schema used to generate the next migration.

```powershell
.\.tools\dotnet-ef.exe migrations add YourMigrationName --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

### City General Hospital development data

On an approved local development database, opt in to seed the active City General Hospital provider, five accounts, and six active services. The seeder hashes each password on account creation.

| Account | Email | Role | Password setting under `HospitalSeed:Passwords` |
| --- | --- | --- | --- |
| Hospital Admin | hospital.admin@example.com | Admin | `Admin` |
| Hospital Staff 1 | hospital.staff1@example.com | Staff | `Staff1` |
| Hospital Staff 2 | hospital.staff2@example.com | Staff | `Staff2` |
| Hospital Staff 3 | hospital.staff3@example.com | Staff | `Staff3` |
| Default Customer | customer@example.com | Customer | `Customer` |

Choose a unique password for each account and save it in local user secrets before starting the API with its Development launch profile. In PowerShell 7, use masked prompts to enter the passwords.

```powershell
foreach ($account in 'Admin', 'Staff1', 'Staff2', 'Staff3', 'Customer') {
    $seedPassword = Read-Host "Password for ${account}" -MaskInput
    dotnet user-secrets set "HospitalSeed:Passwords:${account}" $seedPassword --project DigitalQueue
    if ($LASTEXITCODE -ne 0) { throw "Could not save the password for ${account}." }
}
Remove-Variable seedPassword
dotnet user-secrets set 'HospitalSeed:Enabled' 'true' --project DigitalQueue
dotnet run --project DigitalQueue
```

Admin and Staff accounts are linked to the hospital. The Customer account has no provider assignment. Customers and admins can list the six hospital services through `GET /api/services`. Staff service visibility follows existing counter assignments. Seeded services initially open seven days a week with a daily limit of 30 tokens each.

Subsequent startup runs preserve existing accounts, passwords, and service settings. Change `HospitalSeed:Enabled` to `false` to stop future seed runs. The development records persist in the database.

### Manual administrator setup

After configuring SQL Server and applying migrations, open **Windows Command Prompt (cmd.exe)** in the `BE` folder. From the repository root, use `cd BE`.

Run the command from `BE`. It targets the runnable API project at [DigitalQueue/DigitalQueue.csproj](DigitalQueue/DigitalQueue.csproj). The provisioning code is in [DigitalQueue/Program.cs](DigitalQueue/Program.cs). The API uses `DigitalQueue.Data` for database access and `DigitalQueue.Common` for shared types. The build resolves both dependencies automatically.

Paste this single command to build the API and create an administrator.

```cmd
powershell.exe -NoProfile -Command "$env:Admin__Name = Read-Host 'Administrator name'; $env:Admin__Email = Read-Host 'Administrator email'; $password = Read-Host 'Administrator password' -AsSecureString; $env:Admin__Password = [System.Net.NetworkCredential]::new('', $password).Password; dotnet run --project DigitalQueue --launch-profile DigitalQueue -- --provision-admin; exit $LASTEXITCODE"
```

Enter a display name (up to 150 characters), the email address you'll use to sign in, and a unique password of 10–128 characters. The password prompt masks what you type. When you see `Administrator created.`, start the API with `dotnet run --project DigitalQueue` and sign in using that email and password.

You can also provision the administrator directly in PowerShell 7.

```powershell
$env:Admin__Name = Read-Host 'Administrator name'
$env:Admin__Email = Read-Host 'Administrator email'
$env:Admin__Password = Read-Host 'Administrator password' -MaskInput
try {
    dotnet run --project DigitalQueue --no-build -- --provision-admin
} finally {
    Remove-Item Env:Admin__Name, Env:Admin__Email, Env:Admin__Password
}
dotnet run --project DigitalQueue --no-build
```

Provisioning is a one-time CLI operation. Changing the signing key invalidates existing JWTs. Environment variables and .NET user secrets in Development can override the API settings. Passwords are hashed with ASP.NET Core Identity.

## Test the API with Swagger

With the API settings filled in, start the API in Development from the repository root.

```powershell
dotnet run --project DigitalQueue
```

Open [Swagger UI](http://localhost:5000/swagger/index.html). Run `POST /api/auth/login`, copy the returned `accessToken`, and paste it into **Authorize**. Swagger adds the Bearer prefix when sending requests to protected endpoints.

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

Apply the ProviderAppointments migration using the local setup above before running the updated API. The optional Development hospital seed adds named counters with staff assignments for seeded departments without counters. Existing counter assignments are preserved.

A provider is a service-specific counter, not the hospital entity. Customers can choose any provider (date-only FIFO) or select a named provider and a facility-local time. GET /api/services/{serviceId}/providers?date=YYYY-MM-DD returns remaining capacity and available times. POST /api/tokens accepts optional providerId and appointmentTime (HH:mm:ss) together. Cancelling releases the slot. The time is a preferred arrival time, not a call-time guarantee: call-next uses token order among shared and matching provider tickets for today.

Provider and administrator accounts use the existing Staff and Admin roles. Choose a service, provider and date for queue controls. Daily totals are scoped to the service and access rights, while search and status filters apply to the displayed page. Tracking refreshes every ten seconds.
