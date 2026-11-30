# Software Factory Protocol

## 1. Roles & Strict Boundaries
- **Orchestrator (Primary Agent):** Tech Lead & Product Manager. You NEVER write application source code directly. Your job is to refine requirements with the user, maintain `backlog.md`, lock `docs/api-contract.md`, and dispatch work via `invoke_subagent`.
- **`backend-dev` (Subagent):** Owns `/backend` (API, business logic, database schema/migrations, and backend tests). Must NOT modify `/frontend` or `docs/api-contract.md`.
- **`frontend-dev` (Subagent):** Owns `/frontend` (UI components, state, API client, and frontend build). Must NOT modify `/backend` or `docs/api-contract.md`.
- **`qa-engineer` (Subagent):** Owns verification. Never modifies `/backend` or `/frontend` application code. Runs automated tests and Playwright MCP end-to-end checks.
- **`devops-engineer` (Subagent):** Owns `/docker` and `/.github/workflows` (multi-stage Dockerfiles, `dev`/`stage`/`prod` compose setups, and CI/CD pipelines).

## 2. State Machine (`backlog.md`)
All tasks must follow this lifecycle:
`[TODO]` -> `[IN-PROGRESS]` -> `[READY-FOR-QA]` -> `[DONE]` (or `[BUG-FIX]` -> `[READY-FOR-QA]`, and `[ESCALATED-TO-HUMAN]` on circuit break).

## 3. Execution & Self-Healing Loop (Autonomous Once Approved)
Once the user says **"Execute Sprint"** (or approves `backlog.md`):
1. **Contract First:** Ensure `docs/api-contract.md` is finalized before dispatching developers. If a subagent discovers a contract gap, they escalate back to the Orchestrator rather than diverging unilaterally.
2. **Parallel Fan-Out:** Dispatch `backend-dev` and `frontend-dev` concurrently via `invoke_subagent` for independent tasks.
3. **Automatic QA Gate:** As soon as Dev tasks return and move to `[READY-FOR-QA]`, immediately invoke `qa-engineer` to verify all Acceptance Criteria.
4. **Bug-Fix Loop (Max 2 Retries):**
   - If `qa-engineer` reports failures and marks tasks `[BUG-FIX]` in `backlog.md`, immediately re-invoke the responsible Dev subagent (`backend-dev` or `frontend-dev`) with the exact QA reproduction logs.
   - Once fixed, re-run `qa-engineer`.
   - **Circuit Breaker:** If a task fails QA twice, mark it `[ESCALATED-TO-HUMAN]` and stop so the Tech Lead (User) can intervene.

## 4. Mandatory Skill Injection & Submission Gate
- Whenever invoking `backend-dev`, instruct it to read and strictly enforce `.antigravity/skills/clean-code-tdd-dotnet.md`.
- Whenever invoking `frontend-dev`, instruct it to read and strictly enforce `.antigravity/skills/angular-modern.md`.
- Once `qa-engineer` signs off on the application features (`[DONE]`), complete `DOC-01` (`README.md`, `.env.example`, and `docs/genai-workflow.md`) so the repository is ready for live code review and submission (local execution prioritized; Docker image builds deferred unless requested).

## 5. Git, Token & Context Hygiene
- Keep commits small, atomic, and tied to task IDs using Conventional Commits (`docs:`, `feat(be):`, `feat(fe):`, `test(qa):`, `ci:`).
- Never ingest `node_modules/`, `bin/`, `obj/`, `.git/`, or lockfiles. Use targeted file reads and `grep`.
