using System.IO;
using Npgsql;
using Dapper;

namespace FurnacePro.Data;

public static class DbInitializer
{
    public static void Initialize(string connectionString, string basePath)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var dbName = builder.Database;
        builder.Database = "postgres";
        var postgresConnStr = builder.ToString();

        using (var conn = new NpgsqlConnection(postgresConnStr))
        {
            conn.Open();
            // Перевіряємо, чи існує БД
            var exists = conn.ExecuteScalar<bool>("SELECT EXISTS(SELECT datname FROM pg_catalog.pg_database WHERE datname = @dbName)", new { dbName });
            if (!exists)
            {
                conn.Execute($"CREATE DATABASE {dbName}");
            }
        }

        using (var conn = new NpgsqlConnection(connectionString))
        {
            conn.Open();
            
            // Шлях до SQL файлів
            var initSqlPath = Path.Combine(basePath, "..", "Database", "init.sql");
            var insertSqlPath = Path.Combine(basePath, "..", "Database", "insert.sql");
            
            // Перевіряємо, чи існують вже таблиці (щоб не видаляти їх при кожному запуску)
            var tablesExist = conn.ExecuteScalar<bool>("SELECT EXISTS (SELECT FROM pg_tables WHERE schemaname = 'public' AND tablename  = 'clients')");
            
            if (!tablesExist && File.Exists(initSqlPath))
            {
                var initSql = File.ReadAllText(initSqlPath);
                conn.Execute(initSql);
            }
            
            // Оновлення існуючої БД (додавання нової колонки)
            try
            {
                var checkTable = conn.ExecuteScalar<bool>("SELECT EXISTS (SELECT FROM pg_tables WHERE schemaname = 'public' AND tablename  = 'products')");
                if (checkTable)
                {
                    conn.Execute("ALTER TABLE products ADD COLUMN IF NOT EXISTS stock_quantity INT NOT NULL DEFAULT 15 CHECK (stock_quantity >= 0)");
                    conn.Execute("ALTER TABLE products ADD COLUMN IF NOT EXISTS is_active BOOLEAN NOT NULL DEFAULT TRUE");
                }

                var checkOrders = conn.ExecuteScalar<bool>("SELECT EXISTS (SELECT FROM pg_tables WHERE schemaname = 'public' AND tablename  = 'orders')");
                if (checkOrders)
                {
                    conn.Execute("ALTER TABLE orders DROP CONSTRAINT IF EXISTS orders_status_check");
                    conn.Execute("ALTER TABLE orders ADD CONSTRAINT orders_status_check CHECK (status IN ('Новий','В обробці','Виконується','Виконано','Скасовано'))");
                }
            }
            catch (Exception)
            {
                // Ігноруємо помилку, якщо колонка вже існує
            }

            if (File.Exists(insertSqlPath))
            {
                // Додаємо дані лише якщо таблиця клієнтів порожня
                var count = conn.ExecuteScalar<int>("SELECT COUNT(*) FROM clients");
                if (count == 0)
                {
                    var insertSql = File.ReadAllText(insertSqlPath);
                    conn.Execute(insertSql);
                }
            }
        }
    }
}
