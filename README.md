# Employee Management API

ASP.NET Core 10 Web API for employee and department management, with JWT authentication,
role-based access control, EF Core persistence and an automated test suite.

Built as a portfolio project to demonstrate production-shaped C#/.NET backend engineering:
layered architecture, dependency injection, async data access, validation, centralised error
handling and tests that run in CI.

A React + TypeScript frontend in `frontend/` consumes the API — see
[Screenshots](#screenshots) and [Frontend](#frontend).

## Architecture

A four-project layered solution. Dependencies point inwards only: the API knows Infrastructure,
Infrastructure knows Application, Application knows Domain, and Domain knows nothing.

```
src/
  EmployeeManagement.Domain          entities, enums, domain exceptions (no dependencies)
  EmployeeManagement.Application     DTOs, interfaces, service layer, business rules
  EmployeeManagement.Infrastructure  EF Core, repositories, BCrypt, JWT, DI composition
  EmployeeManagement.Api             controllers, middleware, Swagger, start-up
tests/
  EmployeeManagement.Tests           xUnit unit + integration tests
```

Why this shape: business rules sit in `Application` with no EF Core types in sight, so they can
be unit-tested against mocks in milliseconds. Swapping SQL Server for SQLite is an
`Infrastructure` change and nothing else recompiles.

### Key decisions

| Decision | Reason |
|---|---|
| Repository + Unit of Work over `DbContext` | Services depend on an interface, so unit tests need no database. One `SaveChangesAsync` per operation keeps a multi-step change atomic. |
| DTOs at the boundary | Entities never reach the wire. A caller cannot set `Id` or `PasswordHash` by posting extra JSON fields. |
| Exception middleware | One place maps a domain exception to a status code and RFC 7807 problem JSON. Internal errors return a trace id, never a stack trace. |
| BCrypt, work factor 12 | Slow by design and salted per hash, unlike a plain SHA. |
| `ClockSkew = TimeSpan.Zero` | The default grants five extra minutes after a token expires. |
| Start-up key validation | No key is committed. Development generates an ephemeral one; any other environment refuses to start without one, instead of failing on the first login. |
| Provider chosen by configuration | SQL Server in production, SQLite locally, so the project runs on a machine with no SQL Server installed. |
| `DeleteBehavior.Restrict` on employees | Deleting a department must never cascade into deleting people. |

## Running it

Requires the .NET 10 SDK.

```bash
dotnet restore
dotnet run --project src/EmployeeManagement.Api
```

Swagger UI: `http://localhost:5199/swagger`. Health probe: `GET /health`.

Migrations are applied at start-up. **No secret is committed to this repository.** In Development
the API generates an ephemeral JWT signing key per run and a random seed-admin password, printing
the credentials once to the console:

```
[dev] No Jwt:SigningKey configured - generated an ephemeral one for this run.
[dev] Seeded admin: admin@employeemanagement.local / Dev-xxxxxxxxxxxxxxxx!
```

Tokens stop working when the process restarts, which is correct for a throwaway key. To keep a
stable key and admin password locally, use user-secrets rather than editing the JSON:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<32+ character value>"
dotnet user-secrets set "Seed:AdminPassword" "<your password>"
```

Outside Development a missing or short signing key stops the process at start-up, rather than
failing with a 500 on the first login.

### SQL Server instead of SQLite

```json
{ "Database": { "Provider": "SqlServer" } }
```

Supply the connection string and signing key outside source control:

```bash
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=...;Database=EmployeeManagement;..."
dotnet user-secrets set "Jwt:SigningKey" "<32+ character value>"
```

### Docker

```bash
docker build -f src/EmployeeManagement.Api/Dockerfile -t employee-management-api .
docker run -p 8080:8080 -e Jwt__SigningKey="<32+ character value>" employee-management-api
```

## API

| Method | Route | Roles | Notes |
|---|---|---|---|
| POST | `/api/auth/register` | anonymous | Returns a JWT |
| POST | `/api/auth/login` | anonymous | 401 on bad credentials |
| GET | `/api/employees` | any authenticated | Search, filter, sort, page |
| GET | `/api/employees/{id}` | any authenticated | 404 when missing |
| POST | `/api/employees` | Manager, Admin | 409 on duplicate email |
| PUT | `/api/employees/{id}` | Manager, Admin | |
| DELETE | `/api/employees/{id}` | Admin | |
| GET | `/api/departments` | any authenticated | Includes employee counts |
| POST | `/api/departments` | Admin | 409 on duplicate code |
| DELETE | `/api/departments/{id}` | Admin | 400 while employees remain |

`GET /api/employees` accepts `search`, `departmentId`, `status`, `sortBy`, `sortDescending`,
`page` and `pageSize`. `pageSize` is clamped to 100 so no caller can request an unbounded page.

## Tests

```bash
dotnet test
```

45 tests: service-level unit tests with Moq, plus integration tests that host the real API via
`WebApplicationFactory` against an in-memory SQLite database — real routing, real middleware,
real EF Core, only the database swapped. Coverage includes positive paths, negative paths,
boundary values (hire date, page size), role-based access control and the login enumeration guard.

## Screenshots

The React frontend, running against this API with seeded data.

| Dashboard | Employees |
| --- | --- |
| ![Dashboard](docs/screenshots/01-dashboard.png) | ![Employees](docs/screenshots/02-employees.png) |

| Departments | Add department |
| --- | --- |
| ![Departments](docs/screenshots/03-departments.png) | ![Add department](docs/screenshots/04-add-department.png) |

A rejected business rule, showing the API's own message and its trace id, and the same employee
list seen by a Manager — who may add and edit but not delete, matching the API's `[Authorize]`
attributes:

| Rule violation surfaced | Manager role |
| --- | --- |
| ![Rule violation](docs/screenshots/05-rule-violation.png) | ![Manager role](docs/screenshots/06-manager-role.png) |

## Frontend

A React single-page app in `frontend/`, talking to this API over the same JSON contract.

- **React 19 + TypeScript + Vite.** `npm run build` typechecks and bundles.
- **React Router 7** for routing, with a `RequireAuth` guard that redirects anonymous users to
  the sign-in page and remembers where they were going.
- **TanStack Query** for server state: caching, request de-duplication, and invalidation after
  a write so lists refresh without a manual reload.
- **One fetch wrapper** (`src/api/client.ts`) attaches the bearer token, parses RFC 7807 problem
  responses into a typed `ApiError`, and raises an app-wide event on 401 so an expired token
  signs the user out rather than leaving a dead page.
- **Role-aware UI.** Controls the API would reject are not rendered: departments are read-only
  below Admin, and Delete is Admin-only. This is a convenience, not a security boundary — the
  API authorises every request regardless.
- **Vite dev proxy** forwards `/api` to this service, so the browser sees one origin and the
  API needs no CORS configuration.

### Running the frontend

Start the API first, then:

```bash
cd frontend
npm install
npm run dev
```

It serves on <http://localhost:5173> and proxies `/api` to `http://localhost:5073`. Point it
elsewhere with `VITE_API_TARGET`.

Sign in with the admin credentials the API prints on first run in Development. Other accounts
are created through `POST /api/auth/register`, which is Admin-only.

### Token storage

The JWT is kept in `sessionStorage`, so it dies with the tab. Both `sessionStorage` and
`localStorage` are readable by injected script, so neither defends against XSS; this is the
narrower of the two. An httpOnly cookie would be the real fix and is not implemented here.

## Verified behaviour

Checked against a running instance, not only by unit tests:

- `GET /health` → 200
- `POST /api/auth/login` with the seeded admin → JWT, role `Admin`
- `POST /api/employees` → 201 with the department resolved
- duplicate email → 409
- request without a bearer token → 401
- `DELETE` of a department that still has employees → 400
- `/swagger/v1/swagger.json` → 200, all routes documented

Through the React frontend, against the same running instance:

- sign in as Admin → dashboard renders live headcount and recent hires
- create a department through the dialog → list refreshes from 4 to 5 without a reload
- delete a department that still has employees → the API's message and trace id are shown, and
  nothing is deleted
- sign in as Manager → department write controls and the employee Delete button are absent,
  matching the API's role attributes
- sign out → redirected to the sign-in page and the token is cleared

## Limitations

- Refresh tokens are not implemented; the access token is the whole session.
- Verified against SQLite. The SQL Server path is configured and the migration targets it, but
  it has not been run against a live SQL Server instance.
- No rate limiting on the login endpoint yet.
- The frontend has no automated tests; it was verified by driving the running app.
- CI builds and tests the .NET solution only — the frontend build is not yet a CI step.

