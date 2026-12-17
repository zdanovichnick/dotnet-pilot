# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What This Is

`dotnet-pilot-mcp-roslyn` is a Roslyn-powered MCP server that provides semantic C# code intelligence. It runs as a .NET global tool over stdio and is consumed by the [dotnet-pilot](https://github.com/zdanovichnick/dotnet-pilot) Claude Code plugin.

## Build & Test

```bash
dotnet build DotnetPilot.Mcp.Roslyn.slnx
dotnet test DotnetPilot.Mcp.Roslyn.slnx
dotnet run --project src/DotnetPilot.Mcp.Roslyn -- version
dotnet run --project src/DotnetPilot.Mcp.Roslyn -- doctor --solution <path>
```

Integration tests load a real solution, resolved by `tests/.../TestSolution.cs`: `DNP_TEST_SOLUTION` when set (a path that does not exist fails the tests), otherwise `samples/SmokeSolution` found by walking up from the test binaries, restored on first use. They return early only when neither exists, which is the case for a checkout of this folder without the plugin repository around it.

`global.json` pins the .NET 10 SDK and CI and the NuGet release build install from it. With `latestMajor`, `actions/setup-dotnet` would install the newest released SDK instead, so leave the pin. `WorkspaceRefreshTests` generate a solution pinned to the SDK MSBuildLocator registered, which on a .NET 10 host is the highest SDK that host can load; they fail on a machine whose only SDK newer than 8 is .NET 11.

## Architecture

- **Program.cs** — MSBuildLocator init (before any Roslyn type loads), CLI arg parsing, MCP host bootstrap via `ModelContextProtocol` stdio transport. Handles `version` and `doctor` subcommands.
- **Workspace/SolutionLocator.cs** — the one place that finds a solution: `FindUpward(dir)` (`.slnx` before `.sln`) and `Resolve(path)` (file or directory), used by `Program.cs`, `doctor` and `reload_solution`.
- **Workspace/WorkspaceCache.cs** — Loads `MSBuildWorkspace` + `Solution` and reconciles it with disk on every `GetSolutionAsync` via `DiskSnapshot` (stat-only, no `FileSystemWatcher`): `.cs` edits/adds/deletes are applied incrementally, while changes to project, solution or `Directory.*` build inputs trigger a full reload. Thread-safe via semaphore. `ReloadAsync(solutionPath)` forces a reload and, given a path, binds that solution (the server may start unbound: with no solution found it stays up and `GetSolutionAsync` throws an `McpException` naming `reload_solution`). Never call `workspace.TryApplyChanges` — MSBuildWorkspace would write the in-memory edits back to disk.
- **Tools/** — MCP tools organized by category. Each tool class uses `[McpServerToolType]` + `[McpServerTool(Name = "...")]` attributes.
  - `Workspace/` — `get_solution_structure`, `reload_solution`
  - `FileLevel/` — `get_class_outline`, `get_method_body`
  - `SolutionLevel/` — `find_references`, `find_implementations`, `find_symbol`, `find_callers`, `find_dead_code`, `detect_antipatterns`, `detect_circular_dependencies`
  - `Dotnet/DiAnalyzer.cs` + `DiTools.cs` — DI registration/consumer analysis and completeness check
  - `Dotnet/ArchitectureAnalyzer.cs` + `ArchitectureTools.cs` — Clean architecture layer classification and violation detection
  - `Dotnet/EfCoreAnalyzer.cs` + `EfCoreTools.cs` — DbContext/entity introspection
- **Models/** — JSON-serializable result types for tool output

## MCP Tool Naming

Tools are exposed as `mcp__roslyn__<name>` when registered in a consuming project's `.mcp.json`. Names use snake_case.

## Key Conventions

- MSBuildLocator.RegisterInstance MUST be called before any `Microsoft.CodeAnalysis` types are referenced. This is done at the top of Program.cs.
- WorkspaceCache is registered as singleton — one workspace per MCP server process.
- DiAnalyzer uses semantic model (`GetSemanticModel`, `GetDeclaredSymbol`) not syntax-only analysis. This is the whole point vs regex.
- Framework types (ILogger, IConfiguration, IOptions, etc.) are excluded from "missing registration" reports.
- Scrutor `Scan(...)` selectors are evaluated by `ScrutorScanResolver` (no Scrutor reference; matched by name, by selector type, and by the `Scrutor` assembly). Resolved selections add `"Scan"` registrations. Anything else makes the scan `partial`/`unresolved` and flags the `missing` entries it could cover. Test stubs mirror the Scrutor 6.1.0 API, where `Scan` is declared in `Microsoft.Extensions.DependencyInjection`.
- A tool that can return an empty result says what it did not cover in a `note` field, written only when the result is empty (`check_di_completeness` for scans, `find_dead_code` and `detect_antipatterns` via their public `CleanResultNote` constants). The serializer options use `WhenWritingNull`, so a non-empty result carries no `note`.
- Captive dependency detection: Singleton consuming Scoped/Transient is flagged.
- A tool whose output grows with solution size carries `[McpMeta(ToolLimits.MaxResultSizeKey, ToolLimits.SolutionReportChars)]`. Without it, Claude Code moves a text result over 50,000 characters to a file; the value must stay at or below its 500,000 ceiling. `ToolMetaTests` lists the tools that declare it, so a new solution-wide tool goes in that list too.
- `detect_antipatterns` binds types for sync-over-async (`Task`/`ValueTask` receivers, or an unresolved type) and for its EF Core rules, and decides "test code" per project (a test-framework reference, or the assembly name), never by file path. It gates the EF rules on the referenced `Microsoft.EntityFrameworkCore` assembly being version 11 or later. Its tests stub EF in a project with that assembly name and an `AssemblyVersion`, and root the fake files outside `bin/`, which the tool skips.
- Optional parameters: most tools take a non-nullable `string` and convert empty to null (the pattern from when the SDK treated every parameter as required); `reload_solution` declares `string? solutionPath = null`. Follow the neighbouring tool.

## Dependencies

| Package | Purpose |
|---------|---------|
| `ModelContextProtocol` 1.3.0 | MCP server SDK (stdio transport) |
| `Microsoft.CodeAnalysis.CSharp.Workspaces` 5.12.0 | Roslyn C# semantic analysis; 5.12.0 is the compiler of the .NET 11 SDK and parses C# 15 (`union`). 5.3.0 reads a `union` declaration as `<invalid-global-code>` |
| `Microsoft.CodeAnalysis.Workspaces.MSBuild` 5.12.0 | MSBuildWorkspace for loading .sln/.slnx |
| `Microsoft.Build.Locator` 1.11.2 | Finds local MSBuild installation (highest SDK that the net10 host can load) |
| `Microsoft.Build.Framework` / `Microsoft.NET.StringTools` 18.7.1 | Pinned with `ExcludeAssets="runtime"`: Roslyn 5.12.0 needs Build.Framework >= 18.7.1 (NU1605 otherwise) and MSBuildLocator refuses a bundled copy (MSBL001) |
| `Microsoft.Extensions.Hosting` 10.0.8 | Generic host for DI + lifetime |
