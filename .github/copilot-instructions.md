# Copilot instructions

For pull request reviews, follow the repository's
[`Ai-code-review` skill](skills/Ai-code-review/SKILL.md). Review the entire
diff and relevant surrounding implementation, tests, configuration, and
dependency changes. Check for regressions and security issues; do not infer
frameworks, runtime behavior, or test commands that are not evidenced by the
repository.

Report only actionable issues introduced by the change. Every finding must
include exactly one severity (Critical, High, Medium, or Low), the changed file
path and line number, the problem, its impact, and a concrete recommendation.
Avoid duplicate comments, speculative findings, and findings outside the diff.
State important validation limits and say explicitly when no findings were
identified. Never approve or merge a pull request.
