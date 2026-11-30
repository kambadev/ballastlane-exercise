# Ballast Lane — Fullstack Task Management System (`.NET 10` + `Angular 21` + `PostgreSQL`)

A Clean Architecture, Test-Driven fullstack web application built for the **Ballast Lane `.NET` Technical Interview Exercise**.

> **Hard Constraints Honored**: Built with **zero Entity Framework Core, zero Dapper, and zero MediatR**—using pure asynchronous `Npgsql` ADO.NET, explicit Clean Architecture boundaries, stateless JWT authentication, and Angular Standalone Components + Signals.

---

## 1. Informal User Story

> **As Alex (an engineer managing daily deliverables)**, I want to create an account, sign in securely, and create, view, filter, update, and delete my personal tasks—each with a `title`, `description`, `status` (`Todo`, `InProgress`, `Done`), and `due_date`—while visitors can also view live platform readiness and aggregate statistics without signing in, so I can stay on top of deadlines reliably from any device.

---

## 2. Clean Architecture & Project Structure

```mermaid
flowchart LR
    UI["Angular 21 SPA\n(Standalone + Signals)"] -->|HTTP JSON + JWT| API["BallastLane.Api\n(Controllers, Auth, Middleware)"]
    API --> APP["BallastLane.Application\n(Services, Validators, DTOs, Ports)"]
    INFRA["BallastLane.Infrastructure\n(Pure Npgsql ADO.NET, PBKDF2, JWT)"] --> APP
    API -.->|DI Wiring Only| INFRA
    APP --> DOM["BallastLane.Domain\n(Entities, Enums, Result<T>)"]
    INFRA --> DOM
    INFRA -->|Parameterized SQL| PG[("PostgreSQL 18\n(users, tasks)")]
```

### Repository Layout
```text
ballastlane-exercise/
├── backend/
│   ├── BallastLane.sln
│   ├── src/
│   │   ├── BallastLane.Domain/          # Entities (User, TaskItem), Result<T>, Error (0 NuGet deps)
│   │   ├── BallastLane.Application/     # Business logic, validators, DTOs, interfaces (depends ONLY on Domain)
│   │   ├── BallastLane.Infrastructure/  # Pure Npgsql ADO.NET repos, static DbDataReader mappers, PBKDF2, JWT, DB seeder
│   │   └── BallastLane.Api/             # ASP.NET Core Web API (:5000), 2 API controllers, CORS, error envelope
│   └── tests/
│       └── BallastLane.Tests/           # 50 xUnit tests across Application, Infrastructure (Data), and API layers
├── frontend/                            # Angular 21 SPA (:4200), Signals, OnPush, Auth Guard/Interceptor, Responsive UI
├── docs/
│   ├── api-contract.md                  # Shared v1.0.0 REST contract (DTOs, schemas, status codes, error shape)
│   └── genai-workflow.md                # Page 2 GenAI prompt engineering, sample code, validation & edge-case writeup
├── .antigravity/                        # Multi-agent Software Factory definitions & coding skills
├── AGENTS.md                            # Contract-first orchestration & QA protocol
├── backlog.md                           # Sprint board & QA verification sign-off
└── .env.example                         # Environment configuration template
```

### Key Architectural Decisions
- **Compile-Time & Tested Layer Independence**: `BallastLane.Application` contains all business rules and input validation while referencing **only** `BallastLane.Domain` (continuously enforced by `CleanArchitectureBoundaryTests.cs`).
- **Pure ADO.NET Without Reflection**: `PostgresUserRepository` and `PostgresTaskRepository` use explicit `NpgsqlConnection`, typed `NpgsqlParameter` queries, and static `DataReaderMappers` methods—avoiding EF Core and Dapper while staying fast and deterministic.
- **Result Pattern Over Exceptions**: Expected domain outcomes (`VALIDATION_ERROR`, `INVALID_CREDENTIALS`, `EMAIL_ALREADY_EXISTS`, `NOT_FOUND`, `UNAUTHORIZED`) flow through `Result<T>` and map uniformly to a single JSON error envelope (`{ code, message, errors }`).
- **Two Distinct API Groups + Public & Protected Endpoints**:
  1. **System, Auth & Users (`SystemAuthUsersController`)**:
     - `GET /api/health` (`[AllowAnonymous]`)
     - `POST /api/auth/register` (`[AllowAnonymous]`)
     - `POST /api/auth/login` (`[AllowAnonymous]`)
     - `GET /api/users/me` (`[Authorize]`)
  2. **Tasks (`TasksController`)**:
     - `GET /api/tasks/public-stats` (`[AllowAnonymous]`)
     - `GET /api/tasks?status=Todo|InProgress|Done` (`[Authorize]`)
     - `GET /api/tasks/{id}` (`[Authorize]`)
     - `POST /api/tasks` (`[Authorize]`)
     - `PUT /api/tasks/{id}` (`[Authorize]`)
     - `DELETE /api/tasks/{id}` (`[Authorize]`)

---

## 3. Seeded Demo Credentials & Sample Data

On startup, `DatabaseInitializer` automatically creates the `users` and `tasks` tables (if absent) and idempotently seeds a ready-to-demo account with **4 realistic tasks** spanning `Todo`, `InProgress`, and `Done`:

| Field | Value |
| :--- | :--- |
| **Demo Email** | `demo@ballastlane.com` |
| **Demo Password** | `DemoPass123!` |
| **Full Name** | `Alex Rivera (Demo)` |

> **Tip**: On the `/login` screen, click **"Use Demo Account"** to auto-fill these credentials with one click.

---

## 4. Prerequisites & Local Setup

### Prerequisites
- **.NET SDK `10.0+`** (`dotnet --version`)
- **Node.js `20+` / `24+` & npm** (`node -v`)
- **PostgreSQL `15+` / `18`** running locally on `localhost:5432`

### Step 1: Configure `.env` & PostgreSQL Database
1. Create an empty database named `ballastlane_tasks` in PostgreSQL (if not already created):
   ```sql
   CREATE DATABASE ballastlane_tasks;
   ```
2. Copy `.env.example` to `.env` in the repository root and set your local PostgreSQL credentials:
   ```powershell
   Copy-Item .env.example .env
   ```
   ```ini
   ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=ballastlane_tasks;Username=postgres;Password=YOUR_PASSWORD
   ```
   *(The API automatically discovers `.env` at startup or reads `ConnectionStrings__DefaultConnection` from environment variables.)*

### Step 2: Run the Backend API (`http://localhost:5000`)
```powershell
dotnet run --project backend/src/BallastLane.Api/BallastLane.Api.csproj
```
- Health check: `http://localhost:5000/api/health`
- Public stats: `http://localhost:5000/api/tasks/public-stats`

### Step 3: Run the Angular Frontend (`http://localhost:4200`)
Open a second terminal:
```powershell
cd frontend
npm install
npm start
```
Open **`http://localhost:4200`** in your browser.

---

## 5. Running Automated Tests & Production Builds

### Backend 3-Layer TDD Suite (`50` xUnit Tests)
Covers **Application Business Logic** (`31` tests), **Infrastructure / Pure ADO.NET Data Layer** (`10` tests), and **API HTTP Endpoints** (`9` tests):
```powershell
dotnet test backend/BallastLane.sln
```

### Frontend Unit Tests & Production Bundle
```powershell
cd frontend
npx ng test --watch=false
npm run build
```

---

## 6. Generative AI Exercise Write-Up

See **[docs/genai-workflow.md](./docs/genai-workflow.md)** for the full breakdown requested on Page 2 of the exercise:
- Exact prompt & multi-agent contract-first setup used to generate the Task Management API,
- Representative pure ADO.NET and controller code samples,
- Multi-layer validation strategy (`xUnit` + `WebApplicationFactory` + Playwright MCP E2E),
- Refinements, security hardening, and edge-case handling (`PBKDF2`, `IDOR` protection, parameterized SQL, and consistent `401`/`400` error envelopes).
