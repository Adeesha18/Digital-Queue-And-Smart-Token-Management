# GitHub Copilot PR code review — Digital Queue

For FE/ changes, read and apply the [frontend review skill](../.agents/skills/digital-queue-fe-review/SKILL.md). For mixed changes, apply both project skills and compare the UI, API, persistence and tests. Report a shared root cause once.

For any affected workflow, check these contracts even if a linked skill is unavailable:
- Admin manages services, counters and staff. Staff cannot self-assign. Saving staff counter IDs replaces the full set across services; missing or disabled UI options must not silently revoke access.
- Shared bookings omit both provider and time. Named appointments use a service counter and a facility-local slot. Check slot conflicts, stale selections, cancellation and capacity across both booking modes.
- Admin and assigned Staff can operate queues. Call the earliest eligible shared or matching provider token, not another provider's reservation. Called and InService both occupy the counter. Check patient data scope in queues, tracking and reports.

When reviewing backend pull requests in this repository, apply the repository's Digital Queue PR review skill at `.agents/skills/digital-queue-pr-review/SKILL.md`. Read that skill before evaluating the diff. It contains the project-specific business invariants, roles, .NET architecture, SQL Server concurrency constraints, Clean Code/SOLID guidance, and report format.

For backend pull requests on any target branch:
- Review the actual merge-base diff and surrounding code, not just filenames or a successful build.
- Prioritize authorization/ownership, service and staff-counter scope, booking limits, unique token sequences, FIFO ordering, competing calls, atomic transitions and audit history, migration safety, React client and API compatibility, and regressions.
- Report only concrete, introduced, verifiable problems. Include severity (Critical/High/Medium/Low), the changed file and exact line, trigger, impact, and smallest corrective action. Do not fabricate line numbers or test results.
- Follow the skill's advisory verdict and review-report format. Distinguish unknowns from proven defects.
- Do not alter source code or data, apply migrations, approve or merge PRs on the reviewer's behalf.

The detailed skill is the single source of truth for this review workflow. Do not substitute the older generic `ai-code-review` skill when this project-specific skill is available.
