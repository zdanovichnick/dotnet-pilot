---
name: breaking-changes
description: .NET 9, .NET 10 and .NET 11 breaking changes and migration gotchas that affect common patterns.
---

# .NET Breaking Changes & Migration Gotchas

## .NET 9

### HybridCache replaces IDistributedCache patterns
`HybridCache` (`Microsoft.Extensions.Caching.Hybrid`) is the new recommended caching abstraction.
The old `IDistributedCache` + `GetOrCreateAsync` pattern still works but `HybridCache` adds stampede protection and serialization improvements.
Migration: replace `IDistributedCache` injections with `HybridCache` where you own the code.

### OpenAPI document generation built-in
`Microsoft.AspNetCore.OpenApi` replaces `Swashbuckle.AspNetCore` for OpenAPI document generation.
Swashbuckle is not officially updated for .NET 9+ minimal API metadata.
Migration: `builder.Services.AddOpenApi()` + `app.MapOpenApi()` + Scalar for UI.

### TimeProvider is now first-class
`TimeProvider.System` is the production singleton; inject `TimeProvider` in services.
`DateTime.Now` / `DateTime.UtcNow` in production code is an antipattern.

## .NET 10

### Nullable analysis improvements
Compiler may flag previously-passing code as nullable warnings.
If you get new CS8602/CS8603/CS8604 warnings after upgrading, check for unchecked nullability assumptions.

### `params` collections
`params IEnumerable<T>` now works (not just arrays). Logging calls and test helpers may pick up new overloads — verify behavior is unchanged.

## .NET 11 (STS; .NET 10 stays the LTS)

The list below is the subset that bites typical API solutions. `skills/net11-features` carries the
full upgrade checklist.

### OpenAPI 3.2 is the default document version
`Microsoft.AspNetCore.OpenApi` now emits OpenAPI 3.2. A TypeScript client generator or API gateway
that only reads 3.0/3.1 fails or drops fields. Confirm the generator accepts 3.2 before upgrading
(see `skills/api-contract`).

### Hosting and configuration behave differently
`host.RunAsync()` fails when a `BackgroundService` throws, so a crashed worker exits non-zero. An
empty string from a chained configuration source overrides earlier providers. DI disposal throws
`AggregateException` when several services fail to dispose.

### Removed APIs
`UseConcurrencyLimiter` (use rate limiting) and `SetCompatibilityVersion` no longer compile.
Microsoft.OpenApi 3.x removes `OpenApiString` and the other `OpenApiAny` types from transformers.

## EF Core 9

### `UseSeeding` / `UseAsyncSeeding` replaces `HasData`
`HasData` still works but `UseSeeding` is the new recommended approach for data seeding that requires DI.

### `ExecuteUpdateAsync` with complex expressions
Some LINQ expressions in `ExecuteUpdateAsync` that worked in EF 8 may require rewriting for EF 9's stricter translation. Run integration tests after upgrade.

## EF Core 11

- Requires the .NET 11 SDK; EF Core 11 does not run on .NET 10.
- `Property(x => x.Array)` now maps an array or list as a single scalar value, so `Contains`/`Length` on it stop translating. Use `PrimitiveCollection(...)` (see `skills/net11-features`).
- Vector properties are not loaded by default. Project them explicitly when the entity is read.
- `Migrate()` / `MigrateAsync()` throws when the context has no migrations. Guard startup code that called it unconditionally.
- `dotnet ef` writes its log output to stderr. A script that parses stdout is unaffected; one that treats stderr as failure breaks.
- Entra ID sign-in to SQL Server needs `Microsoft.Data.SqlClient.Extensions.Azure` (SqlClient 7.0); it fails at connect time without it.
- `Microsoft.EntityFrameworkCore.Tools` no longer brings in `Microsoft.EntityFrameworkCore.Design`; `dotnet ef` fails until the startup project references it.
- `EFOptimizeContext` is removed and silently ignored; use `EFScaffoldModelStage` / `EFPrecompileQueriesStage`.
- Split queries throw `DbQueryConcurrencyException` on a concurrent change; owned JSON collections without a key are obsolete (use `ComplexCollection`).

## Npgsql 11

- Targets PostgreSQL 16 by default; older servers need `SetPostgresVersion`.
- `40001` / `40P01` during `SaveChanges` now throw `DbUpdateConcurrencyException`, not `InvalidOperationException`.
- Rolling back an initial migration drops enums, ranges and collations unless `Down()` is edited.

## Polly v8 (from v7)

### Complete API rewrite
`Policy.Handle<>().Retry()` does NOT exist in v8.
New API: `new ResiliencePipelineBuilder().AddRetry(new RetryStrategyOptions { ... }).Build()`.
The `Microsoft.Extensions.Http.Resilience` package handles `IHttpClientFactory` wiring automatically.

## xUnit v3 (from v2)

### Constructor injection from DI
xUnit v3 supports constructor injection from a shared test DI container.
`IClassFixture<T>` still works but you can now use `[TestContext]` parameter injection for richer test context.
