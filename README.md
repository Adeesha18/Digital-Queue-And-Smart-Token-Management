# Digital Queue and Smart Token Management

[Backend setup](BE/README.md) | [Frontend setup](FE/README.md)

- **BE/** contains the .NET 10 API, SQL Server data layer, and shared types. Run backend commands from BE.
- **FE/** contains the React and TypeScript web client. From FE, run npm ci and npm run dev. The Vite proxy targets http://localhost:5000 by default.

The React app is the supported client. The console client has been retired. Token history and administrator counter editing or reassignment are available through authenticated API endpoints documented in Swagger. The React app currently has no screens for those operations.

## Deployment and configuration

Each organization uses its own deployment and SQL Server database. There is no tenant switch. Development seeds a hospital on a fresh database only. For a clean setup set `$env:SeedDemo = "false"` before the first migration. Production should supply `ConnectionStrings__DigitalQueue`, `Jwt__Key` and `Urls` through private environment settings, serve HTTPS and proxy both /api and /hubs on the frontend origin. Do not commit credentials.

After signing in as Admin, open Organization to configure single-organization contact details, type, time zone, working days (with optional day-wise timings), named holidays, advance booking window, and token rules. Average service duration is configured individually under Services, where each service can inherit organization working hours or define custom hours within organization bounds, add breaks, preview capacity, and view actual vs. configured duration performance. Create counters and assign staff. Changing industry does not replace services or historical data. Customers see availability, working hours, breaks, estimated wait, and holiday closure reasons before booking a token or preferred time and can track live progress. See [calendar rules and API changes](BE/README.md#calendar-and-tracking-api).

## Run locally (PowerShell)

Install the .NET 10 SDK, SQL Server and Node.js 24. Start both terminals at the repository root. For a fresh setup, configure the JWT signing key as described in the [backend setup](BE/README.md).

### Terminal 1: Check SQL Server and apply migrations

The local configuration in [appsettings.json](BE/DigitalQueue/appsettings.json) uses Windows authentication:

```text
Server=localhost;Database=DigitalQueueTokenManagement;Integrated Security=True;TrustServerCertificate=True
```

```powershell
Set-Location BE
if (!(Test-Path .\.tools\dotnet-ef.exe)) {
    dotnet tool install dotnet-ef --version 10.0.5 --tool-path .tools
}
.\.tools\dotnet-ef.exe dbcontext info --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
.\.tools\dotnet-ef.exe migrations list --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

Confirm the server and database before updating. If any migrations are marked `(Pending)`, run:

```powershell
.\.tools\dotnet-ef.exe database update --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
.\.tools\dotnet-ef.exe migrations list --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

No pending entries means the database is up to date. The repository already includes `ProviderAppointments`; do not generate it again.

**SQL Server error 53 or Named Pipes error 40:** `dbcontext info` shows configuration, not proof of connectivity. Check that SQL Server is running and the server name matches the instance hosting your database. Use `localhost` for the default SQL Server instance. SQL Server Express LocalDB is separate: its default instance is `(localdb)\MSSQLLocalDB`, not `LocalDB`.

### Terminal 1: Start the API

Stay in `BE` and leave the API running:

```powershell
dotnet run --project DigitalQueue --urls http://localhost:5000
```

### Terminal 2: Start the frontend

```powershell
Set-Location FE
npm ci
npm run dev
```

Open [http://localhost:3000](http://localhost:3000). On subsequent runs, skip `npm ci` unless dependencies changed.

## Branches

Use master for the combined application. Start backend changes from BE/main and frontend changes from FE/main. Both branches contain the full repository so the API and client can be tested together. Merge changes through pull requests and sync shared changes back from master.

## Reviews

Use the [backend reviewer](.agents/skills/digital-queue-pr-review/SKILL.md) for BE changes and the [frontend reviewer](.agents/skills/digital-queue-fe-review/SKILL.md) for FE changes. For shared contracts, check both sides.
