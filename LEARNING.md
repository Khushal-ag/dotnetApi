# Learning guide: .NET and this LMS API project

This document explains **.NET / ASP.NET Core** and how **this project** is built so you can understand every part and the full flow. Read it section by section and open the referenced files in your editor as you go.

---

## Part 1: What is .NET?

**.NET** is a free, cross-platform framework for building applications. You write code in **C#** (or F#, VB.NET). The runtime runs your code on Windows, macOS, or Linux.

- **.NET SDK**: the tools and libraries you install (`dotnet` command). You use it to build and run apps.
- **.NET runtime**: what actually executes your compiled code.
- **ASP.NET Core**: the part of .NET for building **web apps and APIs**. This project is an **ASP.NET Core Web API** (REST API returning JSON).

When you run `dotnet run`, the SDK compiles your C# code and the runtime runs it. Your API listens on a port (e.g. 8000) and responds to HTTP requests.

---

## Part 2: Key .NET and C# concepts used here

### 2.1 Projects and solutions

- A **project** is one unit of buildable code (a `.csproj` file and its folders). It produces a DLL or an executable.
- A **solution** (`.sln` or `.slnx`) is a container for one or more projects. This repo has one solution and four projects under `src/`:
  - **LmsApi.Domain** – class library (no web, no DB).
  - **LmsApi.Application** – class library (business logic).
  - **LmsApi.Infrastructure** – class library (database, JWT, etc.).
  - **LmsApi.Api** – **web** project (the API that runs and listens on port 8000).

Only the **Api** project runs as an app; the others are referenced as libraries.

### 2.2 Dependency injection (DI)

**Dependency injection** means the framework creates objects for you and passes (“injects”) their dependencies (e.g. services, repositories) so you don’t write `new` everywhere.

- You **register** services in one place (e.g. “when someone asks for `IUserRepository`, give them `UserRepository`”).
- In a **controller** or a **service**, you declare dependencies in the **constructor**; the framework injects them when creating the controller/service.

Example in `src/Api/Controllers/AuthController.cs`:

```csharp
public AuthController(IAuthService authService, ILogger<AuthController> logger)
{
    _authService = authService;  // injected
    _logger = logger;            // injected
}
```

Nobody writes `new AuthService(...)` in the controller. The framework sees that `AuthController` needs `IAuthService`, looks up the registered implementation (`AuthService`), creates it (and its own dependencies), and passes it in. This makes testing and swapping implementations easy.

### 2.3 async / await

C# uses **async/await** for non-blocking I/O (e.g. database calls, HTTP calls). Methods that do I/O return `Task` or `Task<T>` and are marked `async`; you `await` them so the thread isn’t blocked while waiting.

Example:

```csharp
public async Task<ActionResult<AuthResponse>> Register(...)
{
    var response = await _authService.RegisterAsync(request, cancellationToken);
    return Ok(response);
}
```

You’ll see `async Task` and `await` everywhere in this project for DB and service calls.

### 2.4 Middleware and the request pipeline

Every HTTP request goes through a **pipeline** of **middleware** components. Each middleware can:

- Do something before the next step (e.g. log, handle errors).
- Call **the next** middleware.
- Do something after the next step (e.g. modify the response).

Order matters. In `Program.cs` we register the pipeline (some behaviour is added via **Extensions** in `src/Api/Extensions/`):

1. Exception-handling middleware (catches exceptions and returns JSON).
2. Rate limiter (from `RateLimiterExtensions`).
3. Swagger (only in Development).
4. HTTPS redirection, Authentication, Authorization.
5. Controllers, health checks, and the root `GET /` route (from `RouteExtensions`).

So a request first hits exception handling, then rate limiting, then (if no exception) continues to auth and finally to the controller.

### 2.5 Configuration

Settings (connection strings, JWT secret, etc.) come from **configuration**. The API reads `appsettings.json` and `appsettings.Development.json`. Values are available via `IConfiguration`; we also bind them to options objects (e.g. `JwtSettings`) with `configuration.GetSection("Jwt").Get<JwtSettings>()`.

---

## Part 3: Why this folder structure? (Clean Architecture)

The solution is split into **four layers** so that:

- **Domain** has no dependency on database or web – it’s just entities and rules.
- **Application** contains business logic and defines interfaces (e.g. “I need a user repository”) but doesn’t know if the DB is SQL Server or something else.
- **Infrastructure** implements those interfaces (real DB, real JWT, real password hashing).
- **Api** is the HTTP entry point: it only calls application services and returns DTOs.

So:

- **Domain** ← **Application** ← **Infrastructure**  
- **Api** references **Application** and **Infrastructure**, and exposes HTTP endpoints.

This is often called **Clean Architecture** or **Onion Architecture**: core (domain + application) doesn’t depend on delivery (API) or data (infrastructure).

---

## Part 4: Walkthrough of each layer and folder

### 4.1 Domain (`src/Domain/`)

**Purpose:** Define the core business **entities** only. No database, no HTTP, no external libraries (except what .NET provides).

**What’s inside:**

- **Entities/** – Plain C# classes that represent concepts in your app:
  - `User.cs` – Id, Email, PasswordHash, FirstName, LastName, timestamps, and navigation properties to `Enrollments` and `RefreshTokens`.
  - `Course.cs` – Id, Title, Description, Credits, IsActive, timestamps.
  - `Enrollment.cs` – Links User and Course; has EnrolledAtUtc and Status (enum: Active, Completed, Withdrawn).
  - `RefreshToken.cs` – Used for “remember me” / refresh token flow; stores token, expiry, and optional revocation.

**Important:** These classes don’t know about JSON, HTTP, or SQL. They’re the “language” of your business. The `LmsApi.Domain` project has **no project references** to the other three.

---

### 4.2 Application (`src/Application/`)

**Purpose:** **Business logic** and **contracts**. It defines *what* the app can do (interfaces) and *how* it does it in terms of domain and repositories (services). It does **not** know about SQL Server or JWT libraries; those live in Infrastructure.

**What’s inside:**

- **Common/** – Custom exceptions used by the application layer:
  - `ApplicationException` – base with message, code, HTTP status.
  - `NotFoundException` – 404 style.

- **DTOs/** – Data Transfer Objects: simple objects used for **request** (body/query) and **response** (JSON).
  - **Auth:** `RegisterRequest`, `LoginRequest`, `RefreshTokenRequest`, `AuthResponse`.
  - **Users:** `CreateUserRequest`, `UpdateUserRequest`, `UserResponse`.
  - **Courses:** `CreateCourseRequest`, `UpdateCourseRequest`, `CourseResponse`.
  - **Enrollments:** `EnrollRequest`, `EnrollmentResponse`.  
  Controllers receive DTOs and return DTOs; services convert between DTOs and domain entities.

- **Interfaces/** – Contracts that Infrastructure will implement:
  - **Repositories:** `IUserRepository`, `ICourseRepository`, `IEnrollmentRepository`, `IRefreshTokenRepository` (GetById, Add, Update, Delete, etc.).
  - **Services:** `IAuthService`, `IUserService`, `ICourseService`, `IEnrollmentService`.
  - **Infrastructure helpers:** `ITokenService` (access + refresh token), `IPasswordHasher` (hash/verify password).

- **Validators/** – FluentValidation validators for request DTOs (e.g. `RegisterRequestValidator`: email required, password min length, etc.). They run before the controller action (via a filter).

- **Services/** – Implementation of the application services. Example: `AuthService` implements `IAuthService`:
  - Uses `IUserRepository`, `IRefreshTokenRepository`, `IPasswordHasher`, `ITokenService`.
  - In `RegisterAsync`: check email not taken, create `User` entity, hash password, save user, create refresh token, generate access token, return `AuthResponse` DTO.

- **DependencyInjection.cs** – Registers all application services and validators in the DI container (e.g. `AddScoped<IAuthService, AuthService>()`).

---

### 4.3 Infrastructure (`src/Infrastructure/`)

**Purpose:** **Implement** the interfaces defined in Application, using real technology: SQL Server (Entity Framework Core), JWT, BCrypt.

**What’s inside:**

- **Data/**
  - **ApplicationDbContext.cs** – EF Core “database context”. It has `DbSet<User>`, `DbSet<Course>`, etc., and in `OnModelCreating` configures tables, indexes, and relationships (e.g. User–Enrollment–Course). This is the bridge between your C# entities and the SQL database.
  - **Migrations/** – EF Core migrations: C# code that describes schema changes (create table, add column, etc.). Running `dotnet ef database update` applies them to the database.

- **Repositories/** – Concrete implementations of `IUserRepository`, `ICourseRepository`, etc. Each uses `ApplicationDbContext` to run queries (e.g. `_context.Users.FindAsync(id)`) and `SaveChangesAsync()` after add/update/delete.

- **Auth/**
  - **JwtSettings.cs** – Options class for JWT (Secret, Issuer, Audience, expiry minutes/days). Bound from config.
  - **JwtTokenService.cs** – Implements `ITokenService`: generates access token (JWT) and refresh token (random string + expiry).
  - **BcryptPasswordHasher.cs** – Implements `IPasswordHasher`: hash and verify passwords with BCrypt.

- **DependencyInjection.cs** – Registers:
  - DbContext with SQL Server and connection string from config.
  - All repository implementations.
  - `ITokenService` → `JwtTokenService`, `IPasswordHasher` → `BcryptPasswordHasher`.
  - JWT Bearer authentication (so `[Authorize]` can validate the access token).

---

### 4.4 Api (`src/Api/`)

**Purpose:** **HTTP entry point**. It receives requests, calls application services, and returns responses. It should contain **no business logic** – only routing, auth attributes, and mapping between HTTP and the application layer.

**What’s inside:**

- **Program.cs** – The startup of the app (kept short). It:
  - Configures Serilog and reads configuration.
  - Calls `AddApplication()`, `AddInfrastructure(builder.Configuration)`, `AddLmsSwagger()`, `AddLmsRateLimiter()` to register services.
  - Adds controllers (with validation filter), API versioning, and health checks.
  - Builds the app, configures the pipeline (exception middleware, rate limiter, Swagger in dev, HTTPS, auth, routes), then calls `EnsureDatabaseReadyAsync()` and `app.Run()`.

- **Extensions/** – Startup and pipeline logic split out for clarity:
  - **DatabaseStartupExtensions.cs** – Ensures the database exists, runs migrations, and fixes schema if the `Users` table is missing (e.g. in Development: drop/recreate DB and create schema from model).
  - **SwaggerServiceExtensions.cs** – Swagger/OpenAPI doc and JWT Bearer security definition.
  - **RateLimiterExtensions.cs** – Per-IP rate limiting (e.g. 100 requests per minute) and 429 response.
  - **RouteExtensions.cs** – Root `GET /` endpoint that returns a JSON list of API routes and links.

- **Controllers/** – One controller per “resource” or area:
  - **AuthController** – `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`. Injects `IAuthService`; each action calls one method and returns `Ok(...)` or `Unauthorized()`.
  - **UsersController** – CRUD for users; uses `IUserService`; has `[Authorize]` (except `Create` which has `[AllowAnonymous]`).
  - **CoursesController** – CRUD for courses; `[Authorize]`.
  - **EnrollmentsController** – Enroll user in course, list user’s enrollments; `[Authorize]`.

  Controllers are **thin**: they validate (via filter), call one service method, and map the result to HTTP status + body.

- **Middleware/ExceptionHandlingMiddleware.cs** – Wraps the rest of the pipeline in try/catch. On exception, it logs and returns a JSON problem-details response (with status 400/404/500 depending on exception type). So controllers and services can throw and the API still returns consistent error JSON.

- **Filters/ValidationFilter.cs** – Runs **before** the controller action:
  - Checks `ModelState` (built-in model validation).
  - For each action parameter, looks for a FluentValidation validator and runs it; if invalid, returns 400 with error messages and never calls the action.

- **appsettings.json** and **appsettings.Development.json** – Configuration (connection string, JWT section, logging). Development overrides are used when `ASPNETCORE_ENVIRONMENT=Development`.

- **Properties/launchSettings.json** – How the app is launched (URLs like `http://localhost:8000`, launch browser to Swagger, etc.).

---

## Part 5: Full request flow (example: Register)

Follow one request from the browser to the database and back. This is **POST /api/auth/register** with a JSON body.

1. **HTTP request** hits the API (e.g. `http://localhost:8000/api/auth/register`, method POST, body `{ "email": "...", "password": "...", ... }`).

2. **Pipeline (order in Program.cs):**
   - **ExceptionHandlingMiddleware** – `await _next(context)` is called. If anything below throws, the catch block returns a JSON error.
   - **RateLimiter** – checks per-IP limit (from `RateLimiterExtensions`); if over limit, returns 429.
   - **Swagger** – not involved for this URL.
   - **UseHttpsRedirection** – can redirect if you called HTTP and the app wants HTTPS (depends on config).
   - **UseAuthentication** – reads the `Authorization` header; for register we usually don’t send a token, so no user is set.
   - **UseAuthorization** – checks `[Authorize]`; AuthController has no `[Authorize]` on the register action, so the request is allowed.
   - **MapControllers** – the routing matches `POST /api/auth/register` to `AuthController.Register`.

3. **ValidationFilter (before action):**
   - Model binding has already put the JSON body into the `RegisterRequest` parameter.
   - Filter checks `ModelState`; then finds `RegisterRequestValidator` and runs it. If validation fails, it returns 400 and the action is **not** run.

4. **AuthController.Register:**
   - Receives `RegisterRequest` and `CancellationToken`.
   - Calls `await _authService.RegisterAsync(request, cancellationToken)`.
   - On success: `return Ok(response)` → 200 and JSON `AuthResponse` (access token, refresh token, user id, email, etc.).
   - If `AuthService` throws (e.g. email already exists), the exception bubbles up.

5. **AuthService.RegisterAsync** (in Application):
   - Uses `_userRepository.GetByEmailAsync` to see if email exists; if yes, throws `ApplicationException` (409).
   - Creates a `User` entity, hashes password with `_passwordHasher.Hash(request.Password)`, saves with `_userRepository.AddAsync(user)`.
   - Creates a refresh token (value + expiry) via `_tokenService.CreateRefreshToken()`, saves it with `_refreshTokenRepository.AddAsync(refreshToken)`.
   - Generates access token with `_tokenService.GenerateAccessToken(user)`.
   - Returns an `AuthResponse` DTO.

6. **Repositories and DbContext (Infrastructure):**
   - `UserRepository.AddAsync` adds the user to `_context.Users` and calls `_context.SaveChangesAsync()` → SQL INSERT.
   - `RefreshTokenRepository.AddAsync` does the same for the refresh token row.

7. **Back up the stack:**
   - Controller returns `Ok(response)`.
   - The framework serializes `AuthResponse` to JSON and sends HTTP 200 with that body.
   - If at any step an exception was thrown, **ExceptionHandlingMiddleware** catches it and returns the appropriate status code and problem-details JSON.

So: **Request → Middleware → Routing → ValidationFilter → Controller → AuthService → Repositories → DbContext → SQL Server**, then response flows back.

---

## Part 6: Important patterns in this project

### 6.1 Repository pattern

We don’t use `DbContext` directly in the application layer. Instead, we have **repositories** (e.g. `IUserRepository` / `UserRepository`) that expose methods like `GetByIdAsync`, `AddAsync`, `UpdateAsync`. The application layer only talks to these interfaces. Benefits:

- Business logic doesn’t depend on EF or SQL.
- You can mock repositories in unit tests.
- You can change the database implementation without touching Application.

### 6.2 DTOs vs entities

- **Entities** (Domain): used inside the app and in the database; they can have navigation properties and internal rules.
- **DTOs** (Application): used at the “edges” – what the client sends (request) and what the API returns (response). They are flat, simple, and often don’t expose things like `PasswordHash`.

Controllers and clients work with DTOs; services convert between DTOs and entities (e.g. create a `User` entity from `RegisterRequest`, then return an `AuthResponse` DTO).

### 6.3 Validation in two places

- **Model binding + data annotations** (if we used them): built-in, runs into `ModelState`.
- **FluentValidation** (this project): we use validators per request type. The **ValidationFilter** runs them before the action and returns 400 with a list of errors if invalid. This keeps validation rules in one place and out of the controller.

### 6.4 JWT and refresh tokens

- **Access token**: short-lived JWT in the `Authorization: Bearer <token>` header. The API validates it with `UseAuthentication()` and `[Authorize]`. Stored only on the client (e.g. memory or secure storage).
- **Refresh token**: long-lived, stored in the database and returned to the client. When the access token expires, the client calls `POST /api/auth/refresh` with the refresh token and gets a new access token (and optionally a new refresh token). Passwords are never stored in plain text; we use **BCrypt** via `IPasswordHasher`.

---

## Part 7: How to explore and learn more

1. **Run the API** – `make run`, open `http://localhost:8000` and `http://localhost:8000/swagger`. Try register, login, then use the access token in Swagger (“Authorize”) and call a protected endpoint.

2. **Set breakpoints** – In your IDE, put breakpoints in:
   - `AuthController.Register`
   - `AuthService.RegisterAsync`
   - `UserRepository.AddAsync`  
   Then send a register request and step through to see the flow.

3. **Trace one flow end-to-end** – Pick another endpoint (e.g. “enroll user in course”). Follow from the controller to the service to the repositories and DbContext, like we did for register.

4. **Change something small** – Add a new property to `User` (e.g. `PhoneNumber`), add a migration, update the DTO and validator, and expose it in the API. That will touch all layers and reinforce the structure.

5. **Official docs** – For deeper .NET and ASP.NET Core concepts:
   - [ASP.NET Core fundamentals](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/)
   - [Dependency injection](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection)
   - [EF Core](https://learn.microsoft.com/en-us/ef/core/)

Use this file as a map: when you open a file, check which layer it’s in (Domain / Application / Infrastructure / Api) and how it fits into the request flow and dependency graph above.
