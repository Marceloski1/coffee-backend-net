using Coffee.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;

var connectionString = Environment.GetEnvironmentVariable("MIGRATIONS_TEST_CONNECTION")
    ?? throw new InvalidOperationException("MIGRATIONS_TEST_CONNECTION is required.");

await using var admin = new MySqlConnection(connectionString);
await admin.OpenAsync();

// -1 = entirely fresh; 0 = initial schema; 1..6 = interruption after each
// committed statement of RemoveCategoryAndCleanCoffee, before EF records it.
for (var completedSteps = -1; completedSteps <= 6; completedSteps++)
{
    var databaseName = "coffee_migration_test_" + Guid.NewGuid().ToString("N");
    await Execute(admin, $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4");
    try
    {
        var testConnection = new MySqlConnectionStringBuilder(connectionString)
        {
            Database = databaseName
        };
        var options = new DbContextOptionsBuilder<CoffeeDbContext>()
            .UseMySql(testConnection.ConnectionString, new MySqlServerVersion(new Version(8, 4, 0)))
            .Options;
        await using var context = new CoffeeDbContext(options);
        var coffeeId = Guid.NewGuid();
        const string coffeeName = "Migration regression coffee";
        if (completedSteps >= 0)
        {
            await context.GetService<IMigrator>().MigrateAsync("20260101000000_InitialCreate");
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Coffees (Id, Name) VALUES ({coffeeId}, {coffeeName})");
            string[] committedStatements =
            [
                "ALTER TABLE Coffees DROP FOREIGN KEY FK_Coffees_Categories_CategoryId",
                "DROP TABLE Categories",
                "ALTER TABLE Coffees DROP INDEX IX_Coffees_CategoryId",
                "ALTER TABLE Coffees DROP COLUMN CategoryId",
                "ALTER TABLE Coffees ADD CreatedAt datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)",
                "ALTER TABLE Coffees ADD UpdatedAt datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6)"
            ];
            foreach (var statement in committedStatements.Take(completedSteps))
                await context.Database.ExecuteSqlRawAsync(statement);
        }

        await context.Database.MigrateAsync();
        await context.Database.MigrateAsync(); // Re-running must keep the completed schema.
        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToArray();
        if (applied.Length != 3)
            throw new Exception($"Expected 3 completed migrations, got {applied.Length}.");

        if (completedSteps >= 0)
        {
            var coffee = await context.Coffees.AsNoTracking().SingleAsync(c => c.Id == coffeeId);
            if (coffee.Name != coffeeName || coffee.CreatedAt == default || coffee.UpdatedAt == default)
                throw new Exception("Existing coffee or audit dates were not preserved.");
        }

        // Verify the final database's real metadata, not just C# string contents.
        await using var connection = new MySqlConnection(testConnection.ConnectionString);
        await connection.OpenAsync();
        await using var metadata = new MySqlCommand("""
            SELECT COUNT(*) FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME IN ('Coffees', 'Categories', 'Ingredients')
              AND COLUMN_NAME IN ('CreatedAt', 'UpdatedAt')
              AND DATETIME_PRECISION = 6
              AND LOWER(COLUMN_DEFAULT) = 'current_timestamp(6)'
            """, connection);
        if (Convert.ToInt32(await metadata.ExecuteScalarAsync()) != 6)
            throw new Exception("All six audit defaults must have precision 6.");

        await Execute(connection, "INSERT INTO Coffees (Id, Name) VALUES (UUID(), 'Defaults regression coffee')");
        await using var defaults = new MySqlCommand("""
            SELECT COUNT(*) FROM Coffees
            WHERE Name = 'Defaults regression coffee' AND CreatedAt IS NOT NULL AND UpdatedAt IS NOT NULL
            """, connection);
        if (Convert.ToInt32(await defaults.ExecuteScalarAsync()) != 1)
            throw new Exception("MySQL did not initialize the audit dates.");
        Console.WriteLine($"PASS: fresh/partial migration state {completedSteps}");
    }
    finally
    {
        // The database name is always generated above; never drop a configured application DB.
        await Execute(admin, $"DROP DATABASE `{databaseName}`");
    }
}

Console.WriteLine("PASS: all eight migration scenarios.");

static async Task Execute(MySqlConnection connection, string sql)
{
    await using var command = new MySqlCommand(sql, connection);
    await command.ExecuteNonQueryAsync();
}
