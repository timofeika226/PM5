namespace RentalEquipmentSystem.Services;

/// <summary>
/// Учёт неудачных попыток входа, CAPTCHA и блокировка.
/// </summary>
public static class LoginSecurityService
{
    public const int CaptchaAfterFailures = 2;
    public const int LockAfterFailures = 3;
    public const int LockDurationMinutes = 15;

    private static readonly Dictionary<string, LoginAttemptState> Attempts = new(StringComparer.OrdinalIgnoreCase);

    private sealed class LoginAttemptState
    {
        public int FailedCount { get; set; }
        public DateTime? LockedUntil { get; set; }
    }

    public static bool IsLocked(string login, out DateTime? lockedUntil, out int remainingMinutes)
    {
        lockedUntil = null;
        remainingMinutes = 0;

        if (string.IsNullOrWhiteSpace(login))
            return false;

        if (!Attempts.TryGetValue(login.Trim(), out var state) || state.LockedUntil == null)
            return false;

        if (DateTime.Now >= state.LockedUntil.Value)
        {
            state.FailedCount = 0;
            state.LockedUntil = null;
            return false;
        }

        lockedUntil = state.LockedUntil;
        remainingMinutes = (int)Math.Ceiling((state.LockedUntil.Value - DateTime.Now).TotalMinutes);
        return true;
    }

    public static bool IsCaptchaRequired(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return false;

        return Attempts.TryGetValue(login.Trim(), out var state)
               && state.FailedCount >= CaptchaAfterFailures
               && state.LockedUntil == null;
    }

    public static int GetFailedCount(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return 0;

        return Attempts.TryGetValue(login.Trim(), out var state) ? state.FailedCount : 0;
    }

    public static void RecordFailure(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return;

        var key = login.Trim();
        if (!Attempts.TryGetValue(key, out var state))
        {
            state = new LoginAttemptState();
            Attempts[key] = state;
        }

        if (state.LockedUntil != null && DateTime.Now < state.LockedUntil.Value)
            return;

        state.FailedCount++;

        if (state.FailedCount >= LockAfterFailures)
            state.LockedUntil = DateTime.Now.AddMinutes(LockDurationMinutes);
    }

    public static void Reset(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return;

        Attempts.Remove(login.Trim());
    }
}
