using Microsoft.Data.Sqlite;
using RentalEquipmentSystem.Models;
using RentalEquipmentSystem.Security;
using RentalEquipmentSystem.Services;

namespace RentalEquipmentSystem.Data;

public static class DatabaseInitializer
{
    private static readonly string DbPath = Path.Combine(AppContext.BaseDirectory, "rental.db");

    public static string ConnectionString => $"Data Source={DbPath}";

    public static void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        ExecuteNonQuery(connection, "PRAGMA foreign_keys = ON;");

        // SQLite выполняет только ОДИН SQL-запрос за раз — создаём таблицы отдельно
        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Roles (
                Id INTEGER PRIMARY KEY,
                Name TEXT NOT NULL
            )
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Login TEXT UNIQUE NOT NULL,
                FullName TEXT NOT NULL,
                PasswordHash BLOB NOT NULL,
                PasswordSalt BLOB NOT NULL,
                RoleId INTEGER NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY (RoleId) REFERENCES Roles(Id)
            )
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Equipment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Category TEXT NOT NULL,
                DailyRate REAL NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                Description TEXT,
                IsAvailable INTEGER NOT NULL DEFAULT 1
            )
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Rentals (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                EquipmentId INTEGER NOT NULL,
                StartDate TEXT NOT NULL,
                EndDate TEXT NOT NULL,
                TotalCost REAL NOT NULL,
                Status TEXT NOT NULL DEFAULT 'active',
                FOREIGN KEY (UserId) REFERENCES Users(Id),
                FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id)
            )
            """);

        SeedRoles(connection);
        SeedDefaultAdmin(connection);
        SeedTestUsers(connection);
        SeedSampleEquipment(connection);
    }

    private static void SeedRoles(SqliteConnection connection)
    {
        if (ScalarInt(connection, "SELECT COUNT(*) FROM Roles") > 0)
            return;

        ExecuteNonQuery(connection, "INSERT INTO Roles (Id, Name) VALUES (1, 'admin')");
        ExecuteNonQuery(connection, "INSERT INTO Roles (Id, Name) VALUES (2, 'operator')");
        ExecuteNonQuery(connection, "INSERT INTO Roles (Id, Name) VALUES (3, 'user')");
    }

    private static void SeedDefaultAdmin(SqliteConnection connection)
    {
        if (ScalarInt(connection, "SELECT COUNT(*) FROM Users WHERE Login = 'admin'") > 0)
            return;

        PasswordHasher.CreatePasswordHash("Admin123", out var hash, out var salt);

        using var command = new SqliteCommand("""
            INSERT INTO Users (Login, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
            VALUES (@login, @fullname, @hash, @salt, 1, 1, @createdAt)
            """, connection);

        command.Parameters.AddWithValue("@login", "admin");
        command.Parameters.AddWithValue("@fullname", "Администратор системы");
        command.Parameters.AddWithValue("@hash", hash);
        command.Parameters.AddWithValue("@salt", salt);
        command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("O"));
        command.ExecuteNonQuery();
    }

    private static void SeedTestUsers(SqliteConnection connection)
    {
        SeedUserIfMissing(connection, "operator", "Оператор Иванов", "Operator123", 2);
        SeedUserIfMissing(connection, "user", "Пользователь Петров", "User1234", 3);
    }

    private static void SeedUserIfMissing(SqliteConnection connection, string login, string fullName, string password, int roleId)
    {
        if (ScalarInt(connection, "SELECT COUNT(*) FROM Users WHERE Login = @login", param: ("@login", login)) > 0)
            return;

        PasswordHasher.CreatePasswordHash(password, out var hash, out var salt);

        using var command = new SqliteCommand("""
            INSERT INTO Users (Login, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
            VALUES (@login, @fullname, @hash, @salt, @roleId, 1, @createdAt)
            """, connection);

        command.Parameters.AddWithValue("@login", login);
        command.Parameters.AddWithValue("@fullname", fullName);
        command.Parameters.AddWithValue("@hash", hash);
        command.Parameters.AddWithValue("@salt", salt);
        command.Parameters.AddWithValue("@roleId", roleId);
        command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("O"));
        command.ExecuteNonQuery();
    }

    private static void SeedSampleEquipment(SqliteConnection connection)
    {
        if (ScalarInt(connection, "SELECT COUNT(*) FROM Equipment") > 0)
            return;

        ExecuteNonQuery(connection, """
            INSERT INTO Equipment (Name, Category, DailyRate, Quantity, Description, IsAvailable) VALUES
            ('Экскаватор JCB 3CX', 'Строительная техника', 8500, 2, 'Колёсный экскаватор-погрузчик', 1),
            ('Генератор 10 кВт', 'Электрооборудование', 1200, 5, 'Дизельный генератор', 1),
            ('Леса строительные (комплект)', 'Строительное оборудование', 450, 10, 'Комплект на 100 м²', 1),
            ('Бетономешалка 200л', 'Строительное оборудование', 350, 8, 'Электрическая бетономешалка', 1),
            ('Перфоратор Bosch', 'Инструмент', 280, 15, 'Профессиональный перфоратор', 1);
            """);
    }

    public static UserSession? Authenticate(string login, string password) =>
        AuthService.Login(login, password);

    public static List<EquipmentItem> GetEquipment() => LoadEquipment(null);

    /// <summary>READ + SEARCH — загрузка списка с опциональным поиском.</summary>
    public static List<EquipmentItem> LoadEquipment(string? searchQuery)
    {
        var items = new List<EquipmentItem>();

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        var sql = """
            SELECT Id, Name, Category, DailyRate, Quantity, Description, IsAvailable
            FROM Equipment
            """;

        if (!string.IsNullOrWhiteSpace(searchQuery))
            sql += " WHERE Name LIKE @q OR Category LIKE @q OR Description LIKE @q";

        sql += " ORDER BY Category, Name";

        using var command = new SqliteCommand(sql, connection);
        if (!string.IsNullOrWhiteSpace(searchQuery))
            command.Parameters.AddWithValue("@q", $"%{searchQuery.Trim()}%");

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(MapEquipment(reader));
        }

        return items;
    }

    public static EquipmentItem? GetEquipmentById(int id)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            SELECT Id, Name, Category, DailyRate, Quantity, Description, IsAvailable
            FROM Equipment WHERE Id = @id
            """, connection);

        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapEquipment(reader) : null;
    }

    private static EquipmentItem MapEquipment(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Category = reader.GetString(2),
        DailyRate = reader.GetDecimal(3),
        Quantity = reader.GetInt32(4),
        Description = reader.IsDBNull(5) ? "" : reader.GetString(5),
        IsAvailable = reader.GetInt32(6) == 1
    };

    public static void UpdateEquipment(int id, string name, string category, decimal dailyRate, int quantity, string description, bool isAvailable)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            UPDATE Equipment
            SET Name = @name, Category = @category, DailyRate = @rate,
                Quantity = @qty, Description = @desc, IsAvailable = @available
            WHERE Id = @id
            """, connection);

        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@category", category);
        command.Parameters.AddWithValue("@rate", dailyRate);
        command.Parameters.AddWithValue("@qty", quantity);
        command.Parameters.AddWithValue("@desc", description);
        command.Parameters.AddWithValue("@available", isAvailable ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public static void DeactivateEquipment(int equipmentId)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            UPDATE Equipment SET IsAvailable = 0 WHERE Id = @id
            """, connection);

        command.Parameters.AddWithValue("@id", equipmentId);
        command.ExecuteNonQuery();
    }

    public static List<RentalRecord> GetRentals(int? userId = null)
    {
        var rentals = new List<RentalRecord>();

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        var query = """
            SELECT r.Id, u.FullName, e.Name, r.StartDate, r.EndDate, r.TotalCost, r.Status
            FROM Rentals r
            JOIN Users u ON u.Id = r.UserId
            JOIN Equipment e ON e.Id = r.EquipmentId
            """;

        if (userId.HasValue)
            query += " WHERE r.UserId = @userId";

        query += " ORDER BY r.StartDate DESC";

        using var command = new SqliteCommand(query, connection);
        if (userId.HasValue)
            command.Parameters.AddWithValue("@userId", userId.Value);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rentals.Add(new RentalRecord
            {
                Id = reader.GetInt32(0),
                UserName = reader.GetString(1),
                EquipmentName = reader.GetString(2),
                StartDate = DateTime.Parse(reader.GetString(3)),
                EndDate = DateTime.Parse(reader.GetString(4)),
                TotalCost = reader.GetDecimal(5),
                Status = reader.GetString(6)
            });
        }

        return rentals;
    }

    public static bool CreateRental(int userId, int equipmentId, DateTime startDate, DateTime endDate)
    {
        if (endDate < startDate)
            return false;

        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            decimal dailyRate;
            int quantity;

            using (var rateCmd = new SqliteCommand("""
                SELECT DailyRate, Quantity, IsAvailable FROM Equipment WHERE Id = @id
                """, connection, transaction))
            {
                rateCmd.Parameters.AddWithValue("@id", equipmentId);
                using var reader = rateCmd.ExecuteReader();
                if (!reader.Read() || reader.GetInt32(2) != 1)
                    return false;

                dailyRate = reader.GetDecimal(0);
                quantity = reader.GetInt32(1);
            }

            var days = (endDate.Date - startDate.Date).Days + 1;
            if (days < 1)
                days = 1;

            var activeCount = ScalarInt(connection, """
                SELECT COUNT(*) FROM Rentals
                WHERE EquipmentId = @equipmentId AND Status = 'active'
                """, transaction, ("@equipmentId", equipmentId));

            if (activeCount >= quantity)
                return false;

            var totalCost = dailyRate * days;

            using (var insertCmd = new SqliteCommand("""
                INSERT INTO Rentals (UserId, EquipmentId, StartDate, EndDate, TotalCost, Status)
                VALUES (@userId, @equipmentId, @start, @end, @cost, 'active')
                """, connection, transaction))
            {
                insertCmd.Parameters.AddWithValue("@userId", userId);
                insertCmd.Parameters.AddWithValue("@equipmentId", equipmentId);
                insertCmd.Parameters.AddWithValue("@start", startDate.Date.ToString("O"));
                insertCmd.Parameters.AddWithValue("@end", endDate.Date.ToString("O"));
                insertCmd.Parameters.AddWithValue("@cost", totalCost);
                insertCmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            return false;
        }
    }

    public static void AddEquipment(string name, string category, decimal dailyRate, int quantity, string description)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            INSERT INTO Equipment (Name, Category, DailyRate, Quantity, Description, IsAvailable)
            VALUES (@name, @category, @rate, @qty, @desc, 1)
            """, connection);

        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@category", category);
        command.Parameters.AddWithValue("@rate", dailyRate);
        command.Parameters.AddWithValue("@qty", quantity);
        command.Parameters.AddWithValue("@desc", description);
        command.ExecuteNonQuery();
    }

    public static void DeleteEquipment(int equipmentId)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("DELETE FROM Equipment WHERE Id = @id", connection);
        command.Parameters.AddWithValue("@id", equipmentId);
        command.ExecuteNonQuery();
    }

    public static void CompleteRental(int rentalId)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            UPDATE Rentals SET Status = 'completed' WHERE Id = @id
            """, connection);

        command.Parameters.AddWithValue("@id", rentalId);
        command.ExecuteNonQuery();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    private static int ScalarInt(SqliteConnection connection, string sql, SqliteTransaction? transaction = null, (string, object)? param = null)
    {
        using var command = new SqliteCommand(sql, connection, transaction);
        if (param.HasValue)
            command.Parameters.AddWithValue(param.Value.Item1, param.Value.Item2);

        return Convert.ToInt32(command.ExecuteScalar());
    }
}
