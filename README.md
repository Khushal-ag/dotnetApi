# LMS API

A .NET Web API for a small Learning Management System: **Users**, **Courses**, and **Enrollments**, with JWT auth and SQL Server.

New to .NET or this repo? See **[LEARNING.md](./LEARNING.md)** for concepts and a walkthrough.

---

## Quick start

**You need:** .NET SDK and Docker (for SQL Server).

```bash
make db-only    # Start SQL Server (once)
make migrate    # Create database tables (once)
make run        # Run API at http://localhost:8000
```

Then open **http://localhost:8000/swagger** to try the API.  
To create an Admin user (e.g. to create courses), register in Swagger with body including `"role": "Admin"` (works in Development only).

---

## What this project is

| Layer | Folder | What it does |
|-------|--------|--------------|
| **Api** | `src/Api` | Receives HTTP requests, calls services, returns JSON. Controllers, Swagger, auth. |
| **Application** | `src/Application` | Business logic: services, validation, DTOs. No database or HTTP details. |
| **Domain** | `src/Domain` | Core entities (User, Course, Enrollment) and constants. |
| **Infrastructure** | `src/Infrastructure` | Database (EF Core + SQL Server), JWT, password hashing, repositories. |

Request path: **HTTP → Controller → Service → Repository → Database** → back as JSON.

---

## Configuration

**Connection string**  
Edit `src/Api/appsettings.Development.json` (or `appsettings.json`). For Docker SQL Server:

```text
Server=localhost,1433;Database=LmsApiDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=true;MultipleActiveResultSets=true
```

**JWT**  
The `Jwt` section in `appsettings.json` sets token secret and expiry. Use a long, secret key in production.

---

## Main endpoints

| What | Endpoint | Auth |
|------|----------|------|
| Register | `POST /api/v1/Auth/register` | No |
| Login | `POST /api/v1/Auth/login` | No |
| Refresh token | `POST /api/v1/Auth/refresh` | No |
| Users CRUD | `GET/POST/PUT/DELETE /api/v1/Users` | Yes (some endpoints allow anonymous) |
| Courses CRUD | `GET/POST/PUT/DELETE /api/v1/Courses` | Yes; **Create/Delete = Admin only** |
| Enrollments | `POST /api/v1/Enrollments`, `GET .../user/{id}` | Yes |
| Health | `GET /health` | No |
| Route list | `GET /` | No |

All API responses use the same shape: `{ "success", "data", "errors" }`.

---

## Migrations

Migrations live in `src/Infrastructure/Data/Migrations`. The app can apply them on startup; you can also run them manually:

```bash
dotnet tool install --global dotnet-ef   # once
dotnet ef database update --project src/Infrastructure/LmsApi.Infrastructure.csproj --startup-project src/Api/LmsApi.Api.csproj
```

To add a new migration after changing entities:

```bash
dotnet ef migrations add YourMigrationName --project src/Infrastructure/LmsApi.Infrastructure.csproj --startup-project src/Api/LmsApi.Api.csproj --output-dir Data/Migrations
```

---

## Features in short

- **Auth:** Register, login, refresh; JWT + BCrypt. In Development you can pass `role` (e.g. `"Admin"`) when registering.
- **Roles:** Admin, Instructor, Student. Admin required to create/delete courses.
- **Responses:** Same JSON structure for success and errors; validation returns a list of error messages.
- **Logging:** Serilog to console and to `logs/` (rolling files).
- **Rate limiting:** 100 requests per minute per IP; 429 when exceeded.
- **Health:** `GET /health` checks database connectivity.
- **Swagger:** Available in Development; you can authorize with a Bearer token there.

---

## Docker (API + SQL Server together)

From the repo root:

```bash
docker compose up --build
```

API: **http://localhost:8080**. SQL Server: port **1433**, user `sa`, password in `docker-compose.yml` (default `YourStrong@Passw0rd`). Database name: **LmsApiDb**.

**Connect a SQL client** (Azure Data Studio, SSMS, DBeaver):

- Server: `localhost,1433`  
- Auth: SQL Login, user `sa`, password as above  
- Database: `LmsApiDb`  
- Trust server certificate: yes  

Stop: `docker compose down`.

---

## Tests and build

```bash
dotnet test                    # run tests
make build   # or dotnet build
```

Tests are in `tests/LmsApi.Application.Tests` (AuthService, UserService, with mocked repos).

---

## Project layout

```text
src/
  Api/           # Entry point: Program.cs, controllers, middleware, Extensions (Swagger, DB startup, etc.)
  Application/   # Services, DTOs, validators, interfaces
  Domain/        # User, Course, Enrollment, RefreshToken, Roles
  Infrastructure/  # DbContext, migrations, repositories, JWT, BCrypt
tests/
  LmsApi.Application.Tests/
```

Solution: `LmsApi.slnx` in the repo root.
