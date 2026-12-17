---
name: net11-features
description: .NET 11 / C# 15 / ASP.NET Core 11 / EF Core 11 — what is new, what is still preview, and the upgrade gotchas from .NET 10. Covers union types, `with(...)` collection arguments, labeled break/continue, extension indexers, EF Core 11 and Npgsql 11 breaking changes, the hosting, configuration and DI behaviour changes, and the OpenAPI 3.2 default.
when_to_use: The solution targets or is moving to net11.0; before using a C# 15 feature, an EF Core 11 or ASP.NET Core 11 API; when planning or reviewing a .NET 10 to .NET 11 upgrade; when a build on net11.0 behaves differently from net10.0.
---

# .NET 11 (C# 15)

.NET 11 shipped 2026-11-10 as an **STS** release (two years of support). .NET 10 is still the
LTS. Do not retarget a solution for the sake of it: `net10.0` stays correct until the user or the
team chooses `net11.0`.

## Check before you write

.NET 11 is newer than most model training data. Before using a .NET 11 API or C# 15 syntax:

1. Read the target: `<TargetFramework>` in the `.csproj`, `global.json`, `dotnet --version`. Installing
   the SDK alone does not retarget anything.
2. Confirm the API against current docs (Microsoft Learn, or Context7 when it is connected) rather
   than recalling a signature. A member that was in a preview may have changed by GA.
3. A feature this file marks **preview** or **experimental** needs the user's say-so in production code.

## C# 15

C# 15 is the default language version for `net11.0`. Only the updated memory-safety rules need
`<LangVersion>preview</LangVersion>` (plus the `updated-memory-safety-rules` feature flag); leave
them out of production code.

```csharp
public union Pet(Cat, Dog, Bird);                              // union type
List<string> names = [with(capacity: values.Length * 2), .. values];   // collection expression arguments
outer: foreach (var row in rows) { foreach (var c in row) { if (c is null) continue outer; } }  // labeled jump
extension(IEnumerable<int> sequence) { public int this[int index] => sequence.ElementAt(index); } // extension indexer
```

- **Union types.** Case types need no common base; each converts implicitly to the union, and a
  `switch` over the union is exhaustive without a discard arm. This repo's house type for expected
  failures stays `Result<TValue, TError>` (`skills/error-handling`); introduce a union into an error
  flow only by a team decision, because it changes every caller.
- **`with(...)` arguments** must be the **first** element. They are not supported for arrays or span
  types, and an argument cannot be `dynamic`. The `modern-csharp` rule that `[..a, ..b]` allocates
  still holds.
- **Closed hierarchies** are part of C# 15 as well. Read the language reference for the current
  syntax before writing one; do not infer it from `sealed` or `abstract`.
- **Labeled `break` / `continue`** replace a Boolean flag or a `goto`. Analyzer `IDE0410` flags the
  patterns they can replace.
- **Extension indexers** extend the C# 14 `extension(...)` block from `modern-csharp`.
- **The Roslyn server and C# 15.** `dnp-roslyn` older than 0.6.0 reads a `union` declaration as
  invalid code, so symbol and reference lookups miss it. Check with `dnp-roslyn version` and
  update the tool before trusting an empty result on a file that declares a union. `with(...)`
  arguments and labeled jumps were not probed; treat an empty result near them the same way.

## Runtime and SDK

- **Runtime Async** is a preview feature (`<Features>runtime-async=on</Features>`). Not for
  production code.
- **Minimum CPU requirements rose** on x86/x64 and Arm64. Check the target hosts and container base
  images before deploying a `net11.0` build to old hardware.
- The **Native AOT CLI host** is on by default, so `dotnet --help` and version queries skip the
  managed CLI. A script that wraps the CLI should still pass on both.
- `dotnet test` gains `--timeout` and `--maximum-failed-tests`; `dotnet run -e NAME=value` passes
  environment variables.
- `dotnet test` inside a container needs a writable VSTest artifacts directory. The rule and the fix
  are in `skills/testing-dotnet`.

## Libraries

- **System.Text.Json** serializes C# unions. ASP.NET Core uses that anywhere it reads or writes
  JSON, including minimal API and MVC bodies.
- **LINQ `FullJoin`** keeps unmatched elements from both sides. EF Core 11 translates it to
  `FULL JOIN`, and adds `MaxBy` / `MinBy` translation.
- **Zstandard** moved into `System.IO.Compression`; ZIP reads validate CRC32.
- **`Decimal32` / `Decimal64` / `Decimal128`** are new IEEE 754 decimal types. Conversions between
  decimal and binary floating-point round the exact source value once, which can change a result
  that a .NET 10 conversion produced. Re-run numeric tests.
- Process APIs gained `Process.Signal(PosixSignal)` and an exit-status type. When the
  `dotnet11:process-api-net11` skill is installed, prefer it for process work.

## Hosting, configuration and DI

- **`IHost.RunAsync`, `Run`, `StopAsync` and `WaitForShutdownAsync` now fail when a
  `BackgroundService` throws** (with the default `BackgroundServiceExceptionBehavior.StopHost`).
  One failure is rethrown as is; several become an `AggregateException`. A worker that exited with
  code 0 after a crash now exits non-zero, so the orchestrator sees the failure. That is usually
  correct; keep the old exit code only with an explicit `try`/`catch` around `await host.RunAsync()`.
- **An empty string from a chained configuration source now overrides earlier providers**
  (`AddConfiguration`). `null` still means absent. Binding `""` to an `int` throws
  `InvalidOperationException`. When the empty value must not win, remove the key or make it `null`.
  There is no compatibility switch.
- **Disposing a DI scope or the root provider now disposes every service.** One failing `Dispose`
  is rethrown as is; several become an `AggregateException`. Catch `AggregateException` before a
  general handler when disposal failures matter.
- **`[OptionsValidator]` on a class with an explicit `IValidateOptions<T>.Validate` is error
  `SYSLIB1205`.** Remove the explicit method to keep the generated validator, or remove
  `[OptionsValidator]` and write `Validate` yourself. Suppressing the diagnostic does not fix it.

## ASP.NET Core 11

- **OpenAPI documents default to 3.2.** This is a breaking change for anything that reads the
  document: confirm the TypeScript generator in `skills/api-contract` accepts 3.2 before upgrading
  a solution that has a React client.
- Minimal API endpoint filters now run even when parameter binding fails. A filter that assumed
  bound arguments exist needs a guard.
- Async validation is available for minimal APIs and Blazor forms.
- **Microsoft.OpenApi 3.x.** `OpenApiString`, `OpenApiInteger` and the other `OpenApiAny` types are
  gone: write `JsonValue.Create("...")`. Nested schemas are `IOpenApiSchema`, and `ParseNode` is
  removed. A document, operation or schema transformer written for .NET 10 can fail to compile.
- **The document keeps every `ProducesResponseType` / `.Produces<T>()` per status code.** Before,
  the last declaration for a status won. Two types for one status and content type become `anyOf`.
  Regenerate the client types and diff them; remove stale declarations.
- **`servers[0].url` has no trailing slash when `PathBase` is empty.** Code that joins it with a
  path, and snapshot tests of the document, see a different string.
- **Hosting emits the OpenTelemetry HTTP semantic-convention tags by default** (`http.route`,
  `http.response.status_code`, `url.path` and more), and a conventional route reports resolved
  values (`Store/Checkout/{id?}`). `Activity.StatusDescription` is no longer set on an unhandled
  exception. Update `OpenTelemetry.Instrumentation.AspNetCore` so it does not add the same tags
  twice; `skills/opentelemetry` has the setup.
- **Removed, so the build fails:** `UseConcurrencyLimiter`, `AddQueuePolicy` and `AddStackPolicy`
  (move to `AddRateLimiter` with `AddConcurrencyLimiter` and `RequireRateLimiting`), and
  `SetCompatibilityVersion` / `CompatibilityVersion` (delete the call; it did nothing since 3.0).
- Response compression and request decompression gain Zstandard.
- Blazor AI components and QuickGrid `AnchorMode` / `ItemComparer` are experimental; QuickGrid
  needs an opt-in for analyzer `ASP0030`.

## EF Core 11

EF Core 11 requires the .NET 11 SDK and runtime and does not run on earlier .NET. A solution that
multi-targets `net10.0;net11.0` cannot reference EF Core 11 from the `net10.0` leg.

- **Configure an array or list column with `PrimitiveCollection(...)`, not `Property(...)`.**
  In EF Core 11, `Property(x => x.Ids)` on an `int[]` or `List<string>` makes it a scalar, even
  when the call only adds `IsRequired()`, `HasColumnName()` or `HasColumnType("uuid[]")`. LINQ
  on that column (`Ids.Contains(id)`, `.Length`, `[0]`) then throws "could not be translated" at
  run time. The build stays green and the in-memory provider never translates SQL, so only a test
  on the real provider (or `ToQueryString()`) catches it. EF Core 11.0.1 adds a model-building
  warning for this case; 11.0.0 says nothing. An unconfigured array property is still
  a primitive collection. All providers are affected (Npgsql and SQL Server reproduce it); EF Core
  10 is not. The model snapshot often already records the column as a primitive collection, so
  the fix needs no migration — confirm with `dotnet ef migrations add` producing an empty one.
  `byte[]` is a binary scalar and keeps `Property(...)`; a `HasConversion(...)` column is
  deliberately scalar. `mcp__roslyn__detect_antipatterns` reports the rest as
  `ef_scalar_collection`. Sources: npgsql/efcore.pg#4124, dotnet/efcore#39600.
- **Entra ID sign-in to SQL Server needs another package.** EF Core 11 uses Microsoft.Data.SqlClient
  7.0, which moved Azure authentication out of the core package. `Authentication=Active Directory …`
  in the connection string, or a `SqlAuthenticationMethod.ActiveDirectory*` value
  (`ActiveDirectoryDefault`, `ActiveDirectoryManagedIdentity`, `ActiveDirectoryServicePrincipal`,
  `ActiveDirectoryInteractive` and others), fails at connect time until the project references
  `Microsoft.Data.SqlClient.Extensions.Azure` (7.0.0). The build stays green. `ActiveDirectoryPassword`
  is obsolete; move to `ActiveDirectoryDefault` or `ActiveDirectoryInteractive`.
- **`Microsoft.EntityFrameworkCore.Tools` and `.Tasks` no longer bring in
  `Microsoft.EntityFrameworkCore.Design`.** A startup project that had Design only through Tools
  makes every `dotnet ef` command fail. Add
  `<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="11.0.0" PrivateAssets="all" />`.
- **`EFOptimizeContext` is removed**, and MSBuild ignores a property it does not know, so the
  compiled model quietly stops being generated. Use `<EFScaffoldModelStage>publish</EFScaffoldModelStage>`
  and `<EFPrecompileQueriesStage>publish</EFPrecompileQueriesStage>` (`build` also works; any other
  value turns that step off). `PublishAot=true` turns publish-time generation on by itself.
- **Split queries throw `DbQueryConcurrencyException`** when rows change between the split
  statements. EF Core 10 returned an empty child collection with no error. Retry the query, run it
  in a serializable or snapshot transaction, or use `AsSingleQuery()`.
- **Owned JSON collections without a key are obsolete** (`CoreEventId.OwnedEntityMappedToJsonCollectionWarning`):
  `OwnsMany(b => b.Posts, b => b.ToJson())` where `Post` has no key. Use
  `ComplexCollection(b => b.Posts, b => b.ToJson())`, or give the owned type a key and call `HasKey`.
  `mcp__roslyn__detect_antipatterns` reports it as `ef_owned_json_collection_without_key`.
- Assigning the same owned instance to more than one navigation throws `InvalidOperationException`.
- `UseSqlServer` defaults to **compatibility level 160**.
- Vector properties are **not loaded by default**. SQL Server vector search and vector indexes are
  experimental.
- `Migrate()` / `MigrateAsync()` with **no migrations** now throws by default.
- New scaffolded migrations use the full ID prefixed by `_` as the C# class name in both partial
  declarations. Use the migration ID from `dotnet ef migrations list --no-connect` for scripting.
- The `dotnet ef` CLI writes its logs to **stderr**. A script that parsed log text from stdout
  must read stderr as well. Use the exit code to determine failure.
- Analyzer warning when `ToAsyncEnumerable` is used on an EF query; use `AsAsyncEnumerable`.
  A code fix is provided.
- Complex types and JSON columns now work with TPT and TPC inheritance.
- New CLI options: `database update --add`, `migrations remove --offline`, `--context "*"` for all
  contexts, and a `.config/dotnet-ef.json` file. Keep `--context <Name>` on every command when the
  solution has more than one `DbContext` and the command must touch one.
- Cosmos provider: the `__jObject` shadow property is gone, unmapped properties are no longer
  preserved, and projections containing undefined values throw `InvalidOperationException`.

## Npgsql 11 (Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0)

- **Targets PostgreSQL 16 by default** (was 14). For an older server, set
  `o.SetPostgresVersion(14, 0)` inside `UseNpgsql`, or the generated SQL can use features the
  server lacks.
- **A serialization failure (`40001`) or deadlock (`40P01`) in `SaveChanges` now throws
  `DbUpdateConcurrencyException`**, with the `PostgresException` as the inner exception. The default
  non-retrying strategy no longer wraps transient failures in `InvalidOperationException`. A `catch`
  or a retry predicate written for the old type stops matching. Npgsql adds no automatic retry.
- **Rolling back a new initial migration now drops enum, range and collation definitions.** Remove
  those drops from `Down()` to keep them.
- `NpgsqlServiceCollectionExtensions` is now `NpgsqlEntityFrameworkServiceCollectionExtensions`.
  Calls to `AddNpgsql<T>(...)` compile unchanged; a library compiled against the old class must be
  rebuilt.
- New: `HasIndex` over members of a `ToJson()` complex type; `EF.Functions.JsonContains` and
  `JsonExists` on `ToJson()` types; PostgreSQL 18 temporal keys (`HasKey(...).WithoutOverlaps()`,
  `.WithPeriod()` on the foreign key).

## Upgrade checklist (net10.0 to net11.0)

1. `<TargetFramework>` and `<TargetFrameworks>` in every project, or one `Directory.Build.props`.
2. `global.json` SDK pin, CI images, Dockerfile base images.
3. `Microsoft.*` and `Microsoft.EntityFrameworkCore.*` versions in `Directory.Packages.props`
   (`dnp-nuget-auditor` checks consistency); the `dotnet-ef` tool version. Add the packages EF Core 11
   no longer brings in: `Microsoft.EntityFrameworkCore.Design` where `dotnet ef` runs, and
   `Microsoft.Data.SqlClient.Extensions.Azure` for Entra ID sign-in.
4. `dotnet build` with warnings visible, then `dotnet test`. New analyzer warnings are information,
   not noise.
5. Re-run the OpenAPI export and the client generator; diff the generated types.
6. A new migration only through `dotnet ef migrations add`; do not hand-edit the snapshot.

## Verified against

Microsoft Learn: What's new in C# 15, What's new in EF Core 11, What's new in ASP.NET Core in
.NET 11, What's new in .NET 11; the .NET 11 announcement (2026-11-10). Checked 2026-12-01. The breaking-change pages for
.NET 11, ASP.NET Core 11 and EF Core 11 and the Npgsql 11.0 release notes: checked 2026-12-17. The
ASP.NET Core 11 page was only partly read, so an item above that is not on the official page for
your build is a reason to check, not to trust this file.

## See Also
- `skills/modern-csharp/SKILL.md` — C# 12–14, which C# 15 builds on
- `skills/api-contract/SKILL.md` — the OpenAPI 3.2 default lands here
- `skills/ef-core-patterns/SKILL.md` — migrations rules that still apply
- `knowledge/breaking-changes.md` — one-line summary per release
