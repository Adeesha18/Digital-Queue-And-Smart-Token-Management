# Digital Queue and Smart Token Management

[Backend setup](BE/README.md) | [Frontend setup](FE/README.md)

Digital Queue manages appointments and walk-in-style queue tickets for **one hospital per deployment**. A customer books a service, follows a token in the browser and sees which counter to visit when called. The same token represents both the booking and its place in the queue.

## How the project works

1. **Admin configures the hospital.** Set the time zone, working days, opening hours, holidays and advance booking window. The organization type is fixed to Hospital. Each service has its own token prefix, daily limit and average duration. It can inherit hospital hours or use shorter hours, with breaks. Create counters and assign staff to them.
2. **Customer books a token.** Choose a service and date. A shared ticket can be called at any eligible counter. A named appointment reserves a particular counter and a preferred arrival time. The time does not give priority or guarantee when service starts.
3. **The API checks availability.** It checks the hospital calendar, service capacity, duplicate bookings and any requested slot. Slots must fit entirely inside a working interval. A successful booking receives the next number for that service and hospital-local date.
4. **Staff call the next customer.** An assigned staff member selects an open, online, unoccupied counter. The API calls the lowest-numbered waiting ticket eligible for that counter. Staff can start and complete service, or skip a called ticket with a reason.
5. **Customer tracks progress.** The ticket shows its status, position, people ahead, estimated wait and relevant serving counters. Administrators and staff can review daily activity within their access permissions.

### Ticket lifecycle

```mermaid
stateDiagram-v2
    [*] --> Booked : Future date
    [*] --> Waiting : Today
    Booked --> Waiting : Activated on booking date
    Booked --> Cancelled
    Waiting --> Cancelled
    Waiting --> Called : Call next
    Called --> InService : Start
    Called --> Skipped : Skip with reason
    InService --> Completed : Finish
```

Future bookings become eligible when the API processes the queue on their booking date. A called ticket occupies its counter until completion or skipping. Cancellation frees booking capacity but never reuses the issued number.

### How position and wait time differ

**Position** is one plus the number of earlier eligible waiting tickets. For example, if GEN010 is in service, GEN011 was cancelled and GEN012 and GEN013 are waiting in the same shared queue, GEN013 is **second**, with **one person ahead**. GEN010 affects the wait but is no longer waiting.

**Estimated wait** accounts for the work remaining at each online counter, earlier tickets, reservations, breaks and closing time. The API uses the configured service duration until it has five valid samples, then uses the rounded-up mean of up to 20 recent completions. If no eligible counter can fit the service today, the estimate is unavailable rather than zero.

## Architecture

The React client talks to one ASP.NET Core API. The API owns scheduling, authorization and queue decisions. Only the backend accesses SQL Server.

```mermaid
flowchart TD
    UI["React + TypeScript · Vite"] -->|"HTTPS/HTTP REST · JSON + bearer JWT"| API["ASP.NET Core controllers"]
    API --> Services["Application services"]
    Services --> Data["Repositories and EF Core DbContext"]
    Data --> SQL[("SQL Server")]
    Tx["Request transaction"] -.->|"Wraps controller actions"| API
    Tx -->|"After a successful commit"| Hub["SignalR queue hub"]
    Hub -->|"QueueChanged notification"| UI
```

| Component | Responsibility |
| --- | --- |
| [Frontend](FE/src/) | Sign-in, admin settings, booking, staff controls and [live ticket tracking](FE/src/modules/queue/TicketTracking.tsx). The [API client](FE/src/config/api.ts) centralizes URLs and authentication headers. |
| [DigitalQueue](BE/DigitalQueue/) | .NET 10 Web API. [Controllers](BE/DigitalQueue/Controllers/) expose endpoints; [services](BE/DigitalQueue/Services/) enforce business rules and access checks. |
| [DigitalQueue.Data](BE/DigitalQueue.Data/) | EF Core entities, SQL Server mappings, repositories, migrations and the [database context](BE/DigitalQueue.Data/DigitalQueueDbContext.cs). |
| [DigitalQueue.Common](BE/DigitalQueue.Common/) | Shared role and status enums plus [application constants](BE/DigitalQueue.Common/Constant/AppCostant.cs). |

### What happens when staff click Call next?

1. The client sends `POST /api/counters/{counterId}/call-next`. The API validates the JWT and permissions. [RequestTransaction](BE/DigitalQueue/Services/RequestTransaction.cs) opens a serializable transaction and checks the current account.
2. [QueueService](BE/DigitalQueue/Services/QueueService.cs) checks the assignment, schedule and occupancy. [QueueRepository](BE/DigitalQueue.Data/Repositories/QueueRepository.cs) selects the first eligible ticket. The status change and history entry commit together.
3. After commit, [QueueHub](BE/DigitalQueue/Services/QueueHub.cs) notifies affected users without sending customer records. The tracking screen requests `GET /api/tokens/{tokenId}/position` again. The API verifies access before returning the [ticket snapshot](BE/DigitalQueue/Services/TicketTracker.cs).
4. The client reconnects automatically and refreshes the snapshot every 15 seconds to recover missed updates and account for elapsed time.

### Database design

- **Hospital calendar:** `ServiceProviders` holds the hospital profile. `OrganizationWorkingDays` and `OrganizationHolidays` define its calendar. `Services` and `ServiceSchedule` define service-specific availability. [ServiceCalendar](BE/DigitalQueue/Services/ServiceCalendar.cs) combines these rules with counter hours and breaks.
- **Access:** `Users` holds accounts. `StaffCounterAssignments` links staff to the counters they can operate. Each counter belongs to a service.
- **Queue:** `TokenSequence` tracks the last issued number per service and date. `Tokens` stores the customer, service, requested provider, actual serving counter and status. Unique indexes guard against duplicate numbers, conflicting active reservations and two tickets occupying the same counter.
- **Audit:** `QueueHistory` records ticket transitions. `ConfigurationHistory` records administrative configuration changes.

## Deployment and configuration

Development seeds **General Hospital** and six example services on a fresh database. Set `$env:SeedDemo = "false"` before the first migration to start without example services. See the [backend calendar and API guide](BE/README.md#calendar-and-tracking-api).

Runtime SQL access, EF migration tooling and JWT signing and validation read `ConnectionStrings:DigitalQueue` and `Jwt` from [appsettings.json](BE/DigitalQueue/appsettings.json). Keep credentials out of Git. In production, serve HTTPS and proxy both `/api` and `/hubs` on the frontend origin.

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

Confirm the server and database before updating. The current initial migration targets an empty database. If your database was created with an older migration chain, see the [upgrade warning](BE/README.md#apply-database-migrations) first. If any migrations are marked `(Pending)`, run:

```powershell
.\.tools\dotnet-ef.exe database update --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
.\.tools\dotnet-ef.exe migrations list --project DigitalQueue.Data --startup-project DigitalQueue -- --environment Development
```

On a fresh database, no pending migrations means the schema is up to date. Before the first admin sign-in, [provision the first administrator](BE/README.md#create-the-first-administrator). Staff accounts are then created from the admin portal.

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
