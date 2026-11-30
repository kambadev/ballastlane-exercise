# Shared API Contract (`v1.0.0`)

> **Immutable Contract Rule**: `backend-dev` and `frontend-dev` MUST match every URL path, HTTP method, JSON property name (`camelCase`), status code, and error envelope defined below. Escalate any proposed change to the Orchestrator.

---

## 1. Environment, CORS & Conventions
- **Backend Base URL**: `http://localhost:5000/api`
- **Frontend Origin (CORS Allowed)**: `http://localhost:4200`
- **Content-Type**: `application/json; charset=utf-8`
- **JSON Naming**: `camelCase` for all request and response fields
- **IDs**: UUID v4 strings (`"3fa85f64-5717-4562-b3fc-2c963f66afa6"`)
- **Dates / Timestamps**:
  - `dueDate`: ISO-8601 date string `"YYYY-MM-DD"` (e.g., `"2026-12-05"`)
  - `*AtUtc`: ISO-8601 UTC timestamp string (e.g., `"2026-11-30T19:00:00Z"`)

### Seeded Demo Credentials
- **Email**: `demo@ballastlane.com`
- **Password**: `DemoPass123!`
- **Full Name**: `Alex Rivera (Demo)`

---

## 2. Authentication & Authorization
- **Mechanism**: Stateless JWT Bearer token.
- **Request Header** (for `[Authorize]` endpoints):
  ```http
  Authorization: Bearer <jwt_token>
  ```
- **Missing / Invalid / Expired Token**: Returns `401 Unauthorized`.

---

## 3. Standard Error Envelope (`400`, `401`, `404`, `409`, `500`)
All error responses MUST return JSON matching this shape (compatible with RFC 7807 / structured errors):

```json
{
  "code": "VALIDATION_ERROR",
  "message": "One or more validation errors occurred.",
  "errors": {
    "title": ["Title is required and must not exceed 150 characters."],
    "status": ["Status must be one of: Todo, InProgress, Done."]
  }
}
```
- `code`: Machine-readable string (`VALIDATION_ERROR`, `INVALID_CREDENTIALS`, `EMAIL_ALREADY_EXISTS`, `NOT_FOUND`, `UNAUTHORIZED`, `INTERNAL_ERROR`).
- `message`: Top-level human-readable message safe to display in an error banner.
- `errors`: Optional field-to-messages map (present on `400` validation errors; omitted or `{}` otherwise).

---

## 4. Database Schema & Domain Model

### Table: `users`
| Column | Type | Constraints |
| :--- | :--- | :--- |
| `id` | `UUID` | `PRIMARY KEY` |
| `full_name` | `VARCHAR(100)` | `NOT NULL` |
| `email` | `VARCHAR(255)` | `NOT NULL UNIQUE` (stored lowercase/trimmed) |
| `password_hash` | `VARCHAR(512)` | `NOT NULL` (PBKDF2-SHA256 with per-user salt) |
| `created_at_utc` | `TIMESTAMPTZ` | `NOT NULL DEFAULT NOW()` |

### Table: `tasks`
| Column | Type | Constraints |
| :--- | :--- | :--- |
| `id` | `UUID` | `PRIMARY KEY` |
| `user_id` | `UUID` | `NOT NULL REFERENCES users(id) ON DELETE CASCADE` |
| `title` | `VARCHAR(150)` | `NOT NULL` |
| `description` | `VARCHAR(1000)` | `NOT NULL DEFAULT ''` |
| `status` | `VARCHAR(20)` | `NOT NULL` (`Todo`, `InProgress`, `Done`) |
| `due_date` | `DATE` | `NOT NULL` |
| `created_at_utc` | `TIMESTAMPTZ` | `NOT NULL DEFAULT NOW()` |
| `updated_at_utc` | `TIMESTAMPTZ` | `NOT NULL DEFAULT NOW()` |

### Shared DTOs

#### `UserDto`
```json
{
  "id": "b6d9a2e0-1c4f-4d8a-9b2c-111111111111",
  "fullName": "Alex Rivera (Demo)",
  "email": "demo@ballastlane.com",
  "createdAtUtc": "2026-11-30T19:00:00Z"
}
```

#### `AuthResponseDto`
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAtUtc": "2026-12-01T19:00:00Z",
  "user": {
    "id": "b6d9a2e0-1c4f-4d8a-9b2c-111111111111",
    "fullName": "Alex Rivera (Demo)",
    "email": "demo@ballastlane.com",
    "createdAtUtc": "2026-11-30T19:00:00Z"
  }
}
```

#### `TaskItemDto`
```json
{
  "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "userId": "b6d9a2e0-1c4f-4d8a-9b2c-111111111111",
  "title": "Prepare architecture walkthrough",
  "description": "Highlight Clean Architecture boundaries and pure ADO.NET repositories.",
  "status": "InProgress",
  "dueDate": "2026-12-05",
  "createdAtUtc": "2026-11-30T19:00:00Z",
  "updatedAtUtc": "2026-11-30T19:00:00Z"
}
```

---

## 5. API Group 1: System, Auth & Users (`/api/health`, `/api/auth`, `/api/users`)

### 5.1 `GET /api/health`
- **Access**: `[AllowAnonymous]`
- **Response `200 OK`**:
```json
{
  "status": "ok",
  "database": "connected",
  "timestampUtc": "2026-11-30T19:00:00Z"
}
```

### 5.2 `POST /api/auth/register`
- **Access**: `[AllowAnonymous]`
- **Request Body**:
```json
{
  "fullName": "Jordan Lee",
  "email": "jordan@example.com",
  "password": "StrongPass123!"
}
```
- **Validation Rules**:
  - `fullName`: required, trimmed length `2..100`.
  - `email`: required, valid email format, length `<= 255` (case-insensitive uniqueness).
  - `password`: required, length `8..128`.
- **Responses**:
  - `201 Created`: `AuthResponseDto`
  - `400 Bad Request`: `VALIDATION_ERROR`
  - `409 Conflict`: `EMAIL_ALREADY_EXISTS`

### 5.3 `POST /api/auth/login`
- **Access**: `[AllowAnonymous]`
- **Request Body**:
```json
{
  "email": "demo@ballastlane.com",
  "password": "DemoPass123!"
}
```
- **Responses**:
  - `200 OK`: `AuthResponseDto`
  - `400 Bad Request`: `VALIDATION_ERROR` (if email/password blank)
  - `401 Unauthorized`: `INVALID_CREDENTIALS`

### 5.4 `GET /api/users/me`
- **Access**: `[Authorize]`
- **Responses**:
  - `200 OK`: `UserDto`
  - `401 Unauthorized`: `UNAUTHORIZED`

---

## 6. API Group 2: Tasks (`/api/tasks`)

### 6.1 `GET /api/tasks/public-stats`
Public (non-authorized) endpoint exposing aggregate platform stats without leaking user data.
- **Access**: `[AllowAnonymous]`
- **Response `200 OK`**:
```json
{
  "totalUsers": 1,
  "totalTasks": 3,
  "completedTasks": 1,
  "serverTimeUtc": "2026-11-30T19:00:00Z"
}
```

### 6.2 `GET /api/tasks`
Returns all tasks belonging to the authenticated user, ordered by `dueDate ASC`, then `createdAtUtc DESC`.
- **Access**: `[Authorize]`
- **Query Parameters**:
  - `status` *(optional)*: `"Todo"` | `"InProgress"` | `"Done"`. If omitted, returns all tasks for the user. If invalid value passed, returns `400 Bad Request`.
- **Responses**:
  - `200 OK`: `TaskItemDto[]`
  - `400 Bad Request`: `VALIDATION_ERROR`
  - `401 Unauthorized`: `UNAUTHORIZED`

### 6.3 `GET /api/tasks/{id}`
- **Access**: `[Authorize]`
- **Responses**:
  - `200 OK`: `TaskItemDto`
  - `401 Unauthorized`: `UNAUTHORIZED`
  - `404 Not Found`: `NOT_FOUND` (if task does not exist or belongs to a different user)

### 6.4 `POST /api/tasks`
- **Access**: `[Authorize]`
- **Request Body**:
```json
{
  "title": "Write unit tests for TaskService",
  "description": "Cover validation rules and ownership checks.",
  "status": "Todo",
  "dueDate": "2026-12-07"
}
```
- **Validation Rules**:
  - `title`: required, trimmed length `1..150`.
  - `description`: optional (null treated as `""`), length `<= 1000`.
  - `status`: required, exact match `"Todo"` | `"InProgress"` | `"Done"`.
  - `dueDate`: required, valid `"YYYY-MM-DD"` date.
- **Responses**:
  - `201 Created`: `TaskItemDto` (with `Location: /api/tasks/{id}` header)
  - `400 Bad Request`: `VALIDATION_ERROR`
  - `401 Unauthorized`: `UNAUTHORIZED`

### 6.5 `PUT /api/tasks/{id}`
Full update of a task owned by the authenticated user.
- **Access**: `[Authorize]`
- **Request Body**:
```json
{
  "title": "Write unit tests for TaskService",
  "description": "All 3 layers covered and green.",
  "status": "Done",
  "dueDate": "2026-12-07"
}
```
- **Validation Rules**: Same as `POST /api/tasks`.
- **Responses**:
  - `200 OK`: `TaskItemDto`
  - `400 Bad Request`: `VALIDATION_ERROR`
  - `401 Unauthorized`: `UNAUTHORIZED`
  - `404 Not Found`: `NOT_FOUND` (if missing or owned by another user)

### 6.6 `DELETE /api/tasks/{id}`
Deletes a task owned by the authenticated user.
- **Access**: `[Authorize]`
- **Responses**:
  - `204 No Content`: *(empty body)*
  - `401 Unauthorized`: `UNAUTHORIZED`
  - `404 Not Found`: `NOT_FOUND` (if missing or owned by another user)
