namespace RentalEquipmentSystem.Models;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    Locked,
    CaptchaInvalid
}

public sealed class LoginResult
{
    public LoginStatus Status { get; init; }
    public UserSession? Session { get; init; }
    public int FailedAttempts { get; init; }
    public int RemainingLockMinutes { get; init; }
    public bool CaptchaRequired { get; init; }
}
