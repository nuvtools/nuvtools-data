# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

NuvTools.Data is a multi-library .NET solution providing data access and manipulation utilities with Entity Framework Core integration. The solution targets .NET 8, .NET 9, .NET 10, and .NET 11 (`net8.0;net9.0;net10.0;net11.0`), and consists of five main libraries organized in a layered architecture:

1. **NuvTools.Data**: Core library with ORM-agnostic helpers for paging, filtering, and sorting
2. **NuvTools.Data.EntityFrameworkCore**: EF Core extensions for DbContext management and repository patterns
3. **NuvTools.Data.EntityFrameworkCore.SqlServer**: SQL Server-specific DbContext registration helpers
4. **NuvTools.Data.EntityFrameworkCore.PostgreSQL**: PostgreSQL-specific DbContext registration helpers with snake_case naming conventions
5. **NuvTools.Data.EntityFrameworkCore.Sqlite**: SQLite-specific DbContext registration helpers, for local and embedded databases

## Build Commands

```bash
# Build the entire solution
dotnet build NuvTools.Data.slnx

# Build in Release mode (generates NuGet packages)
dotnet build NuvTools.Data.slnx -c Release

# Restore dependencies
dotnet restore

# Clean build artifacts
dotnet clean
```

## Testing

```bash
# Run all tests
dotnet test

# Run tests in a specific project
dotnet test tests/NuvTools.Data.Test/NuvTools.Data.Test.csproj
dotnet test tests/NuvTools.Data.EntityFrameworkCore.Test/NuvTools.Data.EntityFrameworkCore.Test.csproj

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"
```

The test projects use NUnit as the testing framework (version 5.0.0) and target `net10.0` and `net11.0`.

## Project Structure

```
src/
  NuvTools.Data/                              # Core library (no dependencies)
    Paging/                                   # Paging abstractions and helpers
    Sorting/                                  # Sorting utilities
  NuvTools.Data.EntityFrameworkCore/          # EF Core base functionality
    Context/                                  # DbContextBase and interfaces
    Extensions/                               # DbContext extension methods
    Paging/                                   # Async paging for IQueryable
  NuvTools.Data.EntityFrameworkCore.SqlServer/
    Extensions/
      ServiceCollectionExtensions.cs          # SQL Server DI registration
  NuvTools.Data.EntityFrameworkCore.PostgreSQL/
    Extensions/
      ServiceCollectionExtensions.cs          # PostgreSQL DI registration
      ModelBuilderExtensions.cs               # Snake case naming convention helper
  NuvTools.Data.EntityFrameworkCore.Sqlite/
    Extensions/
      ServiceCollectionExtensions.cs          # SQLite DI registration

tests/
  NuvTools.Data.Test/
  NuvTools.Data.EntityFrameworkCore.Test/
  NuvTools.Data.EntityFrameworkCore.Sqlite.Test/
```

## Key Architecture Patterns

### Paging System

The paging system has two variants:
- `PagingWithQueryableList<T>`: For deferred execution with IQueryable (EF Core)
- `PagingWithEnumerableList<T>`: For in-memory collections with IEnumerable

Both inherit from `PagingBase<T, R>` which provides:
- `PageIndex`: Current page (0-indexed, validated via `PagingHelper.GetPageIndex`)
- `Total`: Total record count
- `List`: The paged data

Use `PagingWrapAsync()` for async EF Core queries and `PagingWrap()` for synchronous in-memory collections.

**Note:** The paging system uses 0-based indexing. The first page is `pageIndex: 0`, the second page is `pageIndex: 1`, etc.

### DbContext Extensions

The `DbContextBase` class (in NuvTools.Data.EntityFrameworkCore) provides a standard base implementation that:
- Implements `IDbContextCommands` and `IDbContextWithListCommands` interfaces
- Wraps transaction management (Begin/Commit/Rollback)
- Provides `AddAndSaveAsync`, `UpdateAndSaveAsync`, `RemoveAndSaveAsync` helpers that return `IResult` from NuvTools.Common
- Supports composite keys via `AddAndSaveWithCompositeKeyAsync` and `FindPrimaryKeyValues`
- Includes bulk operations: `SyncFromListAsync`, `AddOrUpdateFromListAsync`, `AddOrRemoveFromListAsync`
- Wraps execution strategies for connection resiliency via `ExecuteWithStrategyAsync`

All operations use the Result pattern (from NuvTools.Common.ResultWrapper) for error handling.

### Database Registration

SQL Server, PostgreSQL and SQLite libraries provide similar extension methods for DI registration:

**SQL Server:**
```csharp
services.AddDatabaseByConnectionName<MyContext>("ConnectionName");
services.AddDatabase<MyContext>(connectionString);
```

**PostgreSQL:**
```csharp
services.AddDatabaseByConnectionName<MyContext>("ConnectionName");
services.AddDatabase<MyContext>(connectionString);
// Snake case naming convention
modelBuilder.UseSnakeCaseNamingConvention();
```

**SQLite:**
```csharp
services.AddDatabase<MyContext>("Data Source=app.db");
services.AddDatabaseByConnectionName<MyContext>("ConnectionName");
```

SQLite registers no `IDbContextTransactionLock`: it allows one writer per database file, so
`AcquireTransactionLockAsync` does nothing there.

All support:
- Loading from appsettings.json (default) or IConfiguration
- Custom options builder actions (SqlServerDbContextOptionsBuilder/NpgsqlDbContextOptionsBuilder/SqliteDbContextOptionsBuilder)
- ServiceLifetime configuration (default: Scoped)

## Code Standards

### Assembly Configuration
- `ImplicitUsings` enabled
- `Nullable` reference types enabled
- XML documentation generation enabled (`GenerateDocumentationFile`)
- Code style enforcement enabled in build (`EnforceCodeStyleInBuild`)

### EditorConfig Rules
- CS1591 (missing XML comments): Suppressed
- IDE0063 (simple using statements): Suppressed

### NuGet Package Settings
- Version: 11.0.0 (keep synchronized across all projects; the major version follows the newest supported .NET)
- All packages include icon.png, LICENSE, and README.md
- Repository: https://github.com/nuvtools/nuvtools-data

## Dependencies

### Core Library (NuvTools.Data)
- No external dependencies (ORM-agnostic)

Platform packages are referenced per target framework from that framework's own .NET line: `net8.0` → 8.0.x, `net9.0` → 9.0.x, `net10.0` → 10.0.x, `net11.0` → 11.0.x (e.g. EF Core 8.0.34 / 9.0.23 / 10.0.15 / 11.0.0). Check the `.csproj` files for exact versions.

### EF Core Libraries
- Microsoft.EntityFrameworkCore (per framework)
- Microsoft.Extensions.Configuration.Json (per framework)
- NuvTools.Common 11.0.0

### SQL Server Library
- Microsoft.EntityFrameworkCore.SqlServer (per framework)
- System.Security.Cryptography.Pkcs (per framework; lifts the vulnerable version pulled in by Microsoft.Data.SqlClient)

### PostgreSQL Library
- Npgsql.EntityFrameworkCore.PostgreSQL (per framework: 8.0.11 / 9.0.4 / 10.0.4 / 11.0.0)

### SQLite Library
- Microsoft.EntityFrameworkCore.Sqlite (per framework, same versions as Microsoft.EntityFrameworkCore)

### Test Libraries
- NUnit 5.0.0
- NUnit3TestAdapter 6.3.1
- Microsoft.NET.Test.Sdk 18.12.0
- Microsoft.EntityFrameworkCore.InMemory (per framework)

## Development Guidelines

When modifying this codebase:
- Maintain multi-targeting for net8.0, net9.0, net10.0, and net11.0 (building requires the .NET 11 SDK)
- Reference platform packages per target framework from that framework's own .NET line
- Keep version numbers synchronized across all .csproj files
- Use the Result pattern for all data operations (IResult/IResult<T>)
- Prefer async operations with CancellationToken support
- Use `ConfigureAwait(false)` in library code for async calls
- Null validation via ArgumentNullException.ThrowIfNull for public APIs
- Follow existing naming conventions (snake_case for PostgreSQL tables/columns via UseSnakeCaseNamingConvention)

## CI and Releasing

`.github/workflows/ci.yml` builds the solution in Release with `-warnaserror` and runs the tests on every push and pull request to `main`.

Each package has its own manually-run publish workflow (`data-publish.yml`, `entityframeworkcore-publish.yml`, `postgresql-publish.yml`, `sqlserver-publish.yml` and `sqlite-publish.yml`), calling the reusable `package-publish.yml`. It reads `<Version>` from the `.csproj` (never computes it), verifies the package, pushes through nuget.org trusted publishing behind the `nuget` environment, and then writes the release tag (`data-vX.Y.Z`, `entityframeworkcore-vX.Y.Z`, `postgresql-vX.Y.Z`, `sqlserver-vX.Y.Z` and `sqlite-vX.Y.Z`). See *Releasing* in the README.

- A new package needs its own small workflow file and a row in the README table.
- The SourceLink and symbol settings (`PublishRepositoryUrl`, `EmbedUntrackedSources`, `IncludeSymbols`, `snupkg`) must be in every packable project: the workflow fails a package without its `.snupkg`.
- A package referenced as a project by another of this repository is published first; see *Releasing* in the README for the order.
