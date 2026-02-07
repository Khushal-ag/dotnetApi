# LMS API

A production-style ASP.NET Core Web API built with **Clean Architecture**, featuring JWT authentication, SQL Server with Entity Framework Core, and a simple Learning Management System domain (Users, Courses, Enrollments).

**New to .NET or this codebase?** See **[LEARNING.md](./LEARNING.md)** for a full explanation of .NET concepts, this project’s structure, request flow, and how to learn each part in detail.

## Architecture

The solution is split into four layers under `/src`:

| Layer | Project | Responsibility |
|-------|---------|----------------|
| **Api** | `LmsApi.Api` | HTTP entry point: controllers, middleware, filters, and **Extensions** (Swagger, rate limiter, database startup, root route). No business logic. |
| **Application** | `LmsApi.Application` | Business logic: services, DTOs, interfaces for services and repositories, FluentValidation. |
| **Domain** | `LmsApi.Domain` | Entities only (pure domain models). No dependencies on other layers. |
| **Infrastructure** | `LmsApi.Infrastructure` | EF Core, SQL Server, DbContext, repository implementations, JWT token service, password hashing (BCrypt). |

Dependencies flow inward: **Api** → Application + Infrastructure → **Application** → Domain, **Infrastructure** → Application + Domain. Domain has no project references.

## Request Flow

1. **HTTP request** hits a controller in Api.
2. **Validation** runs via `ValidationFilter` (FluentValidation + model state) before the action.
3. **Controller** calls an application service (e.g. `IUserService`, `IAuthService`).
4. **Application service** implements business rules and uses repositories and shared services (e.g. `ITokenService`, `IPasswordHasher`).
5. **Repositories** (in Infrastructure) use `ApplicationDbContext` to read/write data.
6. **Response** is returned as DTOs; any unhandled exception is turned into a JSON problem details response by `ExceptionHandlingMiddleware`.

## How to Run the Project

### Prerequisites

- .NET 10 SDK (or latest LTS you target)
- SQL Server (local instance, LocalDB, or Docker)
- Optional: `dotnet-ef` global tool for migrations: `dotnet tool install --global dotnet-ef`

### Quick start (Make)

From the repo root:

```bash
make db-only   # Start SQL Server in Docker (once)
make migrate   # Apply migrations (once; requires dotnet-ef)
make run       # Run API on http://localhost:8000 with hot reload
```

- **`make db-only`** starts only SQL Server via docker-compose (port 1433). Stop with `make db-only-stop`.
- **Alternative:** `make db` starts a standalone SQL Server container; stop with `make db-stop`.
- **`make run`** runs the API with hot reload. `appsettings.Development.json` uses `localhost,1433` so the API connects to the container.

### 1. Connection string

Edit `src/Api/appsettings.json` (or `appsettings.Development.json`) and set your SQL Server connection string.

- **Windows (LocalDB):**  
  `Server=(localdb)\\mssqllocaldb;Database=LmsApiDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true`

- **macOS/Linux (Docker, use with `make db` or `make db-only`):**  
  `Server=localhost,1433;Database=LmsApiDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=true;MultipleActiveResultSets=true`

### 2. JWT settings

In `appsettings.json`, the `Jwt` section is used for access and refresh tokens. Ensure `Secret` is at least 32 characters and change it in production:

```json
"Jwt": {
  "Secret": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
  "Issuer": "LmsApi",
  "Audience": "LmsApi",
  "AccessTokenExpirationMinutes": 15,
  "RefreshTokenExpirationDays": 7
}
```

### 3. Run the API

From the repo root: `make run`. Or open `LmsApi.slnx` in Visual Studio / Rider, set `LmsApi.Api` as startup project, and run (F5).

- **API base:** `http://localhost:8000`
- **Versioned base:** `http://localhost:8000/api/v1` (see [API versioning](#api-versioning)).
- **GET /** — API route list (JSON doc of all endpoints).
- **GET /health** — Health check (SQL Server connectivity). See [Health checks](#health-checks).
- **Swagger UI:** `http://localhost:8000/swagger` (when running in Development).

## How to Run Migrations

Migrations are in **Infrastructure** (`src/Infrastructure/Data/Migrations`). Apply them so the database schema exists before calling the API.

### Option A: EF Core CLI (recommended)

Install the tool once:

```bash
dotnet tool install --global dotnet-ef
```

On macOS/Linux, if `dotnet ef` is not found, add the tools directory to your PATH (e.g. in `~/.zprofile`):  
`export PATH="$PATH:$HOME/.dotnet/tools"`

The Api project references `Microsoft.EntityFrameworkCore.Design` so that the EF tools can use it as the startup project. From the repository root, apply migrations:

```bash
dotnet ef database update --project src/Infrastructure/LmsApi.Infrastructure.csproj --startup-project src/Api/LmsApi.Api.csproj
```

This uses the connection string from the Api project’s configuration (e.g. `appsettings.json` / `appsettings.Development.json`).

### Option B: Add a new migration

After changing entities or `ApplicationDbContext`:

```bash
dotnet ef migrations add YourMigrationName --project src/Infrastructure/LmsApi.Infrastructure.csproj --startup-project src/Api/LmsApi.Api.csproj --output-dir Data/Migrations
```

Then run `make migrate` (or the `dotnet ef database update ...` command above).

## Main Features

- **Auth**: Register, Login, Refresh token; JWT access tokens; BCrypt password hashing. In **Development only**, register accepts an optional `role` (`Admin`, `Instructor`, or `Student`) so you can create an Admin user for testing without changing the database; in Production all new users are created as Student.
- **Role-based authorization**: Users have roles (Admin, Instructor, Student). Create/delete courses require Admin; enrollments require any authenticated role. Roles are stored in the database and included in JWT claims.
- **Users**: CRUD (create, get by id, list with pagination, update, delete).
- **Courses**: CRUD (create, get all, get by id, update, delete). Create and Delete are **Admin-only**.
- **Enrollments**: Enroll a user in a course; list enrollments by user (any authenticated role).
- **Unified API response**: All endpoints return a consistent `ApiResponse<T>` with `success`, `data`, and `errors`.
- **Structured logging**: Serilog with console and rolling file sinks; request/response logging and exception stack traces. See [Logging](#logging).
- **Rate limiting**: Built-in per-IP rate limiting (e.g. 100 requests per minute). See [Rate limiting](#rate-limiting).
- **Health checks**: `GET /health` reports SQL Server connectivity. See [Health checks](#health-checks).
- **API versioning**: Endpoints are under `/api/v1/...` with support for future versions. See [API versioning](#api-versioning).
- **Global exception handling**: Unhandled exceptions return JSON in `ApiResponse` shape with appropriate status codes and stack traces in logs.
- **Validation**: FluentValidation for request DTOs; invalid requests return 400 with `ApiResponse` and error list.
- **Swagger**: Enabled in Development with JWT Bearer support; you can authorize with an access token in the UI.
- **Root route**: `GET /` returns a JSON document listing all API routes (method, path, description) and links to Swagger and health.

## Logging

The API uses **Serilog** for structured logging.

- **Console**: Logs are written to the console with a readable template.
- **Rolling file**: Logs are written to `logs/lmsapi-YYYYMMDD.log` (relative to the working directory). Up to 7 days of files are retained. Path and retention are configured in `Program.cs` (Serilog setup).
- **Levels**: Controlled by the `Serilog.MinimumLevel` section in `appsettings.json`. Default is Information; Microsoft and EF Core namespaces can be overridden (e.g. Warning for less noise).
- **Request logging**: Each HTTP request is logged (method, path, status code, elapsed time) via `UseSerilogRequestLogging()`.
- **Exceptions**: Unhandled exceptions are logged with message, trace ID, and full stack trace in the exception middleware.

## Health checks

- **Endpoint**: `GET /health`
- **Checks**: SQL Server connectivity via EF Core (`AddDbContextCheck<ApplicationDbContext>`). The response indicates healthy/unhealthy status.
- **Use case**: Load balancers, orchestrators (e.g. Docker/Kubernetes), and monitoring can poll this endpoint.

## Rate limiting

ASP.NET Core built-in rate limiting is applied **globally**:

- **Policy**: Fixed window, **100 requests per minute per IP**.
- **Response**: When the limit is exceeded, the API returns **429 Too Many Requests** with a JSON body including `success: false`, `errors`, and `traceId`.
- **Configuration**: Policy (permit count and window) is defined in `src/Api/Extensions/RateLimiterExtensions.cs` and can be moved to configuration if needed.

## API versioning

- **URL path**: All API endpoints are under `/api/v1/...` (e.g. `/api/v1/users`, `/api/v1/auth/login`).
- **Implementation**: Microsoft.AspNetCore.Mvc.Versioning with `AssumeDefaultVersionWhenUnspecified = true`, so requests to `/api/v1/...` do not require an additional version header.
- **Future versions**: New versions (e.g. v2) can be added by defining a new API version and controllers; the version is substituted in the route template `api/v{version:apiVersion}/[controller]`.
- **Swagger**: The Swagger document is configured for v1; when you add more versions, you can add further Swagger documents and UI endpoints.

## Docker (full stack)

You can run the **API and SQL Server** together with Docker Compose so the full system is available with one command.

### Prerequisites

- Docker and Docker Compose installed.

### Run

From the repository root:

```bash
docker compose up --build
```

- **API**: Listens on `http://localhost:8080`. Migrations are applied automatically on startup when running in Development.
- **SQL Server**: Port 1433; password is set via `MSSQL_SA_PASSWORD` in `docker-compose.yml` (default `YourStrong@Passw0rd`). The API’s connection string uses the hostname `sqlserver` (the service name).
- **Health**: After startup, `GET http://localhost:8080/health` can be used to confirm the API and database are healthy.

To run in the background: `docker compose up -d --build`. To stop: `docker compose down`.

### Viewing the database (when using Docker)

With `docker compose up` running, SQL Server is reachable on **localhost**. Use these settings in any SQL client (Azure Data Studio, SSMS, DBeaver, VS Code SQL Server extension, etc.):

| Setting | Value |
|--------|--------|
| **Server / Host** | `localhost` or `127.0.0.1` |
| **Port** | `1433` |
| **Authentication** | SQL Server Authentication |
| **Login** | `sa` |
| **Password** | `YourStrong@Passw0rd` (same as `MSSQL_SA_PASSWORD` in `docker-compose.yml`) |
| **Database** | `LmsApiDb` |
| **Encrypt / Trust server certificate** | Yes (or "Trust server certificate") to avoid TLS issues |

**Connection string (from your machine, e.g. for a local tool or `dotnet ef`):**

```
Server=localhost,1433;Database=LmsApiDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=true;MultipleActiveResultSets=true
```

**Inside the Docker network** (e.g. from the API container), the server hostname is `sqlserver`, not `localhost`.

**Example clients:**

- **Azure Data Studio** (free, cross‑platform): New connection → set Server = `localhost,1433`, Auth = SQL Login, User = `sa`, Password = above, Database = `LmsApiDb`, Encrypt = Optional / Trust server cert. Then browse tables under **Databases → LmsApiDb → Tables** (e.g. `Users`, `Courses`, `Enrollments`, `RefreshTokens`).
- **SQL Server Management Studio (SSMS)** (Windows): Connect to server `localhost,1433` with SQL auth, `sa` / same password.
- **DBeaver**: New connection → SQL Server → Host = `localhost`, Port = `1433`, Database = `LmsApiDb`, Username = `sa`, Password = above; enable "Encrypt" and "Trust server certificate" if needed.
- **Command line (sqlcmd)** if installed:  
  `sqlcmd -S localhost,1433 -U sa -P 'YourStrong@Passw0rd' -d LmsApiDb -C -Q "SELECT * FROM Users"`

To change the password, set `MSSQL_SA_PASSWORD` in `docker-compose.yml` and the API’s `ConnectionStrings__DefaultConnection` (use `localhost,1433` when running the API **outside** Docker against the same DB).

### Building the API image only

From the repository root (build context must be the repo root so the Dockerfile can copy `src/`):

```bash
docker build -f src/Api/Dockerfile -t lmsapi:latest .
```

Override connection string and environment as needed when running the container.

## Unit tests

- **Project**: `tests/LmsApi.Application.Tests` (xUnit).
- **Scope**: Application layer only; repositories and shared services (e.g. `ITokenService`, `IPasswordHasher`) are mocked with **Moq**. Assertions use **FluentAssertions**.
- **Coverage**: **AuthService** (Register success/duplicate email, Login success/wrong password/not found, RefreshToken valid/invalid/revoked); **UserService** (GetById found/not found, GetAll pagination, Create success/duplicate email, Update found/not found, Delete found/not found).

Run tests from the repository root:

```bash
dotnet test tests/LmsApi.Application.Tests/LmsApi.Application.Tests.csproj
# or
dotnet test
```

## Version control

The repo includes a **.gitignore** so you only commit source and config, not build output or tooling files. Ignored items include:

- **Build:** `bin/`, `obj/`, `Debug/`, `Release/`, `logs/`, `*.binlog`, `artifacts/`
- **NuGet:** `*.nupkg`, `packages/`
- **IDE:** `.vs/`, `.idea/`, `*.user`, `*.suo`
- **OS:** `.DS_Store`, `Thumbs.db`
- **Other:** `.env`, test results, coverage output

If `git status` shows files under `bin\` or `obj\` (e.g. on some setups), run `dotnet clean` and optionally delete those folders; they are regenerated on build.

## Build

From the repo root: `make build` or `dotnet build`. Tests: `make test` or `dotnet test` (see [Unit tests](#unit-tests)).

## Project layout (high level)

```
src/
  Api/                    # Controllers, middleware, filters, Extensions (Swagger, rate limiter, DB startup, root route), Program.cs, appsettings, Dockerfile
  Application/            # DTOs, interfaces, validators, services, DependencyInjection
  Domain/                 # Entities (User, Course, Enrollment, RefreshToken), Constants (Roles)
  Infrastructure/         # DbContext, migrations, repositories, JWT, password hasher, DependencyInjection
tests/
  LmsApi.Application.Tests/   # xUnit tests for AuthService and UserService (mocked repos)
```

Solution file: `LmsApi.slnx` (repo root). Connection strings and JWT config: `src/Api/appsettings.json` and `src/Api/appsettings.Development.json`.
