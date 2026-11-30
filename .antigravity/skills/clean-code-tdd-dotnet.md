# Skill: Clean Architecture, Pure ADO.NET & TDD (.NET 10 WebAPI)

## Strict Architectural Constraints
1. **ZERO ORMs / Mediators:** Do NOT install or use Entity Framework Core, Dapper, or MediatR.
2. **4-Project Clean Architecture Solution (`backend/BallastLane.sln`):**
   - `BallastLane.Domain`: Entities (`User`, `TaskItem`, `TaskItemStatus`), value objects, and `Result<T>` / `Error` types. Zero external NuGet dependencies.
   - `BallastLane.Application`: Business logic services / explicit use-case handlers, input validators, DTOs, and port interfaces (`IUserRepository`, `ITaskRepository`, `IPasswordHasher`, `ITokenProvider`, `IDbConnectionFactory` only in Infrastructure). **Must reference ONLY `BallastLane.Domain`—completely independent of Data Access and API.**
   - `BallastLane.Infrastructure`: Pure ADO.NET (`Npgsql`), `PostgresUserRepository`, `PostgresTaskRepository`, SQL schema initializer + demo data seeder, PBKDF2 `PasswordHasher`, and JWT `JwtTokenProvider`. References `Application` and `Domain`.
   - `BallastLane.Api`: ASP.NET Core Web API (`net10.0`), two distinct API route groups/controllers (`/api/auth` + `/api/users` and `/api/tasks`), JWT Bearer auth, `[Authorize]` / `[AllowAnonymous]` attributes, CORS, and consistent JSON error formatting matching `docs/api-contract.md`.
   - `BallastLane.Tests`: xUnit test suite covering **all three layers**:
     1. **Business Logic Layer** (`Application` handlers/services & validation rules with test doubles),
     2. **Data Access Layer** (`Infrastructure` SQL mappers, parameterized command builders, and repository behavior),
     3. **API Layer** (`Api` endpoints/controllers including status codes, auth boundaries, and error envelopes).
3. **Native Data Access (`Npgsql`):**
   - Use explicit `DbConnection` (`NpgsqlConnection`), `DbCommand`, `DbTransaction`, and `DbDataReader` with `async/await` (`OpenAsync`, `ExecuteReaderAsync`, `ExecuteNonQueryAsync`).
   - Always use parameterized queries (`cmd.Parameters.AddWithValue(...)` or typed `NpgsqlParameter`)—never string interpolation.
   - Map `DbDataReader` rows explicitly via static mapper methods (`MapToEntity(DbDataReader reader)`) for zero reflection overhead and deterministic unit testing.
4. **Clean Code & SOLID:**
   - Keep methods focused and readable; isolate SQL strings in dedicated repository classes.
   - Return domain `Result<T>` objects instead of throwing exceptions for expected validation, conflict, or not-found outcomes.
5. **TDD Workflow (Red -> Green -> Refactor):**
   - Write xUnit tests BEFORE or alongside each component across Data, Application, and API layers.
   - Run `dotnet test` and confirm 100% pass rate before marking any task `[READY-FOR-QA]`.
