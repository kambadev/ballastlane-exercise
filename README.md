# Ballast Lane Technical Exercise — Task Management System

Fullstack web application built with **`.NET 10` (C# / ASP.NET Core Web API)**, **pure `Npgsql` ADO.NET**, **`PostgreSQL`**, and **`Angular 21`**, adhering strictly to **Clean Architecture** and **Test-Driven Development (TDD)**—with **zero Entity Framework Core, zero Dapper, and zero MediatR**.

> **Note for Reviewers**: Per the exercise instructions, this `README.md` serves both as **my technical presentation (thought process, architectural trade-offs, and GenAI engineering workflow)** and the **setup/demo guide** for this repository.

---

## Table of Contents
1. [Informal User Story & Scope Choice](#1-informal-user-story--scope-choice)
2. [My Engineering Thought Process & Design Decisions](#2-my-engineering-thought-process--design-decisions)
3. [Clean Architecture & Repository Structure](#3-clean-architecture--repository-structure)
4. [Generative AI Workflow (Prompt, Output, Validation & Critique)](#4-generative-ai-workflow-prompt-output-validation--critique)
5. [Seeded Demo Credentials](#5-seeded-demo-credentials)
6. [Local Setup & Running the Application](#6-local-setup--running-the-application)
7. [Running the 3-Layer Test Suite](#7-running-the-3-layer-test-suite)

---

## 1. Informal User Story & Scope Choice

> **User Story**: *"As **Alex**, a software engineer juggling daily deliverables, I want to create an account, sign in securely, and create, view, filter, update, and delete my personal tasks—tracking each task's `title`, `description`, `status` (`Todo`, `InProgress`, `Done`), and `due_date`—while also allowing unauthenticated visitors to check live platform health and aggregate completion metrics, so that I stay on top of deadlines from any device."*

**Why I chose Task Management**: Reviewing the PDF end-to-end, Page 1 asks for a user-story-driven CRUD + Auth application while Page 2 (*Generative AI tools*) asks how to prompt, validate, and harden a Task Management REST API (`title`, `description`, `status`, `due_date`, owned by `User`). Unifying both around the same domain allowed me to present real, running, tested production code rather than a hypothetical GenAI example.

---

## 2. My Engineering Thought Process & Design Decisions

### A. Interpreting the *"Second API"* Requirement Pragmatically
Page 1 states: *"Develop an ASP.NET Web API with endpoints that allow users to perform CRUD operations on the data. Additionally, a second API should include endpoints for user creation, user login, and authorized and non-authorized endpoints."*
- **Decision**: Rather than splitting a small two-table system into two separate microservice processes (which introduces cross-process startup friction without domain justification), I structured the HTTP layer into **two distinct, cohesive API controllers** inside one deployable Web API host:
  1. **`SystemAuthUsersController`** (`/api/health`, `/api/auth/register`, `/api/auth/login`, `/api/users/me`)
  2. **`TasksController`** (`/api/tasks/public-stats`, `/api/tasks` CRUD)
- Both groups explicitly demonstrate **non-authorized (`[AllowAnonymous]`)** endpoints (`GET /api/health`, `GET /api/tasks/public-stats`, registration, login) alongside **JWT-authorized (`[Authorize]`)** endpoints (`/api/users/me` and all user task operations).

### B. Enforcing Clean Architecture at Compile Time & Test Time
A key grading criterion in the PDF is that **the Business Logic layer must be independent of both the Data Layer and the API**.
- **Decision**: Instead of relying on folder conventions inside a single `.csproj` (where an accidental `using Npgsql;` or `using Microsoft.AspNetCore.Mvc;` can silently violate layering), I split the backend into **four separate `.NET 10` projects**:
  - `BallastLane.Domain` — Core entities (`User`, `TaskItem`, `TaskItemStatus`) and `Result<T>` / `Error` primitives. **Zero NuGet packages.**
  - `BallastLane.Application` — Business rules, input validation (`AuthValidator`, `TaskValidator`), DTOs, use-case services (`AuthService`, `TaskService`, `HealthService`), and port interfaces (`IUserRepository`, `ITaskRepository`, `IPasswordHasher`, `ITokenProvider`). **References `Domain` only.**
  - `BallastLane.Infrastructure` — Pure `Npgsql` ADO.NET repositories, database initializer/seeder, PBKDF2 password hasher, and JWT token provider.
  - `BallastLane.Api` — Thin HTTP controllers, JWT Bearer wiring, CORS, and uniform JSON error serialization.
- **Verification**: Added `CleanArchitectureBoundaryTests.cs` to inspect compiled assembly references on every `dotnet test` run, guaranteeing `Domain` and `Application` stay decoupled from `Infrastructure` and `Api`.

### C. Working Without EF Core, Dapper, or MediatR
- **Pure Asynchronous ADO.NET (`Npgsql`)**:
  - Each repository (`PostgresUserRepository`, `PostgresTaskRepository`) manages `NpgsqlConnection`, `NpgsqlCommand`, and `DbDataReader` explicitly using `async/await`.
  - Every SQL parameter uses explicit `NpgsqlDbType` typing (`Uuid`, `Varchar`, `Date`) to prevent SQL injection and avoid implicit driver type conversions.
  - Row mapping lives in dedicated static methods (`DataReaderMappers.MapToUser`, `DataReaderMappers.MapToTaskItem`)—giving zero reflection overhead and making row-mapping logic directly unit-testable without a live database.
- **Explicit Use-Case Services + `Result<T>` Instead of MediatR & Exceptions**:
  - Without MediatR, constructor-injected interfaces (`IAuthService`, `ITaskService`) keep call stacks transparent and easy to step through during code review.
  - Expected business failures (`VALIDATION_ERROR`, `INVALID_CREDENTIALS`, `EMAIL_ALREADY_EXISTS`, `NOT_FOUND`) return typed `Result<T>` objects rather than throwing exceptions for normal control flow.

### D. Security, Edge Cases & Frontend Decisions
- **Password Storage**: Implemented `Pbkdf2PasswordHasher` using `PBKDF2-SHA256` (`100,000` iterations, `16`-byte cryptographic salt per user) and `CryptographicOperations.FixedTimeEquals` to prevent timing attacks.
- **Cross-User Isolation (`IDOR` Prevention)**: All task queries filter by `WHERE id = @id AND user_id = @user_id`. Requesting, updating, or deleting another user's task UUID returns `404 NOT_FOUND` rather than `403 Forbidden` so valid resource IDs cannot be enumerated.
- **Uniform Error Contract**: Out-of-the-box ASP.NET `JwtBearer` returns empty `401` bodies and `[ApiController]` emits `ValidationProblemDetails`. I customized `JwtBearerEvents` (`OnChallenge` / `OnForbidden`) and `InvalidModelStateResponseFactory` so every `4xx`/`5xx` response returns one consistent `{ code, message, errors }` JSON shape.
- **Modern Angular 21 Frontend**: Built with Standalone Components, Signals (`signal()`, `computed()`), `ChangeDetectionStrategy.OnPush`, functional `HttpInterceptorFn`, responsive CSS, inline SVG assets (ensuring **zero console warnings and zero `404` asset requests**, as requested on Page 3), and a 1-click **"Use Demo Account"** button on `/login` for smooth live demos.

---

## 3. Clean Architecture & Repository Structure

```mermaid
flowchart LR
    UI["Angular 21 SPA\n(Standalone + Signals)"] -->|HTTP JSON + JWT| API["BallastLane.Api\n(Controllers, Auth, Middleware)"]
    API --> APP["BallastLane.Application\n(Services, Validators, DTOs, Ports)"]
    INFRA["BallastLane.Infrastructure\n(Pure Npgsql ADO.NET, PBKDF2, JWT)"] --> APP
    API -.->|DI Registration Only| INFRA
    APP --> DOM["BallastLane.Domain\n(Entities, Enums, Result<T>)"]
    INFRA --> DOM
    INFRA -->|Parameterized SQL| PG[("PostgreSQL\n(users, tasks)")]
```

```text
ballastlane-exercise/
├── backend/
│   ├── BallastLane.sln
│   ├── src/
│   │   ├── BallastLane.Domain/          # Core entities & Result<T> (0 NuGet dependencies)
│   │   ├── BallastLane.Application/     # Business rules, validators, DTOs & ports (depends ONLY on Domain)
│   │   ├── BallastLane.Infrastructure/  # Pure Npgsql ADO.NET repos, static mappers, PBKDF2, JWT, DB seeder
│   │   └── BallastLane.Api/             # ASP.NET Core Web API (:5000), 2 API controllers, CORS, error handling
│   └── tests/
│       └── BallastLane.Tests/           # 50 xUnit tests covering Application, Data Access, and API layers
├── frontend/                            # Angular 21 SPA (:4200), Signals, OnPush, Auth Guard/Interceptor, CRUD UI
├── docs/
│   ├── api-contract.md                  # Upfront v1.0.0 REST contract shared between backend & frontend
│   └── genai-workflow.md                # Extended GenAI engineering notes & retrospective
└── .env.example                         # Local PostgreSQL environment template
```

---

## 4. Generative AI Workflow (Prompt, Output, Validation & Critique)

### How I Combined Software Engineering Discipline with AI Agents
Rather than prompting an LLM to *"generate a fullstack app"* and hoping the output held together, **I led the engineering analysis, architecture, and API contract design first**, and then used AI coding agents (Antigravity) inside strict boundaries to accelerate implementation and end-to-end verification:
1. **Upfront Contract Lock**: I defined every route, payload, status code, database column, and error envelope in [`docs/api-contract.md`](./docs/api-contract.md) first so backend and frontend could be built in parallel without integration drift.
2. **Explicit Coding Guardrails**: I wrote skill constraints ([`.antigravity/skills/clean-code-tdd-dotnet.md`](./.antigravity/skills/clean-code-tdd-dotnet.md) and [`angular-modern.md`](./.antigravity/skills/angular-modern.md)) banning EF Core, Dapper, and MediatR before a single line of C# was generated.

### A. Prompt Used to Generate the Task Management REST API
```text
Implement the Task Management & Auth Web API inside backend/ targeting .NET 10 (net10.0):
- Hard constraints: ZERO Entity Framework Core, ZERO Dapper, ZERO MediatR. Use pure async Npgsql ADO.NET with typed NpgsqlParameter queries and static DbDataReader mapper methods.
- Clean Architecture: 4 projects (Domain, Application, Infrastructure, Api) + xUnit Tests. Application must reference ONLY Domain and enforce all validation rules (title 1..150 trimmed, description <= 1000, status in Todo|InProgress|Done, ISO dueDate YYYY-MM-DD, strict user_id ownership).
- API Layer: Implement SystemAuthUsersController (/api/health, /api/auth/register, /api/auth/login, /api/users/me) and TasksController (/api/tasks/public-stats, /api/tasks CRUD) matching docs/api-contract.md, including custom JwtBearerEvents so 401 responses match the { code, message, errors } JSON envelope.
- TDD: Write xUnit tests covering Application business logic, Infrastructure ADO.NET mappers/repositories, and API HTTP endpoints via WebApplicationFactory.
```

### B. Representative Output Code (`PostgresTaskRepository.cs`)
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

### C. How I Validated, Critiqued & Improved AI Suggestions
- **Architectural Correction (Vertical Slices -> 4-Project Clean Architecture)**: An initial AI draft leaned toward single-project Vertical Slices (`Features/Tasks/...`). Reviewing that against the Ballast Lane rubric (*"Business logic layer should be independent of the data layer and the API"*), I redirected the design into separate `Domain`, `Application`, `Infrastructure`, and `Api` assemblies and enforced it with `CleanArchitectureBoundaryTests`.
- **Correcting Framework Error Edge Cases**: AI-generated controllers often handle happy-path and custom `400` errors while forgetting that ASP.NET's `JwtBearer` middleware emits an empty body on `401 Unauthorized` and invalid JSON triggers default `ValidationProblemDetails`. We explicitly overrode `JwtBearerEvents` and `InvalidModelStateResponseFactory` so client error parsing never breaks.
- **UX & Browser Testability Improvements**: Replaced native `window.confirm()` delete popups (jarring UX and brittle in browser automation) with an inline 2-step `Delete -> Confirm / Cancel` interaction, and replaced external icon/favicon fetches with inline SVGs to guarantee zero browser console warnings.
- **Multi-Layer Verification**:
  1. Static `.csproj` scan confirming zero `EntityFramework`, `Dapper`, or `MediatR` references.
  2. `50` automated `xUnit` tests across Business Logic (`31`), Data Access (`10`), and API HTTP integration (`9`).
  3. Live Playwright browser end-to-end verification across unauthenticated guards, public stats, invalid login `401` handling, demo login, full Task CRUD + status filtering, new user registration isolation, and browser console cleanliness.

*(Additional notes are available in [`docs/genai-workflow.md`](./docs/genai-workflow.md).)*

---

## 5. Seeded Demo Credentials

On startup, `DatabaseInitializer` automatically creates the `users` and `tasks` tables (if missing) and idempotently seeds a demo user with **4 sample tasks** across `Todo`, `InProgress`, and `Done`:

| Field | Value |
| :--- | :--- |
| **Email** | `demo@ballastlane.com` |
| **Password** | `DemoPass123!` |
| **User** | `Alex Rivera (Demo)` |

> On `http://localhost:4200/login`, click **"Use Demo Account"** to populate these credentials in one click.

---

## 6. Local Setup & Running the Application

### Prerequisites
- **.NET SDK `10.0+`** (`dotnet --version`)
- **Node.js `20+` & npm** (`node -v`)
- **PostgreSQL `15+`** running locally (`localhost:5432`)

### 1. Database & `.env` Setup
Create the `ballastlane_tasks` database in PostgreSQL (if not already present):
```sql
CREATE DATABASE ballastlane_tasks;
```
Copy `.env.example` to `.env` in the repository root and set your local PostgreSQL credentials:
```powershell
Copy-Item .env.example .env
```
```ini
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=ballastlane_tasks;Username=postgres;Password=YOUR_PASSWORD
```

### 2. Start the `.NET` Web API (`http://localhost:5000`)
```powershell
dotnet run --project backend/src/BallastLane.Api/BallastLane.Api.csproj
```
- Public health endpoint: `http://localhost:5000/api/health`
- Public stats endpoint: `http://localhost:5000/api/tasks/public-stats`

### 3. Start the Angular Frontend (`http://localhost:4200`)
In a second terminal:
```powershell
cd frontend
npm install
npm start
```
Open **`http://localhost:4200`** in your browser.

---

## 7. Running the 3-Layer Test Suite

### Backend Tests (`50` xUnit tests across Application, Data Access & API)
```powershell
dotnet test backend/BallastLane.sln
```

### Frontend Unit Tests & Production Build
```powershell
cd frontend
npx ng test --watch=false
npm run build
```
