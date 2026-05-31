using System.Security.Cryptography;
using System.Text;

namespace RentalEquipmentSystem.Security;

/// <summary>
/// Генерация соли, хэширование и проверка пароля (HMAC-SHA512).
/// Пароль в БД не хранится — только PasswordHash и PasswordSalt.
/// </summary>
public static class PasswordHasher
{
    public static void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512();
        passwordSalt = hmac.Key;
        passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
    }

    public static bool VerifyPasswordHash(string password, byte[] storedHash, byte[] storedSalt)
    {
        using var hmac = new HMACSHA512(storedSalt);
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return computedHash.SequenceEqual(storedHash);
    }
}
