using Microsoft.Data.Sqlite;
using RentalEquipmentSystem.Data;
using RentalEquipmentSystem.Models;
using RentalEquipmentSystem.Security;

namespace RentalEquipmentSystem.Services;

/// <summary>
/// Сервис авторизации пользователей.
/// </summary>
public static class AuthService
{
    /// <summary>
    /// Вход в систему с учётом CAPTCHA и блокировки.
    /// </summary>
    public static LoginResult TryLogin(string login, string password, string? captchaInput, string? expectedCaptcha)
    {
        var trimmedLogin = login.Trim();

        if (LoginSecurityService.IsLocked(trimmedLogin, out _, out var lockMinutes))
        {
            return new LoginResult
            {
                Status = LoginStatus.Locked,
                FailedAttempts = LoginSecurityService.GetFailedCount(trimmedLogin),
                RemainingLockMinutes = lockMinutes
            };
        }

        if (LoginSecurityService.IsCaptchaRequired(trimmedLogin))
        {
            if (string.IsNullOrWhiteSpace(captchaInput) ||
                string.IsNullOrWhiteSpace(expectedCaptcha) ||
                !string.Equals(captchaInput.Trim(), expectedCaptcha, StringComparison.OrdinalIgnoreCase))
            {
                LoginSecurityService.RecordFailure(trimmedLogin);
                return BuildFailureResult(trimmedLogin, LoginStatus.CaptchaInvalid);
            }
        }

        var session = Login(trimmedLogin, password);
        if (session == null)
        {
            LoginSecurityService.RecordFailure(trimmedLogin);
            return BuildFailureResult(trimmedLogin, LoginStatus.InvalidCredentials);
        }

        LoginSecurityService.Reset(trimmedLogin);
        return new LoginResult
        {
            Status = LoginStatus.Success,
            Session = session,
            FailedAttempts = 0,
            CaptchaRequired = false
        };
    }

    private static LoginResult BuildFailureResult(string login, LoginStatus status)
    {
        if (LoginSecurityService.IsLocked(login, out _, out var lockMinutes))
        {
            return new LoginResult
            {
                Status = LoginStatus.Locked,
                FailedAttempts = LoginSecurityService.GetFailedCount(login),
                RemainingLockMinutes = lockMinutes,
                CaptchaRequired = false
            };
        }

        return new LoginResult
        {
            Status = status,
            FailedAttempts = LoginSecurityService.GetFailedCount(login),
            CaptchaRequired = LoginSecurityService.IsCaptchaRequired(login)
        };
    }

    /// <summary>
    /// Вход в систему: поиск пользователя в БД и проверка пароля через PasswordHasher.
    /// </summary>
    public static UserSession? Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            return null;

        using var connection = new SqliteConnection(DatabaseInitializer.ConnectionString);
        connection.Open();

        using var command = new SqliteCommand("""
            SELECT u.Id, u.Login, u.FullName, u.PasswordHash, u.PasswordSalt, u.RoleId, r.Name, u.IsActive
            FROM Users u
            JOIN Roles r ON r.Id = u.RoleId
            WHERE u.Login = @login
            """, connection);

        command.Parameters.AddWithValue("@login", login.Trim());

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        if (reader.GetInt32(7) != 1)
            return null;

        var storedHash = (byte[])reader["PasswordHash"];
        var storedSalt = (byte[])reader["PasswordSalt"];

        // Пароль не сравнивается с открытым текстом — только хэш
        if (!PasswordHasher.VerifyPasswordHash(password, storedHash, storedSalt))
            return null;

        return new UserSession
        {
            Id = reader.GetInt32(0),
            Login = reader.GetString(1),
            FullName = reader.GetString(2),
            RoleId = reader.GetInt32(5),
            RoleName = reader.GetString(6)
        };
    }
}
