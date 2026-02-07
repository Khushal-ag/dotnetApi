using LmsApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LmsApi.Api.Extensions;

public static class DatabaseStartupExtensions
{
    public static async Task EnsureDatabaseReadyAsync(this WebApplication app)
    {
        var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
            return;

        try
        {
            var csb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
            var databaseName = csb.InitialCatalog;
            var server = csb.DataSource;
            csb.InitialCatalog = "master";

            await using (var masterConn = new Microsoft.Data.SqlClient.SqlConnection(csb.ConnectionString))
            {
                await masterConn.OpenAsync();
                await using var ensureDbCmd = new Microsoft.Data.SqlClient.SqlCommand(
                    $"IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = N'{databaseName.Replace("'", "''")}') CREATE DATABASE [{databaseName.Replace("]", "]]")}];",
                    masterConn);
                await ensureDbCmd.ExecuteNonQueryAsync();
            }

            Log.Information("Applying database migrations to {Database} on {Server}...", databaseName, server);
            await using (var scope = app.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var dbConnString = db.Database.GetConnectionString();
                var dbServer = dbConnString != null ? new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(dbConnString).DataSource : "(unknown)";
                if (dbServer != server)
                    Log.Warning("Config connection server [{ConfigServer}] differs from DbContext connection server [{DbContextServer}]. Using DbContext server for migrations.", server, dbServer);

                await db.Database.MigrateAsync();

                int usersTableExists;
                var conn = db.Database.GetDbConnection();
                await conn.OpenAsync();
                try
                {
                    await using var checkCmd = conn.CreateCommand();
                    checkCmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL THEN 1 ELSE 0 END";
                    usersTableExists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync() ?? 0);
                }
                finally
                {
                    await conn.CloseAsync();
                }

                if (usersTableExists == 0)
                {
                    if (app.Environment.IsDevelopment())
                    {
                        Log.Warning("Users table missing. In Development: dropping and recreating database, then creating schema from model.");
                        await scope.DisposeAsync();
                        csb.InitialCatalog = "master";
                        await using (var masterConn = new Microsoft.Data.SqlClient.SqlConnection(csb.ConnectionString))
                        {
                            await masterConn.OpenAsync();
                            await using var dropCmd = new Microsoft.Data.SqlClient.SqlCommand(
                                $"ALTER DATABASE [{databaseName.Replace("]", "]]")}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName.Replace("]", "]]")}];",
                                masterConn);
                            await dropCmd.ExecuteNonQueryAsync();
                            await using var createCmd = new Microsoft.Data.SqlClient.SqlCommand(
                                $"CREATE DATABASE [{databaseName.Replace("]", "]]")}];",
                                masterConn);
                            await createCmd.ExecuteNonQueryAsync();
                        }
                        await using (var scope2 = app.Services.CreateAsyncScope())
                        {
                            var db2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                            await db2.Database.EnsureCreatedAsync();
                            Log.Information("Database recreated and schema created from model.");
                        }
                    }
                    else
                    {
                        Log.Warning("Users table missing despite migrations. Clearing migration history and re-applying...");
                        await db.Database.ExecuteSqlRawAsync("DELETE FROM [__EFMigrationsHistory]");
                        await db.Database.MigrateAsync();
                        Log.Information("Database schema re-created successfully.");
                    }
                }
            }
            Log.Information("Database migrations applied successfully.");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Database migration failed. Application cannot start.");
            throw;
        }
    }
}
