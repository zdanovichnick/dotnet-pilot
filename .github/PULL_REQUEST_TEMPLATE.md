## Summary
<!-- Why this change exists and what it does, in 1 to 3 sentences. -->

## Changes
<!-- Grouped by area: hooks, agents, commands, skills, Roslyn server, docs. -->

## Risk and rollout
<!-- Only when there is any: a hook that writes outside the project, a changed tool result shape, a version users must update to. -->

## Checks
- [ ] `node hooks/__tests__/run.js`
- [ ] `node hooks/__tests__/check-consistency.js`
- [ ] `node --test scripts/build-host-plugins.test.js`
- [ ] Roslyn server changed: `dotnet test` and `node scripts/smoke-roslyn.js`
- [ ] CHANGELOG entry under Unreleased
