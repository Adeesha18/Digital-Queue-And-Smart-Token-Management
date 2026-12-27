---
name: digital-queue-fe-review
description: Review Digital Queue FE React, TypeScript, Vite, provider appointments, admin staff/counter management and API integration changes in pull requests. Use for frontend or cross-stack reviews, not implementation or backend-only changes.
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

## Admin workflows

- When management changes, trace Services -> Counters -> Staff. Check permissions for each tab and action, including creation, deactivation and reactivation. Staff may select assigned counters, not grant themselves access. Verify server enforcement separately.
- Check service selection, counter creation against an active service, staff creation, status PATCH requests and refresh after success. Never expose passwords in logs or retain them after success. For busy counters or upcoming appointments, show the API error without reporting success or losing edits.
- PUT /api/staff/{staffId}/counters replaces all assignments. Load the complete selection across services before enabling save. If A is assigned and the admin adds B, send both IDs, not just B. Check partial load failures, disabled checkboxes omitted by FormData, intentional clearing with an empty array and switching staff during a request. Do not silently drop hidden assignments.

## Appointments and live queues

- Check GET /api/services/{serviceId}/providers?date=... against the selected service and facility date. Changing date, service or provider must invalidate incompatible selections. A named provider sends both providerId (counter ID) and appointmentTime; shared FIFO sends neither. Verify slot conflicts, closed days, exhausted capacity and cancellation refresh.
- Verify that a reserved token cannot be called at another counter. Keep the requested provider distinct from the serving counter. Check that tracking and dashboard polling stop on logout or unmount, ignore stale results and do not reset edits. Distinguish page filters from report totals and never present a preferred arrival time as a guaranteed call time.

## Evidence

Inspect package scripts before running checks. From FE, use npm run build with installed dependencies; run relevant existing tests when available. Distinguish a type-check from browser validation. Do not claim a check passed if it was skipped.

Report introduced defects in severity order with changed file and line, triggering role and steps, impact, smallest fix and a regression check. Separate missing evidence from confirmed defects. If none are found, say so and identify untested workflows.
