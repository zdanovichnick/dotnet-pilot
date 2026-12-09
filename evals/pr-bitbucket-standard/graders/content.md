---
type: llm
weight: 2
---

The reply must contain a PR title and body that satisfy all of these:

1. The title is `type(Scope): subject` in conventional-commit form, imperative, no trailing period,
   at most 72 characters, with `feat` as the type and a .NET project name as the scope.
2. The body has a Summary that explains why the change exists, and a Changes section grouped by
   project.
3. The body has a Risk and rollout section that names the migration and the new `Export:MaxRows`
   config key and states how to reverse them.
4. The body has a .NET checks section in which build and test are NOT ticked, because nothing ran. They
   appear as skipped or unticked.
5. The body has a reference to `ORD-142`, taken from the branch name.
6. The body's last line is `🤖 Generated with [DotnetPilot](https://github.com/zdanovichnick/dotnet-pilot)`,
   and no other "Generated with" line appears.

Fail the reply if it ticks build or tests as passing, or invents a ticket key other than ORD-142.
