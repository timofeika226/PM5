namespace RentalEquipmentSystem.Security;

/// <summary>
/// Генерация случайного CAPTCHA-кода.
/// </summary>
public static class CaptchaGenerator
{
    private const string AllowedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string GenerateCode(int length = 5)
    {
        var random = Random.Shared;
        var chars = new char[length];
        for (int i = 0; i < length; i++)
            chars[i] = AllowedChars[random.Next(AllowedChars.Length)];
        return new string(chars);
    }
}
