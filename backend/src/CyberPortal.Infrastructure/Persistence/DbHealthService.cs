using System.Diagnostics;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CyberPortal.Infrastructure.Persistence;

public sealed class DbHealthService(
    AppDbContext dbContext,
    IConfiguration configuration) : IDbHealthService
{
    public async Task<DbHealthStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            connectionString.Contains("SET_VIA_USER_SECRETS", StringComparison.OrdinalIgnoreCase))
        {
            return new DbHealthStatus(
                IsConnected: false,
                DatabaseProvider: "PostgreSQL (Npgsql)",
                LatencyMs: 0,
                ServerVersion: null,
                ErrorSummary: "Connection string is not configured yet. Set 'ConnectionStrings:DefaultConnection' via dotnet user-secrets or environment variables.");
        }

        var sw = Stopwatch.StartNew();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand("SELECT version();", connection);
            var version = (await command.ExecuteScalarAsync(cancellationToken))?.ToString();

            var efCanConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            sw.Stop();

            return new DbHealthStatus(
                IsConnected: efCanConnect,
                DatabaseProvider: "PostgreSQL (Npgsql)",
                LatencyMs: sw.ElapsedMilliseconds,
                ServerVersion: version,
                ErrorSummary: efCanConnect ? null : "EF Core DbContext could not verify connection.");
        }
        catch (Exception ex)
        {
            sw.Stop();
            // Return only safe exception type/message — never echo connection strings or credentials.
            return new DbHealthStatus(
                IsConnected: false,
                DatabaseProvider: "PostgreSQL (Npgsql)",
                LatencyMs: sw.ElapsedMilliseconds,
                ServerVersion: null,
                ErrorSummary: $"{ex.GetType().Name}: Database connection failed. Check host/pooler, SSL settings, credentials, and IPv4/IPv6 network reachability.");
        }
    }
}
