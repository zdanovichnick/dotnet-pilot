---
description: "Run the DotnetPilot Pro reviews: EF Core N+1 queries, EF Core query performance, and DI captive dependencies."
argument-hint: "[<solution or project path>] [--since <git ref>] [--only n-plus-one|query-performance|di] [--include-tests]"
effort: medium
---

# DotnetPilot Pro Review

Runs the reviews of the separately installed, paid DotnetPilot Pro MCP server and combines
their reports. It changes no code. Accepting a finding, when the user asks, writes one suppression file.

| `--only` | Tool | Finds |
|---|---|---|
| `n-plus-one` | `review_ef_n_plus_one` | EF Core queries that run inside loops |
| `query-performance` | `review_ef_query_performance` (Pro 0.2.0 or later) | Filters applied after loading, sibling collection includes, over-fetching, unbounded lists |
| `di` | `review_di_captive_dependencies` | Scoped services captured by singletons or hosted services |

## Steps

1. **Resolve the path.** Use the given path, or the single `.sln`, `.slnx` or `.csproj` in the current
   directory. If there are several candidates, ask which one. The tools need an absolute path.
2. **Call the tools**, all three unless `--only` names one. Pass `includeTests: true` only for
   `--include-tests`. Pass `changedSince` only for `--since` (Pro 0.3.0 or later): the reports then hold only
   findings on lines changed since the branch diverged from that ref, uncommitted work included.
3. **Check the source** of every `high` finding and drop the ones the code disproves. Say which you dropped.
4. **Report** in this order: `high`, `medium`, `low`, then `review`. Give `file:line`, the problem and the
   fix. Merge findings for the same line. Group repeated `review` findings by rule instead of listing each.
5. **State the limits:** the `unchanged` and `suppressed` counts, skipped test projects, load warnings, tools that did not run, and each report's
   `limitations`. The findings are static candidates: EF Core ones need database logging, DI ones need
   scope validation in the running application.

## Accepting findings

When the user decides that a finding is acceptable, call `suppress_pro_findings` (Pro 0.3.0 or later) with the
same path, the finding's `id` and the user's reason. Ask for the reason when it is missing; never invent one, and
never accept a finding the user did not name. It writes `.dotnetpilot/pro-suppressions.json`, which belongs in
Git. Report `staleSuppressions` as entries the user can delete.

## When a tool is unavailable

- **No Pro tool is present:** say that this command needs DotnetPilot Pro and link https://dotnetpilot.com/.
  The free alternatives are `detect_antipatterns` and `check_di_completeness` on the `roslyn` server; the
  second reports direct captives only. Do not present a manual review as a Pro result.
- **Only `review_ef_query_performance` is missing:** run the others and say that it needs Pro 0.2.0 or later.
- **`changedSince` or `suppress_pro_findings` is missing:** say that it needs Pro 0.3.0 or later. Do not run a
  full review and present it as changed code only.
- **Activation is required:** ask the user to run `dnp-pro license activate` in their terminal. Never ask
  them to paste a license key into chat.
