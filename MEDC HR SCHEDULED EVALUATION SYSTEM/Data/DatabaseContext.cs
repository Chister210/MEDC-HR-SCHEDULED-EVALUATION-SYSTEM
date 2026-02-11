using Npgsql;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Data;

/// <summary>
/// Interface for database context operations
/// </summary>
public interface IDatabaseContext
{
    IDbConnection CreateConnection();
    Task<IDbConnection> CreateConnectionAsync();
    string ConnectionString { get; }
}

/// <summary>
/// Database context for Supabase (PostgreSQL) connection management
/// </summary>
public class DatabaseContext : IDatabaseContext
{
    private readonly IConfiguration _configuration;
    
    public string ConnectionString { get; }

    public DatabaseContext(IConfiguration configuration)
    {
        _configuration = configuration;
        ConnectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    public IDbConnection CreateConnection()
    {
        return new NpgsqlConnection(ConnectionString);
    }

    public async Task<IDbConnection> CreateConnectionAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }
}
