# Contributing to DotnetPilot

This repository is the plugin source: Markdown (agents, commands, skills), Node scripts (hooks)
and one .NET project (the Roslyn MCP server). [CLAUDE.md](CLAUDE.md) holds the authoring rules;
read it before you change an agent, a command or a hook.

## What you need

| For | Install |
| --- | --- |
| Hooks, scripts, consistency checks | Node.js 22 (18 is the minimum the hooks support) |
| The Roslyn server and its tests | .NET 10 SDK |
| Mod tests and manifest validation | Claude Code CLI (`npm install -g @anthropic-ai/claude-code`) |

`mcp/dotnet-pilot-mcp-roslyn/global.json` pins the .NET 10 SDK, and CI and the NuGet release build
install from that file, so do not loosen it. If your machine has only the .NET 11 SDK, `dotnet test`
stops with "A compatible .NET SDK was not found": install the .NET 10 SDK next to it. The SDKs
install side by side.

## Checks to run before a pull request

```sh
node hooks/__tests__/run.js                      # every hook against fixture payloads
node hooks/__tests__/check-consistency.js        # versions, frontmatter, README tables, references
node --test scripts/build-host-plugins.test.js   # Codex and Cursor packages
node --test scripts/bump-version.test.js
```

When you change the Roslyn server:

```sh
dotnet test mcp/dotnet-pilot-mcp-roslyn/DotnetPilot.Mcp.Roslyn.slnx
dotnet build samples/SmokeSolution/SmokeSolution.slnx
node scripts/smoke-roslyn.js --verbose
```

The integration tests load `samples/SmokeSolution` and restore it on first use. Set
`DNP_TEST_SOLUTION` to run them against another solution. `samples/SmokeSolution` holds planted
defects that the tools must find and look-alike code that they must not report: do not fix the
defects, and keep `Smoke.Application/Controls.cs` free of real ones.

Tests define the expected behaviour. If a test fails, fix the code, not the test, unless the
behaviour itself is meant to change.

## Conventions

- Hooks are advisory: exit 0 and give guidance through `additionalContext`. A hook that blocks needs
  a safety reason and an opt-in key.
- A hook, a command or an agent that writes outside the project directory must be listed in the
  README section "What it changes on your machine", with its switch.
- Commit messages follow Conventional Commits with the area as scope: `fix(Roslyn): …`,
  `feat(hooks): …`.
- Comments explain the code as it is. Do not reference tickets, plans or the conversation that
  produced a change.

## Releasing

1. `node scripts/bump-version.js X.Y.Z` sets the plugin version in the four files that carry it and
   opens the CHANGELOG section. The Roslyn server has its own `<Version>` in
   `mcp/dotnet-pilot-mcp-roslyn/src/DotnetPilot.Mcp.Roslyn/DotnetPilot.Mcp.Roslyn.csproj`; bump it
   when the server changed.
2. Fill in the CHANGELOG section and the README "New in" block.
3. Push to `master` and wait until the `hooks`, `roslyn` and `host-plugins` workflows are green.
4. Tag that commit `vX.Y.Z` and push the tag. The `publish-nuget` workflow then waits for approval
   of the `production` environment, pushes the server to NuGet when its version is new, and creates
   the GitHub Release from the CHANGELOG section.
