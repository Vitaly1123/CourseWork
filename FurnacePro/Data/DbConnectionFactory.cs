using Npgsql;
using System.Data;

namespace FurnacePro.Data;

/// <summary>
/// Фабрика підключень до PostgreSQL.
/// Читає рядок підключення та створює об'єкти NpgsqlConnection.
/// </summary>
public class DbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(string connectionString)
    {
        _connectionString = connectionString
            ?? throw new ArgumentNullException(nameof(connectionString));
    }

    /// <summary>
    /// Створює нове відкрите з'єднання з БД.
    /// </summary>
    public IDbConnection CreateConnection()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
