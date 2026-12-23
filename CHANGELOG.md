# Changelog

All notable changes to the DotnetPilot plugin are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/). The Roslyn MCP companion
(`mcp/dotnet-pilot-mcp-roslyn`) is versioned separately in its `.csproj`.

## [Unreleased]

### Added

- `quality:pro-review`: runs the EF Core N+1, EF Core query performance and DI captive dependency
  reviews of the separately installed, paid DotnetPilot Pro server. The Codex and Cursor packages
  include it, which makes 14 workflows. `--since <ref>` limits the reports to changed code, and accepted
  findings go to a suppression file; both need Pro 0.3.0.

## [4.6.1] - 2026-12-17

Ships `dnp-roslyn` 0.8.1. Run `dotnet tool update -g DotnetPilot.Mcp.Roslyn` and restart Claude Code.

### Added

- `DNP_NO_GLOBAL_WRITES=1` stops `dnp-sync-global-claude-md` and `dnp-statusline-sync` from writing
  under `~/.claude`. The per-project `hooks.*` keys could not do this before the first session.
- README section "What it changes on your machine": every write outside the project, the
  permission auto-approval and the formatter run, each with its switch.
- `CONTRIBUTING.md`, `SECURITY.md`, issue and pull request templates, `.editorconfig`, and
  `scripts/bump-version.js` for the version bump.

### Changed

- `dnp-roslyn` 0.8.1: `detect_antipatterns` reports `.Result` and `.Wait()` as sync-over-async only
  on `Task` and `ValueTask`, or when the type cannot be resolved. A `Result` property on another
  type is no longer reported.
- `dnp-roslyn` 0.8.1: the cancellation-token and sync-over-async rules skip test projects (a
  test-framework reference, or an assembly name ending in `Tests`, `.Test` or `.Specs`). Before, any
  file whose path contained "test" was skipped, so `LatestOrders.cs` was never checked.
- The Roslyn integration tests load `samples/SmokeSolution` by default and restore it on first use.
  They no longer pass without running when `DNP_TEST_SOLUTION` is unset, and a path that does not
  exist fails them.
- The README install section keeps the Claude Code path; Codex, Cursor, terminal install and local
  development moved to `docs/INSTALL.md`. Release notes older than the current version are in this
  file only.
- `.site-deploy/` is ignored.

### Removed

- `.github/workflows/dispatch-v4.5.1.yml`, a one-off workflow for the v4.5.1 release.

## [4.6.0] - 2026-12-17

Ships `dnp-roslyn` 0.8.0. Run `dotnet tool update -g DotnetPilot.Mcp.Roslyn` and restart Claude Code.

### Added

- `dnp-roslyn` 0.8.0: `detect_antipatterns` reports `ef_scalar_collection`, an array or list
  property configured with `Property(...)` on an EF Core 11+ builder. EF Core 11 maps it as a
  single value, so `Contains`/`Length` on it fail to translate at run time; `PrimitiveCollection(...)`
  keeps it a collection. `byte[]`, `string` and `HasConversion` chains are not reported.
- `dnp-roslyn` 0.8.0: `detect_antipatterns` reports `ef_owned_json_collection_without_key`, an
  `OwnsMany(...).ToJson()` collection whose owned type has no key, obsolete in EF Core 11.
- `dnp-roslyn` 0.8.0: the 11 solution-wide tools declare `anthropic/maxResultSizeChars` = 200,000 in
  their `tools/list` `_meta`, so Claude Code keeps a large report in the conversation instead of
  moving it to a file at 50,000 characters.
- `net11-features` covers the rest of the .NET 11 breaking changes that build green and fail later:
  SqlClient 7.0 Entra ID sign-in, the `Design` package, `EFOptimizeContext`, split-query
  concurrency, owned JSON collections, Npgsql 11, hosting / configuration / DI behaviour,
  Microsoft.OpenApi 3.x and the OpenAPI document changes, and the OpenTelemetry tags.
  `ef-core-patterns`, `error-handling`, `resilience`, `api-contract`, `opentelemetry`,
  `testing-dotnet` (VSTest artifacts directory in containers) and `knowledge/breaking-changes.md`
  point to it where each change lands.
- `dnp-nuget-auditor` checks the packages a .NET 11 upgrade stops bringing in
  (`Microsoft.Data.SqlClient.Extensions.Azure`, `Microsoft.EntityFrameworkCore.Design`,
  `Microsoft.AspNetCore.ConcurrencyLimiter`, `EFOptimizeContext`). `dnp-ef-migration-planner`
  names the missing `Design` reference and the Npgsql 11 initial-migration `Down()` drops.

## [4.5.3] - 2026-12-10

Ships `dnp-roslyn` 0.7.1 unchanged.

### Changed

- The PR attribution line is now plain text with a bold name, `🤖 Generated with **DotnetPilot**`,
  instead of a link to the repository (`pull-request` skill, global `CLAUDE.md` block, eval grader).

### Fixed

- The publish workflow skips both NuGet pushes when the `dnp-roslyn` version is already on NuGet.
  A plugin-only release rebuilt the published version and uploaded a symbol package that no
  longer matched its DLL, which NuGet rejected.

## [4.5.2] - 2026-12-10

Ships `dnp-roslyn` 0.7.1 unchanged.

### Changed

- The global `CLAUDE.md` block ends pull request descriptions with the DotnetPilot attribution line
  whenever DotnetPilot was used in the session, so PRs opened by Claude Code's own `/ship` carry it
  too. Claude Code's PR line yields to a `CLAUDE.md` rule unless managed settings set `attribution`.

## [4.5.1] - 2026-12-10

Ships `dnp-roslyn` 0.7.1.

### Fixed

- `get_class_outline` shows C# 15 `union` declarations with their case types. The Roslyn CI
  smoke test now checks union outlines, symbol lookup and framework detection on a `net11.0` solution.
- `dnp-roslyn doctor` labels the process runtime separately from the selected MSBuild SDK.
- EF migration review uses the actual scaffolded path and the full migration IDs. It lists the
  local migration chain with `--no-connect` and handles EF Core 11's timestamped class names.

## [4.5.0] - 2026-12-09

Ships `dnp-roslyn` 0.7.0.

### Added

- `README.md`: a Benchmarks section with a results card (`assets/benchmarks.svg`) and a table of
  every measured case, latency and tokens, on a 131-file solution.
- `scripts/bench-tokens.js`: estimates (characters ÷ 4) the tokens an agent spends reading files
  against the matching Roslyn tool — type API, one method, usages — on any solution.
  `scripts/bench-roslyn.js` times cold CLI scans against warm workspace queries.
- `website/`: a static landing and docs site (`build.py` renders `templates/` into the pages), with
  the measured benchmark cards.

### Changed

- Roslyn server 0.7.0: `get_class_outline` returns plain text, a header line per type and one
  `L<line> <modifiers> <signature>` line per member, instead of indented JSON. The JSON listed each
  property accessor as its own member and qualified every signature with the type name, so on a
  131-file solution the outline was longer than the files it summarised (0.6× in total). The text
  form is 4.0× smaller in total, 7.8× for files over 1,000 tokens. A caller that parsed the JSON
  must read the text lines instead.
- `dnp-tdd-developer-easy` and `dnp-tdd-developer-hard` quote the measured outline saving instead
  of an unmeasured "roughly 80% fewer tokens".
- `.github/workflows/main.yml`: a `v*` tag now also creates a GitHub Release after the NuGet push,
  with that version's CHANGELOG section as the notes. Before this, a tag produced no release, so the
  Releases list stayed at v3.11.0.
- `pull-request` skill: every PR body now ends with `🤖 Generated with [DotnetPilot](https://github.com/zdanovichnick/dotnet-pilot)`,
  in place of any other "Generated with" line. The `pr-bitbucket-standard` eval checks it.

## [4.4.1] - 2026-12-01

Ships `dnp-roslyn` 0.6.0.

### Added

- `samples/SmokeSolution/src/Smoke.Application/Controls.cs`: negative controls, benign look-alikes
  of defects (a method used only as a method group, a type used only in `typeof`, a filtered
  `catch (Exception)`, a cancellable await). `scripts/smoke-roslyn.js` now checks that
  `find_dead_code` and `detect_antipatterns` report nothing for them, so the sample proves
  precision as well as recall. It runs 18 checks, up from 13.
- Roslyn `find_dead_code` and `detect_antipatterns` return a `note` when they report nothing. It
  names what the tool never inspects, so an empty result is not read as a clean bill of health.

### Fixed

- Roslyn server 0.6.0 (the `v4.4.1` tag publishes it to NuGet; users run
  `dotnet tool update -g DotnetPilot.Mcp.Roslyn`). Checked against a `net11.0` solution that uses
  C# 15 `union`:
  - 0.5.3 (Microsoft.CodeAnalysis 5.3.0) loaded the solution and answered most tools, but read
    `public union Pet(Cat, Dog);` as `<invalid-global-code>`, so `find_symbol` could not see `Pet`.
    Microsoft.CodeAnalysis 5.12.0 (the compiler in the .NET 11 SDK) parses it. The bump needs
    `Microsoft.Build.Framework` and `Microsoft.NET.StringTools` pinned to 18.7.1.
  - `get_solution_structure` reported `net10.0+` for every project on C# 13 or later. It now reads
    the framework from the reference-assembly pack the project compiled against and reports
    `net11.0`.

### Changed

- Docs note that Cursor became the Grok Build desktop app on 30 November 2026. The Cursor package,
  its `.cursor-plugin` manifest and the `~/.cursor/plugins/local` install path are unchanged
  because the announcement says nothing about plugin compatibility; they have not been re-tested
  on Grok Build.
- `dnp-performance-analyst` labels code-derived impact figures "estimated" and requires a sample
  count, conditions and a baseline on any measured figure.

### Notes

- Known and not fixed: `detect_antipatterns` flags any member named `.Result`, whatever its type,
  as sync-over-async.

## [4.4.0] - 2026-12-01

### Added

- `net11-features` skill: C# 15 (union types, `with(...)` collection-expression arguments, labeled
  `break`/`continue`, extension indexers), the runtime and library changes, ASP.NET Core 11 and
  EF Core 11 breaking changes, and a `net10.0` to `net11.0` upgrade checklist. It starts with a
  docs-first rule: read the TFM and `global.json`, confirm a new API against current documentation,
  and treat preview features as needing the user's say-so. It is not in any agent's `skills:` list,
  so it is not injected on every spawn; agents load it when the project targets `net11.0`.
- `pull-request` skill: one standard for a PR title and body (conventional title with the .NET
  project as scope, Summary, Changes, Risk and rollout, .NET checks, Test plan), a size rule, and
  the steps to open it on GitHub (`gh`) or Bitbucket Cloud (default reviewers, delete source branch).
- `issue-from-notes` skill: turns logs, traces and rough notes into one structured bug report.
  It redacts secrets and personal data, omits environment fields it cannot see, and does not create
  the ticket.
- `evals/`: three `claude plugin eval` cases for the new skills.
- `knowledge/breaking-changes.md`: .NET 11 and EF Core 11 sections.

### Changed

- `/dotnet-pilot:project:ship` loads the `pull-request` skill for the title and body and reads the
  remote to pick GitHub or Bitbucket. The GitHub path is unchanged.
- `modern-csharp` and `dotnet-project-init` point to `net11-features` for `net11.0` projects.

### Notes

- Not verified: the `evals/` cases are written but have not been run. The `dnp-roslyn` server's
  handling of C# 15 and `net11.0` was checked afterwards; see 4.4.1.

## [4.3.0] - 2026-11-23

### Added

- `lean-dotnet` skill: the smallest complete change in a .NET solution. It gives the reuse ladder
  (the codebase, then the BCL and ASP.NET Core, then an installed package, then new code), a table
  of what the framework already ships, when a single-implementation interface is the layer rule
  and not waste, the `// shortcut: <limit>, <when to upgrade>` comment, and what is never cut.
  `dnp-tdd-developer-easy`, `dnp-tdd-developer-hard` and `dnp-refactor-cleaner` load it. Ideas
  adapted from the Ponytail plugin's ruleset.
- `dnp-review`: a `lean` category, confirmed against `lean-dotnet`. Findings are numbered across
  Confirmed and Unconfirmed, and a `Verdict:` line comes first. Scouts, lenses and confirmers treat
  a `// shortcut:` line as a recorded decision, not a finding.
- `dnp-refactor-cleaner` reports hand-rolled code that the framework ships as a candidate. It does
  not replace that code itself.

### Changed

- The TDD agents and `dnp-frontend-developer` end their reports with `Skipped:` and `Not checked:`
  lines when either has content.
- `rules/global-claude-md.md`: the Comments rule names the `// shortcut:` form.

- The four agents that write project files (`dnp-tdd-developer-easy`, `dnp-tdd-developer-hard`,
  `dnp-frontend-developer`, `dnp-refactor-cleaner`) add only critical comments. The same rule is
  in `rules/global-claude-md.md` for the main session, but the Codex and Cursor packages ship the
  agent bodies without that global block.

## [4.2.1] - 2026-11-20

### Fixed

- `dnp-git-autoapprove` is silent in the `auto`, `dontAsk` and `bypassPermissions` permission
  modes. These modes already skip the prompt. In Auto mode, the hook's `allow` for `git push` and
  `gh pr create` could get in ahead of the classifier, which blocks pushes and pull requests by
  default.

### Changed

- `CLAUDE.md`: the mods entry and the Hook Behaviors table keep only the purpose of each part and
  the engine constraints the code does not show. Matchers, regex lists and file paths stay in
  `hooks.json` and the hook headers.
- `README.md`: a section on sandboxing `dotnet build` and `dotnet test` (NuGet network and cache
  paths; macOS, Linux and WSL2 only).

## [4.2.0] - 2026-11-20

### Added

- `/dotnet-pilot:fullstack:feature` — one feature across an ASP.NET API and its React + TypeScript
  client. The command writes the API contract, spawns a TDD agent and the frontend agent in the
  same message so they run in parallel, then builds and tests the API, regenerates the TypeScript
  types from the API's OpenAPI document, points the client's seam module at them and runs the
  type check, tests and lint. A type error at that point is reported as contract drift. Claude
  Code only; the Codex and Cursor packages do not include it.
- The UI may be a separate repository. The frontend root comes from `--ui <path>`, then
  `frontend.path` in `.planning/config.json`, then a React `package.json` in the API repository.
  A root outside the session's working directories stops the command with an `/add-dir`
  instruction before any agent starts. `project:init` writes `frontend.path`.
- `dnp-frontend-developer` agent (sonnet, effort medium): test-first React + TypeScript work in an
  existing Next.js or Vite app, against a fixed contract, inside the frontend root only.
- Three skills: `react-typescript` (frontend convention detection, Next.js and Vite references),
  `api-contract` (contract format, type generation, C#-to-JSON mismatches) and `ui-ux-design`
  (design system first, the four data states, WCAG 2.1 AA, UX copy, a design note in the report).
  The design skill applies only when the task designs a screen, form or component.

### Fixed

- `dnp-build-verify` and the build-status mod no longer count a TypeScript compiler error
  (`error TS2322`) as a .NET build failure when `dotnet build` and `tsc` share one command.
- `dnp-code-analyzer-redirect` no longer redirects a call on a TypeScript, JavaScript or Python
  file to Roslyn because the surrounding folder is a .NET solution.
- `dnp-project-scope-guard` ignores files under `frontend.path`, and its `src/<name>` path
  fallback no longer names a project for a file outside the solution folder.

## [4.1.0] - 2026-11-20

### Added

- Per-agent memory. All nine `dnp-*` agents set `memory: project`, so Claude Code keeps each
  agent's notes in the consumer repository under `.claude/agent-memory/` and loads the agent's
  `MEMORY.md` into its prompt. Nothing is written when `autoMemoryEnabled` is false.
- The Codex and Cursor packages get the same folder as written instructions
  (`packaging/hosts/memory.md`): each specialist checklist reads and updates
  `<solution-root>/.claude/agent-memory/<agent>/`, so every host shares one memory per repository.
  Workflows do not get the section.
- `/dnp-agents` keeps finished runs across sessions. Each finished run is saved to the plugin's
  `$.store` under `agentHistory:<flattened-cwd>` (the last 50 runs, plus per-type totals), whether
  or not the page is open. A rejected write (the store is capped at 4 MiB for all projects) evicts
  the project saved longest ago and tries once more.
- The page shows run history from all sessions, a second per-agent stats panel for all sessions,
  each roster agent's memory notes, and a project memory panel that lists the entries in
  `~/.claude/projects/<flattened-cwd>/memory/`.

### Changed

- `dnp-architect`, `dnp-di-wiring-checker`, `dnp-ef-migration-planner`, `dnp-nuget-auditor`,
  `dnp-performance-analyst` and `dnp-security-auditor` now list `Write` and `Edit`, which memory
  needs. Their prompts limit both to the memory folder. This is an instruction, not an enforced
  limit.
- The `/dnp-agents` page updates live instead of reloading. The command writes the page once; after
  that the mod rewrites only `dnp-agents-data.js` beside it, on every agent start and end and every
  2 s (was 5 s) while an agent runs. The page adds that file as a `<script>` once a second (a
  `fetch()` is refused on `file://`), replaces only the panels whose HTML changed, counts elapsed
  time up in the browser, and shows a warning when a live agent gets no update for 10 s. The
  `<meta http-equiv="refresh">` (5 s live, 30 s idle) is gone, except inside `<noscript>`. The
  review file and memory folders are re-read at most every 10 s, not on every tick.

## [4.0.0] - 2026-11-20

### Added

- `/dnp-agents` mod command (`hooks/mods/agents.ts`, `agents-data.ts`, `agents-page.ts`). It tracks
  every subagent and workflow agent through `agent.spawn` and `turn.complete`, and adds model,
  effort, tokens and cost from `$.agent.list()`. The command writes a self-contained page to
  `~/.claude/projects/<flattened-cwd>/dnp-agents.html` and opens it in the default browser. The page
  shows live agents, the last 50 finished runs with their `HALT`/`PARTIAL`/`ROUTING` verdict,
  per-agent-type stats for the session, the `dnp-*` roster, and the last review run. History is
  kept for the session only, up to 200 runs. Gated by the new `agents` option (default on).

### Changed

- `hooks/mods/turn-complete.ts` holds the module's one unmatched `turn.complete` hook. The engine
  refuses a second one per module, so the pixel city's comet and the agents tracker both run from it.

## [3.11.1] - 2026-11-17

### Changed

- Every `PreToolUse` hook in `hooks/hooks.json` sets `"onFailure": "continue"`. In Code Mode
  (experimental, `CLAUDE_CODE_EXPERIMENTAL_CODE_MODE=1`) a `PreToolUse` hook that fails to start or
  times out refuses the tool call; this keeps the hooks advisory.

### Documentation

- `CLAUDE.md` documents Code Mode: hooks still see calls made from code, compound commands such as
  `cd 'app' && git commit` may bypass `dnp-commit-format`, `REPL` is the tool to match for code
  inspection, and whether the `tool.call` mods block Code Mode is unverified.

## [3.11.0] - 2026-11-13

### Added

- `dnp-adr-nudge` Stop hook: in a repo that keeps ADRs (`docs/adr/`, `docs/decisions/`, `adr/`, ...),
  a change that adds or removes a package or project reference in a production project, creates or
  deletes a project, or adds a `DbContext` with no ADR update gets one advisory asking for the next
  numbered ADR, a superseding note, or a one-line reason none is needed. Version bumps and test
  projects are ignored. Toggle `hooks.adr_nudge`.
- `rules/global-claude-md.md` gains an "Architecture Decision Records" section: when to record one,
  how to supersede, and `dnp-architect` for the options and trade-offs.

### Changed

- Routing text no longer invites delegation by default. `hooks/_lib/routing.md` (read by
  `dnp-dotnet-priority` and the routing mod) says to pick a `dnp-*` agent once an agent is being
  spawned, and that lookups and small edits need none; `rules/global-claude-md.md` names when a
  `dnp-*` agent or command pays for itself (Roslyn analysis, a separate context) instead of
  "prefer `dnp-*` agents for .NET work".

## [3.10.0] - 2026-11-10

### Added

- `/dnp-dashboard [telemetry|review|architecture]` opens an in-session pane (mod) with three tabs:
  telemetry (pressure score and events, build-fail streak, Roslyn health), the last
  `quality:review` run (counts and confirmed findings by severity) and an architecture map from
  `solution-map.json` with clean-architecture layer violations flagged.
- `scripts/dnp-review-preflight.js` adds `latestPath` to its manifest, and `quality:review` saves the
  run's result (without the markdown digest) there so the dashboard can read it.

## [3.9.2] - 2026-11-09

### Changed

- Documentation brought in line with the repository: `utility:help` gains a MODS section (`/dnp-mcp`,
  `/dnp-pressure`, `/city` and the mod options); the README lists `quality:security-scan --scope`; the
  repo `CLAUDE.md` Layout covers `docs/`, `packaging/hosts/`, `knowledge/`, `templates/` and `assets/`.
- Roslyn server docs: version examples now 0.5.3, ModelContextProtocol 1.3.0 and Hosting 10.0.8, the
  project tree lists every source file, and the Scrutor limitation describes partial and unresolved scans.
- `docs/proposals/04-mcp-health.md` version check points at `MIN_ROSLYN_VERSION` in `mcp-health.ts`.
- `knowledge/package-recommendations.md` pins FluentAssertions to `[7,8)` and marks MediatR and
  AutoMapper as commercial from v13 and v15; the web-api template README targets .NET 10.

## [3.9.1] - 2026-11-09

### Changed

- `docs/proposals` checked against existing tools. Feature 1 (debugging) is rescoped to a skill and
  command that debug `dotnet test` through a user-installed DAP MCP server (mcp-debugger or
  netcoredbg-mcp) instead of a `dnp-debug` server of our own. Feature 2 (context view) is dropped in
  favour of cc-viewer and claude-agent-flow. Feature 3 (hook trace) stays open, with prior art and
  the confirmed `prompt.compose` skip recorded. Feature 4 is marked shipped in 3.9.0.

## [3.9.0] - 2026-11-08

### Added

- `samples/SmokeSolution`: a five-project clean-architecture fixture with planted defects (an
  unregistered `IPaymentGateway`, a captive `OrderCache`, a Scrutor scan, and a test that fails
  only when `SMOKE_FAIL=1`). EF Core runs on SQLite with a design-time factory, so a migration
  can be generated and scripted offline. Its README lists the finding each Roslyn tool must return.
- `scripts/smoke-roslyn.js` drives the Roslyn server over stdio against the sample and checks
  13 expected findings; `--server dnp-roslyn` checks the installed global tool.
- `roslyn` CI workflow (Windows and Linux): builds and tests the sample, builds and tests the
  server with `DNP_TEST_SOLUTION` pointing at the sample, runs the stdio smoke test, and packs.
  Before this, the integration tests returned early in CI and passed without running.
- **Roslyn MCP health** mod (plugin option `mcp_health`, on by default). At session start in a
  .NET project it connects to the `roslyn` server. A failed start is classified right away with
  `dnp-roslyn version` and `doctor`: not installed or not on PATH, no MSBuild, no solution,
  solution load failed, unresponsive, version below 0.5, or an `/mcp` setting. There is no retry,
  because the engine does not respawn a failed server; the advice says to Reconnect in `/mcp`.
  A connected server is probed only when `mcp__roslyn__*` is already allowed, because the probe
  goes through the permission layer. Otherwise the status shows `roslyn ✓ unprobed` and no
  dialog opens. The status line shows `roslyn ✓` or `roslyn ✗ <reason>` next to the pressure
  score, and the fix is toasted once. While roslyn is down, Claude is told to fall back to
  Grep/Read and say so. `/dnp-mcp` shows the state and a doctor excerpt; `/dnp-mcp retry`
  checks again.
  A failed `mcp__roslyn__*` call re-checks the server mid-session and toasts only when it newly
  went down. The check hooks `tool.call`, not `classic.PostToolUseFailure`, because an
  enterprise's builtin plugin seated outermost continues past user-tier `classic.*` hooks. A start the engine skipped because it
  cached a failure from the last 15 minutes, possibly in another folder, is reported as
  `failure cached` with Reconnect advice, unless doctor finds a real cause.
- `docs/HOST-PLUGINS.md`: a 12-step Codex/Cursor checklist with pass criteria and a results
  table. Codex CLI passes all 12 steps; Cursor CLI passes with the step 11 migration half
  inferred from the Codex run.

### Changed

- Roslyn server (0.5.3): with no `.sln`/`.slnx` at or above its working directory it now starts
  unbound instead of exiting, and every tool answers `No solution is loaded … call reload_solution
  with solutionPath`. `reload_solution` takes an optional `solutionPath` (a solution file or a
  directory to search upward from) and reports the path it loaded. Codex starts plugin servers in
  the plugin's own folder and exposes no workspace root, so before this the server exited and
  Codex listed no Roslyn tools. The health mod reports that answer as `no solution`. An explicit
  `--solution` that does not resolve still exits.
- `.mcp.json` drops `DNP_ROSLYN_MIN_VERSION`, which nothing read; the minimum now lives in
  `hooks/mods/mcp-health.ts`.
- The `hooks` workflow now fails on `claude plugin validate` errors; the strict pass stays
  advisory.
- The NuGet publish workflow builds the sample and runs the integration tests against it.
- The Roslyn README documents `find_symbol`, `find_callers`, `find_dead_code`,
  `detect_antipatterns` and `detect_circular_dependencies`, matching the 16 tools the server
  exposes.

### Fixed

- Roslyn tools no longer answer from a stale solution. Every call compares the cached workspace
  with disk (timestamps and lengths, no `FileSystemWatcher`; about 20 ms per 5,000 files):
  edited, added and deleted `.cs` files are applied in place, and a change to the solution, a
  `.csproj`, `project.assets.json`, `Directory.Build.*`, `Directory.Packages.props` or
  `global.json` triggers a full reload once the file has been quiet for 500 ms. Before this, a
  document whose text Roslyn had already read stayed stale until `reload_solution`.
  `dnp-di-wiring-checker` and both TDD agents can now call `reload_solution` when a result
  contradicts the code on disk.
- Roslyn `find_dead_code` reported each type once per project that referenced its assembly,
  attributing duplicates to the wrong project. It also flagged static classes whose extension
  methods are called, such as `DependencyInjection`. A type now counts as used when any of its
  members or nested types is referenced.
- Roslyn `check_di_completeness` no longer ignores Scrutor. `Scan(...)` is matched in
  Scrutor's real namespace, and its selectors (`FromAssemblyOf<T>`, `FromAssemblies`,
  `FromTypes`, `AddClasses`, `InNamespaceOf`, `AssignableTo`, `As*`, lifetimes) are evaluated
  against the compilation. Each scan reports `status` (`resolved` / `partial` / `unresolved`),
  `reasons` and `registeredCount`, and a missing type that an unresolved scan might cover is
  flagged `possiblyRegisteredByScan` instead of reported as certain.
- `check_di_completeness` false positives and negatives around framework types: `IEnumerable<T>`
  and the `DbContextOptions<T>` that `AddDbContext` registers are no longer reported missing;
  `TimeProvider` and `IHttpClientFactory` are no longer treated as host-provided (neither host
  registers them), and any `AddHttpClient` form, untyped or named included, now provides
  `IHttpClientFactory`. Typed HttpClients are reported as Transient, not Scoped.

## [3.8.1] - 2026-11-04

### Fixed

- `dnp-di-registration-check` finds registrations in any `.cs` file that contains registration
  calls, not only `Program.cs` and files named `*Extensions*`. A registration in
  `DependencyInjection.cs` or `Startup.cs` no longer produces a false advisory.
- `dnp-di-registration-check` stays silent when a Scrutor `Scan(...).AddClasses(...)` is present,
  since the types it registers cannot be resolved by regex.
- Roslyn `check_di_completeness`: the `DiAnalyzer` doc comment claimed Scrutor support that did
  not exist. The report now carries `scans` (each Scrutor `Scan` call site) and a `note` warning
  that `missing` may include types a scan registers. Scanned types are still not resolved.

## [3.8.0] - 2026-11-03

### Added

- Generated Codex and Cursor plugin packages with shared pattern skills, 13 core
  workflows, host-neutral specialist checklists, and local Roslyn MCP configuration.
  Cursor also exposes native commands and specialist agents.
- Package integrity tests, isolated Codex CLI installation smoke test, Windows/Linux
  packaging CI, and installation and publication guidance. Claude-specific hooks,
  UI mods, and the sharded review runtime are excluded from these packages.

## [3.7.0] - 2026-10-08

### Added

- **Pixel band scenes.** The pixel band now has four scenes over the same sky, weather and comet:
  `city`, `beach` (sea with a glitter path under the sun or moon, swash, palm, umbrella, sailboat
  and crab), `dino` (a T-rex running through a desert that jumps the cacti, runs faster with tool
  activity, under a smoking volcano and a pterodactyl, with meteors instead of rain in a storm) and
  `sunset` (a time-lapse day, about 200 seconds from dawn round to dawn, with the sun rising and
  setting in a mountain valley over a mirrored lake). `/city <scene>` or `/city next` switches it
  for the session (`sunrise`, `dinosaur` are aliases); the new `pixel_city_scene` option sets the
  starting scene. The painter is split into `pixel-canvas.ts` (shared canvas, noise, sprites and sun
  path), `city-scene.ts` (backdrop, city, weather, cell encoding) and one `scene-*.ts` per new scene.

### Changed

- **`/city` answers with the option off.** It used to be an unknown command until `pixel_city` was
  enabled; it now registers either way and, while off, replies with how to turn the band on in
  `/config`. Nothing is drawn and no timer runs while the option is off.

## [3.6.0] - 2026-10-08

### Added

- **Pixel city band** *(mod, opt-in)*. `hooks/mods/pixel-city.tsx` draws an animated pixel-art city
  above the prompt in the terminal: a sky that follows the local clock, windows that light with
  tool activity, a storm when a `dotnet build`/`dotnet test` fails and a 30-second rainbow on the
  next green run (classified by `build-classify.ts`, the same as the build toasts), and a comet at
  the end of each turn. `/city` shows, hides, pins the sky or sets the weather. Off by default;
  enable the `pixel_city` plugin option. Not drawn in the VS Code, desktop or mobile surfaces.

### Fixed

- **`build-status.test.ts` toast stub.** The test's `ui.toast` hook returned nothing, which the
  current engine refuses ("returned no result"); it now returns `{ value: undefined }` like the
  pressure tests' stub.

## [3.5.1] - 2026-10-08

### Fixed

- **Statusline effort on Haiku 5.5.** `LEGACY_USER_EFFORT` matched any `claude-haiku*` id, so on
  Haiku 5.5 the line reported a top-level user-file `effortLevel` as configured (`(set: …)`), which
  Claude Code ignores for models released from Opus 5.5 on. The pattern now matches `haiku-4` only.

### Changed

- **Consistency check allows `haiku` with `effort:`.** The `haiku` alias resolves to Haiku 5.5,
  which supports every effort level, on the Anthropic API; it still resolves to Haiku 4.5 (effort
  dropped) on Bedrock, Google Cloud, Foundry and Claude Platform on AWS. `CLAUDE.md` and `README.md`
  state the provider split. Agent models are unchanged.

## [3.5.0] - 2026-10-03

### Fixed

- **Test-integrity guard covers `Write`.** `pressure.ts` hooked only `Edit`, so overwriting a test
  file with `Write` bypassed the toast, the pressure bump and the opt-in block. A `Write` to a test
  file is now compared with the file on disk and judged by the same `integrityReasons`; a new file
  has nothing to loosen and is not flagged. Bash/PowerShell writes are still not inspected.
- **Pressure status is visible from session start.** The mod cleared its status line whenever the
  score was 0, which is every fresh session, so nothing showed until a `dotnet` run moved it. It now
  shows `pressure 0 steady` from `session.start` and after a green run brings the score back to 0.
- **Correction detection** matched `again`, `wrong` and `revert` anywhere ("try again with…",
  "what's wrong with this query?"). It now needs a phrase about a failing result ("still fails",
  "doesn't work", "same error again", "revert that").

### Changed

- **`dnp-post-edit-format` formats at Stop.** It used to run `dotnet format` (an MSBuild project
  load, up to 25 s) after every `.cs` save and could rewrite the file under the model, leaving its
  next `Edit` with a stale `old_string`. The PostToolUse leg now only queues the path; the Stop
  leg runs one `dotnet format --include <files>` per project and reports failures through
  `systemMessage`. The PostToolUse timeout drops from 30 s to 5 s.

## [3.4.0] - 2026-10-02

### Added

- **Pressure meter mod** (`hooks/mods/pressure.ts`). Anthropic's interpretability research on
  Claude Sonnet 4.5 ("Emotion concepts and their function") found a *desperation* representation
  that rises under mounting failure and causally raises reward hacking — editing tests so they pass.
  A mod cannot read activations, so this one scores the observable proxy:
  - **Score 0–100** in the status line (`pressure N steady|strained|high`): red `dotnet build`
    +25, red `dotnet test` +30, a file re-edited after a red run +10, a correction in the prompt
    +10, a loosening test edit +25; a green run −45. Stale after an hour. `/dnp-pressure` lists the
    events behind the score.
  - **Test-integrity guard.** After a red run, an `Edit` to a test file that adds `Skip`/`Ignore`,
    removes an assertion or a test attribute, or comments an assertion out gets a toast. With the
    new `pressure_test_guard_block` option it is denied while the score is ≥ 60; off by default,
    consistent with the advisory-hooks rule.
  - **Prompt section while high.** At ≥ 60 a session-scoped `prompt.compose` section asks the
    model to state the blocker or return `[HALT: …]` rather than retry, and not to alter tests.
    It disappears once a green run brings the score down.
- `userConfig` options `pressure` (default on) and `pressure_test_guard_block` (default off).
- `types/index.d.ts` gains the `pressure` state contract.

## [3.3.0] - 2026-10-02

### Added

- A Claude Code **mod** (`hooks/mods/register.ts`, declared in `hooks/hooks.json` under `modules`)
  with two features. It is additive: the Node hooks stay, so builds without mod support behave as
  before.
  - **Build-failure toasts.** After `dotnet build` / `dotnet test` through the Bash or PowerShell
    tool, the mod classifies the output with the same markers as `dnp-build-verify` and shows a toast
    at the 3rd and 5th consecutive failure. The streak lives in the mod's session state and goes
    stale after an hour. It does not replace the `os.tmpdir()` state file the statusline and
    `dnp-stop-verify` read.
  - **Routing roster in the system prompt.** In a .NET project (a `.sln`/`.slnx`/`.csproj` within
    five parent directories) a `prompt.compose` hook appends the routing guidance once as a
    session-scoped section, instead of nudging on every `Agent` call.
- `userConfig` toggles `build_status` and `routing` (both default on). A mod cannot read the
  user-scoped `.planning/config.json`, so these replace the `hooks.*` keys for the mod only.
- `hooks/_lib/routing.md`: the routing text, read by both `dnp-dotnet-priority` and the routing mod.
- `types/index.d.ts`: the mod's `$.state` contract. `.claude-plugin/types/` (written by the engine)
  is git-ignored.
- `check-consistency.js` asserts that the mod's marker tables equal `dnp-build-verify.js`'s and that
  both routing consumers read `_lib/routing.md`; `claude plugin test` covers the mod in CI.

### Notes

- With the routing mod active, the `Agent`-call nudge is redundant. Set `hooks.dotnet_priority: false`
  in `.planning/config.json` to drop it; this is not done automatically.

## [3.2.0] - 2026-09-22

### Changed

- Judgment work moves to `opus`, which now resolves to Opus 5.5. It performs at Fable 5.1 level on
  most work for 40% of the price, and it raises fewer false positives in code review.
  - `dnp-architect`: `fable`/`xhigh` → `opus`/`high`.
  - `dnp-tdd-developer-hard`: `sonnet`/`high` → `opus`/`medium`. Medium is Opus 5.5's default effort,
    and at that level it already outperforms Opus 5 at `high`.
  - The other seven agents stay on `sonnet`.
  - Fable access is no longer listed under Requirements.
- `quality:review` runs every confirmer on `opus` through the workflow's `agent()` model override,
  including the ones routed to specialist agents; before this, only the architecture route ran above
  `sonnet`. Scouts stay on `haiku`, and the narrator stays on `sonnet`.
- The thin orchestrator commands drop from `effort: high` to `effort: medium`: `project:verify`,
  `quality:check-architecture`, `quality:de-sloppify`, `dotnet:add-migration`, `dotnet:tdd` and
  `dotnet:scaffold`. Their heavy work runs in agents that set their own effort.
  `quality:security-scan` keeps `high` because it does its work in the caller's context.
- `dotnet:create-entity` is now a thin orchestrator at `effort: medium`. It no longer writes the
  migration itself; it hands off to `dotnet:add-migration`.
- `dotnet:add-migration` runs in a safer order: check for pending migrations, `migrations add`
  (always with `--context`), let `dnp-ef-migration-planner` inspect the generated `Up()`,
  `migrations remove` if it is destructive, build, then emit
  `migrations script <prev> <new> --idempotent` for review. It no longer uses the non-existent
  `database update --dry-run`.
- `quality:review` workflow:
  - The haiku triage stage is gone. The command passes the preflight manifest's `shards` and
    `files`, and the workflow validates them in JS. If they are malformed it falls back to per-file
    `shardPath` grouping, then to the whole diff as one unit.
  - The scout count is bounded by depth (6/6/7) and by the agent cap, so confirmers keep their
    slots.
  - Findings on the same file and category within two lines are merged.
  - Lens findings are kept only in their own categories.
  - Confirmers dropped by the cap are labelled "agent cap reached".
- `dotnet:tdd`, `dotnet:scaffold` and `dotnet:add-endpoint` handle `[ROUTING: …]` and `[PARTIAL …]`
  verdicts, not only `[HALT: …]`.
- The TDD agents load `convention-learner`.
- `dnp-security-auditor`, `dnp-performance-analyst` and `dnp-di-wiring-checker` gain a Focused
  Briefs section: given one routed finding, they judge that finding instead of auditing the
  solution.
- `dnp-refactor-cleaner` never runs `git checkout`, `restore`, `reset` or `stash`, and it reports
  through `[HALT:` and `[PARTIAL:`.
- `project:ship` ticks only the checks that actually ran, and passes the PR body through
  `--body-file -`.
- `dotnet:health-check --fix` stays within the current major version.
- `dnp-sync-global-claude-md` runs at SessionStart instead of before every tool call. It replaces
  the rules block only when the plugin version is newer, compared as semver.
- `dnp-di-registration-check`:
  - Skips framework-activated classes: controllers, hubs, middleware,
    `BackgroundService`/`IHostedService`, page models, view components and FastEndpoints endpoints.
  - Recognises nested generics, `AddHostedService`, `AddHttpClient` and `AddDbContext`.
- `dnp-commit-format` also validates the `-am`, `-m"x"` and `--message=` forms.
- `dnp-stop-verify` and the statusline call `git --no-optional-locks status`, so they no longer
  contend with a concurrent git command for `index.lock`.
- **Breaking for `~/.claude/CLAUDE.md`:** the injected rules block drops its `## Git` and `## Jira`
  sections, and cites RFC 9457 instead of RFC 7807. The next sync removes those sections from the
  block, so copy them outside the `DotnetPilot` markers to keep them.
- Skills:
  - Stale or broken samples corrected across `authentication`, `opentelemetry`, `logging`,
    `aspnet-api-patterns`, `caching`, `resilience`, `testing-dotnet`, `ef-core-patterns`,
    `vertical-slice`, `clean-architecture` and `dotnet-project-init`.
  - `modern-csharp` is cut down to C# 12–14 gotchas, adding an async and cancellation section.
  - `error-handling` now holds the single `Result<TValue, TError>` definition. `ddd` and
    `knowledge/common-infrastructure.md` point to it.
  - New reference files: `error-handling/references/controllers-and-jobs.md` and
    `ddd/references/ef-mapping.md`.
- `assets/architecture.svg`: the top agent tier is now Opus, and it holds `dnp-architect` and
  `dnp-tdd-developer-hard`.

### Security

- `dnp-git-autoapprove` now uses a per-subcommand allowlist. Before this, several commands were
  auto-approved when they should have prompted:
  - a heredoc commit that carried a `curl`;
  - an unquoted `-F -` heredoc;
  - `--output` writing into `.git/hooks`;
  - `reset --hard` and `push --force`;
  - `gh auth token` and `gh repo delete`.

  These now fall through to the normal prompt, along with:
  - long-option prefixes (`--outp`, `--forc`), `+ref`/`:ref` refspecs, `-c core.hooksPath` and
    `--exec-path`;
  - `$`, glob, brace and backslash characters, even inside quotes;
  - heredoc messages with unbalanced parentheses;
  - `--no-verify` commits.
- `dnp-sync-global-claude-md` and `dnp-statusline-sync` no longer overwrite `~/.claude/settings.json`
  with a near-empty object when the file fails to parse. Both use `hooks/_lib/json-file.js`, which
  keeps a BOM and writes atomically.

### Fixed

- The statusline's configured-effort lookup now matches Claude Code's rules for Opus 5.5:
  - A `modelSettings[<model id>].effortLevel` entry is read first in each settings file.
  - A top-level `effortLevel` in `~/.claude/settings.json` counts only for models older than
    Opus 5.5. Newer models ignore it, so a global `effortLevel: xhigh` no longer shows a false
    `(set: xhigh)`.
  - Project and local settings files still apply their top-level key to every model.

## [3.1.0] - 2026-09-22

### Added

- `utility:help` prints a `DotnetPilot vX.Y.Z` banner, every command with its argument hint, and the
  agent (model / effort), skill and hook rosters — each hook with its `hooks.*` toggle key — ahead of
  the "Did you mean" table. The consistency check verifies the banner version and that all four
  rosters and their counts match the directories.
- `check-consistency.js` rejects any `model:` in agent/command frontmatter or a workflow literal that
  is not a family alias (`sonnet|opus|haiku|fable|inherit`) — Claude Code's allowlist substitution is
  documented for aliases only, so a dated ID would lose that fallback.
- `dnp-architect` focused-brief mode: given one finding or one question, it judges that item instead
  of auditing the solution. Used by the routed review confirmer and the `dotnet:tdd` HALT consult below.

### Changed

- `dnp-architect` runs on `fable` (was `opus`) at `effort: xhigh` — the one judgment-heavy agent.
  The other eight agents stay on `sonnet`. Where an organization's model allowlist blocks the
  alias, Claude Code runs the agent on the session model and warns, so the pin does not break
  installs without Fable access. README lists Fable access under Requirements.
- `quality:review` routes `architecture` findings to `dnp-architect` on `fable` at `standard`+ depth
  (security / performance / DI keep their `sonnet` specialists). Every routed confirmer is told to
  judge the one finding rather than audit the solution.
- `dotnet:tdd` answers an architectural `[HALT: <question>]` by consulting `dnp-architect` first and
  listing its pick as the recommended option; other HALTs reach the user directly.
- Injected global rules block: `## Comments` now leads with "minimum comments — only critical ones" —
  a comment earns its place only for a non-obvious why, an invariant a caller must honor, or a
  deliberate deviation from the surrounding pattern.
- `hooks/__tests__/README.md` diagrams the harness run loop and the hook event contract.

## [3.0.0] - 2026-09-22

### BREAKING

- **13 commands removed.** `/dotnet-pilot:utility:help` prints a "Did you mean" table for each.
  - `dotnet:add-project`, `dotnet:add-service`, `dotnet:create-api` → `dotnet:scaffold project|service|api`
  - `dotnet:write-tests` → `dotnet:tdd --existing <class|file|project>`
  - `project:checkpoint`, `quality:commit-check` → `project:verify --quick`
  - `quality:check-packages` → `dotnet:health-check` (versions) / `quality:security-scan` (vulnerabilities)
  - `utility:show-solution` → `mcp__roslyn__get_solution_structure` or `.planning/solution-map.json`
  - `utility:settings` → edit `.planning/config.json` directly (`hooks/_lib/config.js` lists the keys)
  - `dotnet:build-fix`, `project:next`, `utility:quick-fix`, `utility:status` → no replacement; run
    `dotnet build`, Plan Mode + `TaskCreate`, a plain request, and `git status` + `TaskList` respectively
- **6 agents removed**: `dnp-planner` (Plan Mode + `TaskCreate`), `dnp-verifier` (`project:verify`),
  `dnp-fable-advisor` (consult `dnp-architect`), `dnp-api-scaffolder` and `dnp-test-writer`
  (`dnp-tdd-developer-easy`), `dnp-build-error-resolver` (`dotnet build` inline; the `dnp-build-verify`
  hook escalates after repeated failures).
- **Agents no longer prompt the user.** `AskUserQuestion` left every agent's `tools:`;
  `dnp-tdd-developer-hard` returns `[HALT: <question>]` and the invoking command asks, then
  re-briefs the agent with the answer. `permissionMode` and the scoped `Bash(dotnet:*)` form were
  dropped from agent frontmatter — plugin subagents never honored either.
- **`skills/blazor-patterns` removed** (placeholder content).
- **Injected global rules block trimmed** (`rules/global-claude-md.md`, ~78 → ~47 lines). Rules the
  hooks already enforce — commit format, git auto-approval, format-on-save — and rules the model
  infers were cut. The `## .NET Tooling Priority` section is unchanged.
- **`hooks.json` no longer declares `$hook_protocol_version`**; `dnp-post-edit-format`'s timeout is
  now `30`. Hook timeouts are in seconds, so the previous `15000` amounted to no timeout at all.
- **Build-fail state file is schema v2** (`{v, count, lastFail, lastSuccess, lastCommand, lastKind}`).
  A green build writes `count: 0` instead of deleting the file so the Stop hook can distinguish
  "green" from "never built". The path scheme (`os.tmpdir()/dnp-build-fail-<sha1(cwd)>.json`) is unchanged.
- `dnp-git-autoapprove` no longer approves `git config`, `gh api`, `git rebase --exec`/`-x`,
  `git fetch`/`pull` carrying `-u` or `--upload-pack`, or `git push --receive-pack`, and only reacts to
  the `Bash` tool — the PowerShell tool falls through to the normal prompt. Those forms will prompt again.

### Added

- `dotnet:scaffold` modes: `feature` (default), `api`, `service`, `project`.
- `dotnet:tdd --existing <target>` writes characterization tests against existing code without
  touching production files.
- `project:verify --quick` — the pre-commit form: build and tests stop on failure, then
  `dotnet format --verify-no-changes`, DI and architecture as warnings, `git status --porcelain` summary.
- `disable-model-invocation: true` on `project:init`, `project:ship`, `utility:statusline`, and
  `dotnet:add-migration` so side-effect commands run only when typed.
- `when_to_use:` on every `SKILL.md`; `argument-hint` on `testing-dotnet`.
- `skills/authentication`, `skills/caching`, `skills/resilience` split into a short `SKILL.md`
  (decision tables, Do/Don't, index) plus `references/*.md` loaded one at a time.
- `hooks/_lib/build-state.js` — shared reader/writer for the build-fail state consumed by
  `dnp-build-verify`, `dnp-stop-verify`, and the statusline.
- `dnp-stop-verify` hook (`Stop` + `PostToolUse` on `Write|Edit|MultiEdit`): when a `.cs`/`.csproj`/`.razor`
  file was edited, the tree has uncommitted source changes, and no green `dotnet build`/`dotnet test` has
  been recorded since, nudges with the exact commands for the nearest solution. Silent on
  `stop_hook_active`, outside .NET projects, and once the edit marker is older than 2 h. Advisory;
  `hooks.stop_verify_block: true` in `.planning/config.json` makes it block (once — `stop_hook_active`
  ends the loop). Toggle `hooks.stop_verify`.
- `dnp-subagent-result` hook (`SubagentStop`, matcher `dotnet-pilot:dnp-.*`): surfaces `[HALT`,
  `[PARTIAL`, and `[ROUTING:` verdicts from workers as a `systemMessage`. Toggle `hooks.subagent_result`.
- `hookFlag(cwd, key)` in `hooks/_lib/config.js` for default-off opt-in booleans; `hooks.sync_global_claude_md`
  joins the default-on `hookEnabled` keys so the global-rules sync can be switched off per project.
- `hooks/__tests__/check-consistency.js` — version parity across `plugin.json`, `marketplace.json`,
  and `STATUSLINE_VERSION`; hook registration; agent/command/skill frontmatter; every
  `/dotnet-pilot:<cat>:<name>` reference and backticked `dnp-*` name resolves; README lists every
  command and agent.
- `.github/workflows/hooks.yml` — runs the hook harness and consistency check on Ubuntu and Windows,
  plus `claude plugin validate --strict` over `agents/`, `commands/`, and `skills/`; the manifest
  validation is advisory (`continue-on-error`) because `--strict` warns that the repo's root `CLAUDE.md`
  is not loaded as plugin context, which is expected for a development guide.
- Hook harness fixtures use the real payload shapes: `tool_response` objects on `PostToolUse`, the
  `Error: Exit code N` string on `PostToolUseFailure`, PowerShell-tool payloads, an array-shaped
  `solution-map.json`, and `Stop` / `SubagentStop` events (74 cases).
- `quality:review` is Workflow-backed: `scripts/dnp-review-preflight.js` shards the diff,
  `workflows/dnp-review.js` runs triage → haiku scouts per shard → sonnet confirmers per finding
  (security/performance/DI findings routed to `dnp-security-auditor`, `dnp-performance-analyst`,
  `dnp-di-wiring-checker` at `standard`+ depth) → deterministic digest. Selection flags `--base`,
  `--staged`, `--last-commit`, `--scope`; depths `quick|standard|deep` (`quick` reports scout findings
  unconfirmed). Generated code, `Migrations/`, `bin`/`obj`, lockfiles and non-.NET assets (TypeScript,
  CSS, Markdown, images) are listed under Coverage gaps rather than reviewed, as is every shard a scout
  failed to read; the result always carries `{requested, returned, failed, broken}` so partial coverage
  is reported, never implied.
- `CHANGELOG.md` (this file); `displayName: "DotnetPilot"` in `plugin.json`; a top-level
  `description` in `marketplace.json`.
- `dnp-architect` loads the `clean-architecture` skill and `dnp-ef-migration-planner` loads
  `ef-core-patterns` via `skills:`.

### Changed

- `testing-dotnet` skill: examples use NSubstitute instead of Moq and `WebApplicationFactory` over a
  Testcontainers SQL Server instead of the in-memory EF provider; a mocking-library comparison table
  covers Moq and FakeItEasy for existing projects.
- `project:init` is ~48 lines and the single place that documents `.planning/solution-map.json`
  (`projects` is an array of `{name, path, type, layer, framework, references, notes?}`) and the
  `config.json` keys; it writes files and asks nothing.
- `dotnet:add-endpoint` and `dotnet:scaffold` brief `dnp-tdd-developer-easy` with the target files
  and detected conventions.
- `dotnet:run-tests` runs in the caller's context and hands production fixes to `dotnet:tdd`.
- `dotnet:add-migration` asks which `DbContext` to target when more than one exists and requires
  explicit confirmation on breaking changes (no longer gated by a config key).
- `dnp-build-verify` is registered on both `PostToolUse` and `PostToolUseFailure` with matcher
  `Bash|PowerShell`, classifies by output text (so piped `2>&1 | grep` builds still count), and
  ignores `dotnet run`. `dnp-commit-format` matcher widened to `Bash|PowerShell`.
- `dnp-project-scope-guard` reads `solution-map.json` as an array of projects, treats
  `<Focused>.Tests` as in scope, and rate-limits identical advisories to one per project per hour.
- `dnp-git-autoapprove` rejects `&` and multi-line commands.
- Statusline hides the `BUILD ✗` segment for a green v2 state file.
- `plugin.json` / `marketplace.json` descriptions no longer embed counts.
- `assets/architecture.svg` reflects the surviving commands and agents.

### Fixed

- Scope guard named the array index (`3`) instead of the project when `solution-map.json` used the
  array shape `project:init` writes.
- `dnp-build-verify` read `data.tool_result`, but the `PostToolUse` payload field is `tool_response`, so
  the hook never saw build output (it fired once in ~1,700 recorded hook runs) and the statusline
  `BUILD ✗` counter never lit. The harness fed the same wrong key, so its tests were green against
  fiction. Failures now also register on `PostToolUseFailure` and on builds piped through `grep`.
- `dnp-post-edit-format` internal timeout raised to 25 s to match the hook budget.
- A second line after an approved `git status` was auto-approved along with it.

## [2.7.0] - 2026-08-27

### Changed

- Statusline restyle: `EFF` label replaces the `⚙` glyph, configured-level mismatch reads
  `(set: <configured>)`, every segment has an emoji icon and a saturated value color, context usage
  renders as a threshold-colored 10-cell bar, and cost/context/effort ramp green → yellow → red.
- Context-engineering pass for Claude 5: the two TDD agents shed ~680 lines of guardrail scaffolding;
  test-tier selection, mock-fidelity rules, and boundary-coverage tables moved into the
  `testing-dotnet` skill.
- Injected global rules block lost a live contradiction ("prefer explicit types" vs "always use
  `var`") and duplicated .NET style sections; new Comments rule (default to none).
- `dnp-dotnet-priority` stopped re-injecting the agent roster on every `Agent` call.

### Fixed

- Command references corrected from the never-valid `/DotnetPilot:` prefix to `/dotnet-pilot:`
  (109 occurrences).

## [2.6.0] - 2026-08-25

### Added

- Explicit `effort:` on every agent and command; the six Haiku agents moved to Sonnet + `effort: low`
  because effort is unsupported on Haiku 4.5.
- Fable-5 read-only advisor agent (ADVISE / UNBLOCK / ADJUDICATE) for decision-point consults.
- Statusline renders a mismatch marker when the configured effort level is not in force.

## [2.5.0] – [2.5.3] - 2026-07-02 / 2026-07-03

### Added

- `.NET-aware statusline` (`statusline/dnp-statusline.js`): model, context, git, elapsed, cost, plus a
  .NET line with solution / TFM / build-fail count; `dnp-statusline-sync` SessionStart hook and the
  `/dotnet-pilot:utility:statusline` installer. Reasoning-effort segment, color-coded by level.

### Fixed

- `sha1(cwd)` build-fail state path collision shared with `dnp-build-verify`.

## [2.4.0] - 2026-06-08

### Added

- `.NET-first tooling priority`: `dnp-code-analyzer-redirect` advisory hook and an extended
  `dnp-dotnet-priority` steer C# inspection to `mcp__roslyn__*` over the Python/TS/JS code-analyzer;
  `.NET Tooling Priority` rule in the injected global block; shared `_lib/dotnet.js` detection with
  parent walk-up; both priority hooks config-toggleable.

## [2.3.0] - 2026-06-04

### Added

- `dnp-git-autoapprove` hook: `permissionDecision: allow` for safe single `git`/`gh` commands
  (status/diff/log/add/commit/branch/push, `gh pr create`, heredoc commit).

### Fixed

- Documentation drift and hook robustness hardening.

## [2.2.2] - 2026-05-29

### Changed

- Every agent switched from pinned model IDs to tier aliases (`opus`/`sonnet`/`haiku`).
- Injected global block gained a Git rule: fetch `CODEOWNERS` reviewers when opening PRs.

## [2.2.1] - 2026-05-27

### Fixed

- Shipped the five Roslyn MCP tools agents referenced but the server never implemented:
  `find_symbol`, `find_callers`, `find_dead_code`, `detect_antipatterns`,
  `detect_circular_dependencies`. Roslyn server `0.5.0`; tool count 10 → 15.

## [2.2.0] - 2026-05-27

### Added

- 10 skills (modern C#, error handling, resilience, caching, auth, VSA, DDD, convention learner,
  logging, OpenTelemetry), 9 knowledge docs, 4 agents (build-error resolver, security auditor,
  performance analyst, refactor cleaner), 5 commands (scaffold, security-scan, de-sloppify, a
  build-repair loop, a pre-commit gate), 5 project templates, and the post-edit auto-format hook.

## [2.1.1] - 2026-05-21

### Added

- `dnp-dotnet-priority` hook: detects .NET projects and injects DotnetPilot agent routing before
  generic agents are spawned.

## [2.0.0] - 2026-05-19

### BREAKING

- 12 commands renamed: `pipeline:*` → `project:*`, `scaffold-*` → `create-*`, `audit-*` → `check-*`.

### Added

- A test-generation command and `dotnet:tdd`.
- `dnp-sync-global-claude-md` hook injects .NET code-style rules into `~/.claude/CLAUDE.md` on
  install/update.

## [1.1.0]

### Added

- `pipeline:init/next/status` merged to core; `pipeline:verify`; user-scoped `.planning/` path;
  plugin published to Claude Platform as `dotnet-pilot`.

## [1.0.0]

### BREAKING

- Scope narrowed; the spec-driven pipeline (`dnp-researcher`, `dnp-code-reviewer`, `dnp-plan-checker`,
  `dnp-executor`) retired in favor of stock Claude Code capabilities.

### Added

- Pinned model IDs, hardened hooks, hook test harness.

## [0.3]

### Added

- Roslyn: EF Core model introspection, verbose stderr logging.

## [0.2]

### Added

- Roslyn MCP server: DI analysis, solution structure, file-level queries, architecture checker.

## [0.1]

### Added

- Core pipeline, agents, and hooks.
