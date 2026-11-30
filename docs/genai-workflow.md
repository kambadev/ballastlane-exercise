# Generative AI Workflow & Engineering Retrospective

> **Exercise Reference**: Addresses the **Generative AI tools** section (Page 2) and **GenAI tools** evaluation rubric (Page 3) of the Ballast Lane `.NET` Technical Interview Exercise.

---

## 1. Multi-Agent Contract-First Prompting Strategy

Rather than issuing a single unstructured prompt ("build me a task app")—which frequently causes ORM hallucinations, frontend/backend payload drift, and weak test coverage—this repository was engineered using a **local Contract-First Software Factory** ([AGENTS.md](../AGENTS.md)):

1. **Lock the Shared Contract First**: Defined exact routes, DTOs, status codes, database columns, and the RFC-style error envelope in [docs/api-contract.md](./api-contract.md) before writing any application code.
2. **Inject Explicit Architectural Guardrails (Skills)**:
   - Backend guardrails ([.antigravity/skills/clean-code-tdd-dotnet.md](../.antigravity/skills/clean-code-tdd-dotnet.md)): Strictly banned `Entity Framework Core`, `Dapper`, and `MediatR`; mandated 4-project Clean Architecture, parameterized `Npgsql` ADO.NET, static `DbDataReader` mappers, `Result<T>` domain returns, and 3-layer `xUnit` TDD.
   - Frontend guardrails ([.antigravity/skills/angular-modern.md](../.antigravity/skills/angular-modern.md)): Mandated Angular Standalone Components, Signals, `OnPush`, deterministic `data-testid` selectors, and zero browser console warnings.
3. **Parallel Specialist Execution + Independent QA Gate**: Dispatched isolated `backend-dev` and `frontend-dev` subagents concurrently against `docs/api-contract.md`, followed by an independent read-only `qa-engineer` subagent running `dotnet test`, `ng test`, `ng build`, and live Playwright MCP browser verification.

### Prompt Used to Generate the Task Management RESTful API

```markdown
Implement stories `BE-01`, `BE-02`, and `BE-03` inside `backend/` targeting `.NET 10` (`net10.0`).

1. Enforce `.antigravity/skills/clean-code-tdd-dotnet.md`: ZERO EF Core, ZERO Dapper, ZERO MediatR; pure `Npgsql` ADO.NET; strict TDD.
2. Enforce `docs/api-contract.md` (`v1.0.0`) across all routes, `camelCase` JSON payloads, status codes, and `{ code, message, errors }` error envelopes.
3. Structure `backend/BallastLane.sln` into 4 Clean Architecture projects + 1 xUnit test project:
   - `BallastLane.Domain`: `User`, `TaskItem` (`title`, `description`, `status`, `dueDate`, `userId`), `TaskItemStatus`, and `Result<T>` / `Error` (zero NuGet packages).
   - `BallastLane.Application`: Use-case services (`AuthService`, `TaskService`, `HealthService`), input validators, DTOs, and repository/security port interfaces (`IUserRepository`, `ITaskRepository`, `IPasswordHasher`, `ITokenProvider`). Must reference ONLY `BallastLane.Domain`.
   - `BallastLane.Infrastructure`: Pure `Npgsql` ADO.NET (`PostgresUserRepository`, `PostgresTaskRepository` with typed `NpgsqlParameter` and static `DbDataReader` mappers), `DatabaseInitializer` (schema bootstrap + idempotent demo user & sample tasks seeder), `Pbkdf2PasswordHasher`, and `JwtTokenProvider`.
   - `BallastLane.Api`: Two distinct API controllers (`SystemAuthUsersController` and `TasksController`) demonstrating both `[AllowAnonymous]` and `[Authorize]` endpoints, custom `JwtBearerEvents` for structured `401` JSON envelopes, and CORS for `http://localhost:4200`.
   - `BallastLane.Tests`: xUnit tests across ALL 3 layers (Application Business Logic, Infrastructure Data Access, and API HTTP endpoints).
```

---

## 2. Representative Generated Output Code

### Pure ADO.NET Repository Slice (`BallastLane.Infrastructure`)
From `backend/src/BallastLane.Infrastructure/Data/PostgresTaskRepository.cs`:

```csharp
public async Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(
    Guid userId,
    TaskItemStatus? statusFilter,
    CancellationToken ct = default)
{
    var sql = statusFilter.HasValue
        ? $"SELECT {SelectColumns} FROM tasks WHERE user_id = @user_id AND status = @status ORDER BY due_date ASC, created_at_utc DESC;"
        : $"SELECT {SelectColumns} FROM tasks WHERE user_id = @user_id ORDER BY due_date ASC, created_at_utc DESC;";

    await using var connection = _connectionFactory.CreateConnection();
    await connection.OpenAsync(ct);

    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.Add(new NpgsqlParameter("@user_id", NpgsqlDbType.Uuid) { Value = userId });
    if (statusFilter.HasValue)
    {
        command.Parameters.Add(new NpgsqlParameter("@status", NpgsqlDbType.Varchar)
        {
            Value = statusFilter.Value.ToString()
        });
    }

    var items = new List<TaskItem>();
    await using var reader = await command.ExecuteReaderAsync(ct);
    while (await reader.ReadAsync(ct))
    {
        items.Add(DataReaderMappers.MapToTaskItem(reader));
    }

    return items;
}
```

### Thin API Controller Slice (`BallastLane.Api`)
From `backend/src/BallastLane.Api/Controllers/TasksController.cs`:

```csharp
[ApiController]
[Authorize]
[Route("api/tasks")]
[Produces("application/json")]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService) => _taskService = taskService;

    [AllowAnonymous]
    [HttpGet("public-stats")]
    public async Task<IActionResult> GetPublicStats(CancellationToken ct)
        => Ok(await _taskService.GetPublicStatsAsync(ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTaskById([FromRoute] string id, CancellationToken ct)
    {
        if (!User.TryGetUserId(out var userId))
            return Error.Unauthorized().ToActionResult();

        if (!Guid.TryParse(id, out var taskId))
            return Error.NotFound("Task was not found.").ToActionResult();

        var result = await _taskService.GetUserTaskByIdAsync(userId, taskId, ct);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToActionResult();
    }
}
```

---

## 3. How AI Suggestions Were Validated

1. **Automated Architectural Fitness Tests (`CleanArchitectureBoundaryTests.cs`)**:
   - Rather than trusting that the AI kept Clean Architecture clean, an `xUnit` reflection test inspects `BallastLane.Domain` and `BallastLane.Application` assembly references on every `dotnet test` run to guarantee `Application` never references `Infrastructure`, `Api`, `Npgsql`, or `Microsoft.AspNetCore.*`.
   - Verified `0` occurrences of prohibited packages (`EntityFramework`, `Dapper`, `MediatR`) across all `.csproj` files.
2. **3-Layer Automated Test Gate (`50` Backend + `5` Frontend Tests)**:
   - **Application Layer (`31` tests)**: Validates business rules, trimming, field length limits, status parsing, duplicate email handling, and cross-user isolation in memory.
   - **Data Access Layer (`10` tests)**: Verifies static `DbDataReader` column mappers, PBKDF2 hash verification, JWT claim generation, and real PostgreSQL 18 CRUD + transactional demo seeding.
   - **API Layer (`9` tests)**: Uses `WebApplicationFactory<Program>` to assert real HTTP serialization, CORS headers, `[AllowAnonymous]` vs. `[Authorize]` routes, `Location` headers on `201 Created`, and structured error JSON.
3. **Live Browser End-to-End Verification (`qa-engineer` + Playwright MCP)**:
   - Exercised unauthenticated route guards, live logged-out stats banner, invalid-credential `401` alerts, 1-click demo login, task creation/filtering/editing/deletion, new user registration isolation, and verified **zero browser console warnings or uncaught JS errors**.

---

## 4. Corrections & Refinements Applied During Design & Execution

- **Preventing Clean Architecture vs. Vertical-Slice Drift**: Initial generic `.NET` skill templates suggested single-project `Features/<Domain>/` folders. Reviewing the exercise rubric revealed an explicit requirement that the *Business Logic Layer be independent of the Data Layer and API*, so we refactored the skill before code generation into a strict **4-project `.sln`** (`Domain`, `Application`, `Infrastructure`, `Api`).
- **Standardizing Framework-Level `401` & Model-Binding Responses**: Out-of-the-box ASP.NET Core `JwtBearer` returns an empty `401` body and `[ApiController]` returns default `ValidationProblemDetails`, which breaks frontend error parsers expecting `{ code, message, errors }`. We explicitly wired `JwtBearerEvents.OnChallenge` / `OnForbidden` and `InvalidModelStateResponseFactory` so framework errors and domain `Result<T>` errors emit the exact same JSON contract.
- **Eliminating Browser Console Noise & E2E Dialog Hangs**: Instructed the frontend build to use an inline data-URI SVG favicon (preventing `favicon.ico` `404` console noise) and a 2-step inline delete confirmation instead of blocking `window.confirm()` dialogs.
- **Local Environment Pre-Flight Check**: Caught a `.env` username mismatch (`Username=su` vs. PostgreSQL's `postgres` role) and aligned target frameworks to the installed `.NET 10.0.404` SDK prior to launching parallel implementation.

---

## 5. Edge Cases, Authentication & Validation Handling

- **SQL Injection Prevention**: Every SQL statement in `PostgresUserRepository` and `PostgresTaskRepository` uses explicit typed `NpgsqlParameter` (`NpgsqlDbType.Uuid`, `NpgsqlDbType.Varchar`, `NpgsqlDbType.Date`). Even dynamic column projections use `private const string SelectColumns`.
- **Password & Token Security**: Passwords are normalized/validated (`8..128` chars) and hashed using **PBKDF2-SHA256** (`Rfc2898DeriveBytes.Pbkdf2` with `100,000` iterations, random `16`-byte salt, and `CryptographicOperations.FixedTimeEquals` constant-time verification). JWTs carry `sub` (`Guid`), `email`, and `name` claims with strict lifetime validation (`ClockSkew = TimeSpan.Zero` / minimal tolerance).
- **Preventing Cross-User Enumeration (`IDOR` Protection)**: All task queries/mutations scope SQL `WHERE id = @id AND user_id = @user_id` (and validate ownership in `TaskService`). Accessing, updating, or deleting another user's task returns `404 NOT_FOUND` rather than `403 Forbidden`, preventing attackers from probing valid task UUIDs.
- **Input Normalization & Boundary Validation**:
  - Emails are trimmed and lowercased (`demo@ballastlane.com` == `  DEMO@BallastLane.com  `), enforcing case-insensitive uniqueness (`409 EMAIL_ALREADY_EXISTS`).
  - Task `title` is trimmed (`1..150` chars, rejecting whitespace-only strings), `description` defaults `null` to `""` (`<= 1000` chars), `status` validates exact enum values (`Todo`, `InProgress`, `Done`), and `dueDate` validates strict `"YYYY-MM-DD"` ISO dates via `DateOnly.TryParseExact`.
  - Malformed route GUIDs (`/api/tasks/not-a-guid`) return a clean `404 NOT_FOUND` envelope rather than a `400`/`500` stack trace.
