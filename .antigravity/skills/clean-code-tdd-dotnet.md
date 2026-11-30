# Skill: Clean Code, Pure ADO.NET & TDD (.NET WebAPI)

## Strict Architectural Constraints
1. **ZERO ORMs / Mediators:** Do NOT install or use Entity Framework Core, Dapper, or MediatR.
2. **Native Data Access (`Npgsql` / `Microsoft.Data.SqlClient`):**
   - Use explicit `DbConnection` (`NpgsqlConnection`), `DbCommand`, `DbTransaction`, and `DbDataReader` with `async/await` (`OpenAsync`, `ExecuteReaderAsync`, `ExecuteNonQueryAsync`).
   - Always use parameterized queries (`cmd.Parameters.AddWithValue(...)`)—never string interpolation.
   - Map `DbDataReader` rows explicitly via static mapper methods (`MapToEntity(DbDataReader reader)`) for zero reflection overhead and Native AOT readiness.
3. **Explicit Use-Case Handlers (No MediatR):**
   - Organize by Vertical Slices (`Features/<Domain>/CreateItemHandler.cs`).
   - Define clean handler interfaces (`IHandler<TRequest, TResponse>`) registered explicitly in `Program.cs` DI (`builder.Services.AddScoped<...>()`).
   - Use .NET Minimal APIs with typed `Results<Ok<T>, NotFound, BadRequest<ProblemDetails>>`.
4. **Clean Code & SOLID:**
   - Keep methods under 20 lines; isolate SQL strings in dedicated repository classes (`IItemRepository` / `PostgresItemRepository`).
   - Return domain `Result<T>` objects instead of throwing exceptions for expected business validation failures.
5. **TDD Workflow (Red -> Green -> Refactor):**
   - Write xUnit unit tests (testing handlers with mocked `IItemRepository`) and integration tests BEFORE or alongside implementation.
   - Run `dotnet test` and confirm 100% pass rate before marking any task `[READY-FOR-QA]`.
