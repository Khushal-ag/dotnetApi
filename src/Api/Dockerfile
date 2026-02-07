# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Api/LmsApi.Api.csproj", "src/Api/"]
COPY ["src/Application/LmsApi.Application.csproj", "src/Application/"]
COPY ["src/Domain/LmsApi.Domain.csproj", "src/Domain/"]
COPY ["src/Infrastructure/LmsApi.Infrastructure.csproj", "src/Infrastructure/"]

RUN dotnet restore "src/Api/LmsApi.Api.csproj"
COPY src src
RUN dotnet publish "src/Api/LmsApi.Api.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LmsApi.Api.dll"]
