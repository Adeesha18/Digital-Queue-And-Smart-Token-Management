# Digital Queue — review instructions

## Review guidelines

For every pull request review, apply the repository's [Ai-code-review skill](.agents/skills/ai-code-review/SKILL.md). The rules below reproduce the supplied skill so review agents that read AGENTS.md also receive the full guidance. Use these rules for reviews only; do not treat them as implementation instructions.

# Ai code review

Review the complete proposed change against the surrounding implementation,
project conventions, and available tests. Follow this process:

1. Read the full diff and identify affected behavior, interfaces, data flows,
   configuration, and dependencies.
2. Read relevant callers, callees, schemas, tests, and existing error-handling
   patterns to establish context. Do not infer behavior from filenames or
   assumptions about an unknown stack.
3. Check each applicable area below. Trace realistic input and failure paths;
   consider both changed code and effects on existing behavior.
4. Report only distinct, actionable defects introduced by the change, with
   evidence and locations in changed lines. Do not make edits, approve, or
   merge changes as part of a review.
5. If there are no findings, say so explicitly. State any important validation
   limits, such as tests that were not run, without implying they passed.

## Review areas

- **Bugs and logic:** Check control flow, conditions, state transitions,
  boundary cases, null or missing values, concurrency, data integrity, and
  compatibility with existing behavior.
- **Security:** Look for exploitable authorization or authentication gaps,
  injection, unsafe deserialization, path traversal, cross-site scripting,
  request forgery, sensitive-data exposure, insecure cryptography, and
  improperly handled secrets. Explain the realistic threat and impact; do not
  report hypothetical risks without a code path.
- **Performance:** Identify material regressions such as unnecessary repeated
  work, unbounded operations, inefficient queries, avoidable allocations,
  blocking work, or resource leaks. Consider realistic input sizes and usage.
- **Quality and maintainability:** Flag correctness-affecting complexity,
  brittle assumptions, unsafe duplication, and violations of established
  project conventions. Do not request stylistic changes without a meaningful
  impact.
- **APIs and databases:** Check request and response contracts, validation,
  authorization, backward compatibility, pagination, transaction boundaries,
  query correctness, schema and migration safety, indexing where relevant, and
  consistency under failures.
- **Error handling:** Check that failures are surfaced and handled at the
  appropriate boundary; look for swallowed errors, misleading success results,
  unsafe retries, incomplete cleanup, and missing rollback or recovery.
- **Tests:** Check whether changed behavior and important edge cases are
  covered. Report a test gap only when it leaves a concrete regression risk
  unverified; do not ask for tests that merely restate implementation details.
  Check that tests assert observable behavior, include relevant failure and
  boundary cases, and are consistent with the project's actual test tooling.
- **Dependencies:** Review dependency and lockfile changes for known or
  clearly indicated vulnerabilities, suspicious sources, unnecessary
  additions, incompatible version changes, and supply-chain risks. Do not
  claim a vulnerability without evidence.

## Reporting requirements

Report each actionable finding once, at the narrowest relevant changed line.
Use this format:

> **Severity: High — `path/to/file.ext:123`**
> **Problem:** Describe the specific defect.
> **Impact:** Explain why it matters and when it can occur.
> **Recommendation:** Give a concrete corrective action.

Use only these severity levels:

- **Critical:** A broadly exploitable or catastrophic issue, such as
  unauthenticated compromise or irreversible widespread data loss.
- **High:** A serious security, data-integrity, or availability issue with
  substantial impact in a realistic scenario.
- **Medium:** A meaningful functional, security, or reliability defect with
  limited scope, a workaround, or narrower triggering conditions.
- **Low:** A minor but concrete defect or maintainability issue with limited
  impact.

Every finding must include the severity, exact file path and line number,
problem description, impact, and recommended solution. If a concern is not
actionable, is outside the changes, duplicates another finding, or depends on
unverified assumptions, omit it. Do not invent line numbers. If there are no
findings, say so explicitly and briefly note any important validation limits.
