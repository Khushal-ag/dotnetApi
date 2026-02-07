# LMS API - Makefile
# Usage: make run | make db | make db-only | make migrate | make build

.PHONY: run db db-stop db-only db-only-stop migrate build test clean

# Start SQL Server in Docker (port 1433). Password must match appsettings ConnectionStrings.
# Standalone container; use db-stop to remove.
db:
	docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Passw0rd" \
		-p 1433:1433 --name lmsapi-sqlserver -d \
		mcr.microsoft.com/mssql/server:2022-latest

# Stop and remove the standalone DB container
db-stop:
	docker stop lmsapi-sqlserver 2>/dev/null || true
	docker rm lmsapi-sqlserver 2>/dev/null || true

# Run ONLY the database using docker-compose (same config as full "docker compose up").
# Then run the API locally: make run
# Connection: localhost,1433 (see appsettings.Development.json)
db-only:
	docker compose up -d sqlserver

# Stop the db-only (docker-compose) SQL Server
db-only-stop:
	docker compose stop sqlserver

# Run API with hot reload on port 8000 (any code change auto-reloads).
# Ensure DB is running first: make db-only or make db
run:
	dotnet watch run --project src/Api/LmsApi.Api.csproj --urls "http://localhost:8000"

# Apply EF migrations (requires: make db first, and dotnet-ef tool)
migrate:
	dotnet ef database update --project src/Infrastructure/LmsApi.Infrastructure.csproj --startup-project src/Api/LmsApi.Api.csproj

# Build only
build:
	dotnet build

# Run all tests
test:
	dotnet test

# Clean build outputs
clean:
	dotnet clean
