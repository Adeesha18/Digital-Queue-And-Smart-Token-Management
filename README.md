# Digital Queue and Smart Token Management

[Backend setup](BE/README.md) | [Frontend setup](FE/README.md)

- **BE/** contains the .NET 10 API, SQL Server data layer, console client and integration tests. Run backend commands from BE.
- **FE/** contains the React and TypeScript web client. From FE, run npm ci and npm run dev. The Vite proxy targets http://localhost:5000 by default.

## Branches

Use master for the combined application. Start backend changes from BE/main and frontend changes from FE/main. Both branches contain the full repository so the API and client can be tested together. Merge changes through pull requests and sync shared changes back from master.

## Reviews

Use the [backend reviewer](.agents/skills/digital-queue-pr-review/SKILL.md) for BE changes and the [frontend reviewer](.agents/skills/digital-queue-fe-review/SKILL.md) for FE changes. For shared contracts, check both sides.
