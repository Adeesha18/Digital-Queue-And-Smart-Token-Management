---
name: digital-queue-fe-review
description: Review Digital Queue FE React, TypeScript, Vite and API integration changes in pull requests. Use for frontend or cross-stack reviews, not implementation or backend-only changes.
---

# Digital Queue frontend review

Read the merge-base diff against the actual PR target, then inspect the affected components, hooks, API client and matching BE controllers and DTOs. For mixed changes also apply the existing Digital Queue backend skill. Review only: do not edit, publish, approve, merge or mutate data.

## Trace the affected user journey

- Follow login through the in-memory session, permission loading, action visibility, request and refresh. During loading, errors, logout or user changes, never reuse another account's permissions or records. Check 401/403 behavior and retry paths. UI visibility cannot replace API enforcement.
- Match read, create, update and disable controls to the permissions returned by the API. Check disabled services, reactivation, open-day numbering and daily limits. Do not mistake deactivation or cancellation for permanent deletion.
- Verify that staff see only assigned services and active assigned counters. Changing service must clear an incompatible counter. Check revoked access, busy counters, duplicate submissions and stale responses after changing date, service or page.
- Trace customer booking, tracking and cancellation against owned tokens. Verify date-only values, facility timezone boundaries, capacity conflicts, FIFO call-next and valid Called / InService transitions. Confirm reasons are sent where required.
- Compare HTTP methods, routes, JSON names, nullable fields, enum values and validation errors with BE. Check that tokens and secrets stay out of logs, URLs, committed env files and client bundles.
- Check keyboard and mobile use, accessible names, focus, loading, empty and error states. Flag React effect dependencies, state coupling or repeated network work only with a concrete failure or measurable cost.

## Evidence

Inspect package scripts before running checks. From FE, use npm run build with installed dependencies; run relevant existing tests when available. Distinguish a type-check from browser validation. Do not claim a check passed if it was skipped.

Report introduced defects in severity order with changed file and line, triggering role and steps, impact, smallest fix and a regression check. Separate missing evidence from confirmed defects. If none are found, say so and identify untested workflows.
