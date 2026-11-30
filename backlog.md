# Product Backlog — Ballast Lane Task Management System

## Informal User Story (Presentation Anchor)
> **As Alex (an engineer managing daily deliverables)**, I want to create an account, sign in securely, and create, view, filter, update, and delete my personal tasks—each with a `title`, `description`, `status` (`Todo`, `InProgress`, `Done`), and `due_date`—while visitors can also view public platform readiness/stats without signing in, so I can track deadlines reliably from any device.

## Tech Stack & Local Environment
- **Backend:** `.NET 10` (`net10.0`) ASP.NET Core Web API — 4-project Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) + `Tests` (`xUnit`). Base URL: `http://localhost:5000`
- **Frontend:** `Angular 21` (Standalone Components, Signals, `OnPush`, Responsive UI). Dev URL: `http://localhost:4200`
- **Database:** Local `PostgreSQL 18` (`localhost:5432`, database `ballastlane_tasks`, configured via root `.env` `ConnectionStrings__DefaultConnection`) using pure `Npgsql` ADO.NET (**No EF Core, No Dapper, No MediatR**).
- **Seeded Demo Account:** `demo@ballastlane.com` / `DemoPass123!` (seeded automatically with 4 sample tasks on API startup).

---

## Sprint Backlog

| ID | Owner | Status | User Story / Task | Acceptance Criteria |
| :--- | :--- | :--- | :--- | :--- |
| `BE-01` | `backend-dev` | `[DONE]` | **Clean Architecture Scaffold, DB Bootstrap & Public APIs** | 1. 4-project `.sln` (`BallastLane.Domain`, `BallastLane.Application`, `BallastLane.Infrastructure`, `BallastLane.Api`) + `BallastLane.Tests`; `Application` has zero dependency on `Infrastructure` or `Api`.<br>2. API loads `ConnectionStrings__DefaultConnection` from environment / root `.env` fallback.<br>3. Startup SQL initializer creates `users` and `tasks` tables if missing and idempotently seeds `demo@ballastlane.com` (`DemoPass123!`) with >=3 sample tasks.<br>4. Non-authorized `[AllowAnonymous]` endpoints `GET /api/health` and `GET /api/tasks/public-stats` return `200 OK` matching `docs/api-contract.md`.<br>5. CORS enabled for `http://localhost:4200`. |
| `BE-02` | `backend-dev` | `[DONE]` | **Auth & Users API (`/api/auth`, `/api/users`)** | 1. Pure ADO.NET `PostgresUserRepository` with parameterized queries.<br>2. `POST /api/auth/register` (`201` / `400` / `409`) hashes passwords securely (PBKDF2) and returns JWT + user profile.<br>3. `POST /api/auth/login` (`200` / `400` / `401`) verifies credentials and returns JWT + user profile.<br>4. Authorized `[Authorize]` endpoint `GET /api/users/me` returns `200 OK` for valid JWT and `401` when missing/invalid. |
| `BE-03` | `backend-dev` | `[DONE]` | **Tasks CRUD API (`/api/tasks`) & 3-Layer TDD Suite** | 1. Pure ADO.NET `PostgresTaskRepository` supporting `GET /api/tasks` (optional `?status=` filter), `GET /api/tasks/{id}`, `POST /api/tasks`, `PUT /api/tasks/{id}`, `DELETE /api/tasks/{id}` (`[Authorize]`).<br>2. Business rules in `Application`: `title` required (1–150 chars), `description` optional (<=1000 chars), `status` in `Todo \| InProgress \| Done`, `dueDate` required ISO date; users can only access/modify their own tasks (`404` otherwise).<br>3. `dotnet test` passes unit tests across **all 3 layers**: Data Access layer, Application Business Logic layer, and API endpoints. |
| `FE-01` | `frontend-dev` | `[DONE]` | **Angular Shell, Public Banner & Auth Flow** | 1. Standalone Angular app on port `4200` reading `environment.apiBaseUrl` (`http://localhost:5000/api`).<br>2. Displays live public stats/health banner (`GET /api/tasks/public-stats`) accessible without login.<br>3. `/login` and `/register` views with validation messages, a 1-click **"Use Demo Account"** helper (`demo@ballastlane.com` / `DemoPass123!`), JWT `HttpInterceptor`, route guard, and logout.<br>4. Deterministic `data-testid` attributes on all inputs/buttons. |
| `FE-02` | `frontend-dev` | `[DONE]` | **Responsive Task Management Dashboard (`/tasks`)** | 1. Responsive dashboard showing task counts by status, status filter tabs (`All`, `Todo`, `InProgress`, `Done`), and task list/cards.<br>2. Full CRUD UI: create task form/modal, edit task (`title`, `description`, `status`, `dueDate`), quick status change, and delete action.<br>3. Explicit loading, empty, and API error states; `ng build --configuration=production` succeeds with **zero browser console errors or warnings**. |
| `QA-01` | `qa-engineer` | `[DONE]` | **End-to-End & Contract Verification** | 1. Runs `dotnet test` and verifies 100% pass.<br>2. Verifies via Playwright MCP: public stats banner (logged out), demo login, new user registration, create/filter/update/delete task, form validation errors, unauthorized route redirect, and **zero console errors/warnings**. |
| `DOC-01` | `Orchestrator` | `[DONE]` | **Submission `README.md`, `.env.example` & GenAI Walkthrough** | 1. Root `README.md` documenting Informal User Story, Clean Architecture diagram & design rationale, local setup instructions (`.NET 10`, `PostgreSQL`, `Angular`), test commands, and seeded demo credentials (`demo@ballastlane.com` / `DemoPass123!`).<br>2. `.env.example` with safe placeholder variables.<br>3. `docs/genai-workflow.md` addressing Page 2 of the exercise (prompt engineering, sample generated code, validation, refinements, and edge-case/auth handling). |

---

## QA Sign-Off Summary (`QA-01`)
- **Backend Automated Suite**: `50/50` passing (`31` Application Business Logic + `10` Infrastructure/ADO.NET Data Access + `9` API HTTP integration tests); `0` prohibited ORM/Mediator packages.
- **Frontend Automated Suite & Build**: `5/5` Vitest unit tests passing; `ng build --configuration=production` succeeded (`0` errors, `0` warnings).
- **Playwright MCP Live E2E**: Verified unauthenticated `/tasks` guard redirect, logged-out `public-stats` banner, validation + `401` invalid-credential banner, 1-click demo login (`Alex Rivera (Demo)`), full Task CRUD + `?status=` filter tabs + inline status update + 2-step inline delete, logout, new user registration auto-login + cross-user task isolation, and `0` browser console warnings/errors.
