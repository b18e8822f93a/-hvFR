using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Azure.Communication.Email;

namespace MvcHv.Areas.Portal.Models;

public class LoginViewModel
{
    public string Email { get; set; } = "";
    public string? Error { get; set; }
}

public class VerifyViewModel
{
    public string Email { get; set; } = "";
    public string Pin { get; set; } = "";
    public string? Error { get; set; }
}

public class PinChallenge
{
    public string Pin { get; set; } = "";
    public DateTime ExpiresUtc { get; set; }
    public int Attempts { get; set; }
}

public class AuditEntry
{
    public DateTime TimeUtc { get; set; }
    public string Email { get; set; } = "";
    public string Action { get; set; } = "";
}

public static class PortalAuth
{
    private const int MaxAttempts = 5;
    private static readonly ConcurrentDictionary<string, PinChallenge> Challenges = new();
    private static readonly object AuditLock = new();

    public static string Normalise(this string? email) => (email ?? "").Trim().ToLowerInvariant();

    public static bool IsNhsEmail(this string email) =>
        email.IndexOf('@') > 0 && email.EndsWith(".nhs", StringComparison.Ordinal);

    public static string IssuePin(this string email)
    {
        var pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        Challenges[email] = new PinChallenge { Pin = pin, ExpiresUtc = DateTime.UtcNow.AddMinutes(10) };
        return pin;
    }

    public static bool CheckPin(this string email, string? pin)
    {
        if (!Challenges.TryGetValue(email, out var challenge)) return false;
        if (challenge.ExpiresUtc < DateTime.UtcNow || ++challenge.Attempts > MaxAttempts)
        {
            Challenges.TryRemove(email, out _);
            return false;
        }
        var ok = CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(challenge.Pin),
            System.Text.Encoding.UTF8.GetBytes(pin?.Trim() ?? ""));
        if (ok) Challenges.TryRemove(email, out _);
        return ok;
    }

    // Returns false when Azure Email isn't configured (e.g. local dev) so the caller can fall back to logging.
    public static bool SendPin(this IConfiguration config, string email, string pin)
    {
        var connectionString = config["Email:ConnectionString"];
        var sender = config["Email:SenderAddress"];
        if (string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(sender)) return false;

        new EmailClient(connectionString).Send(
            Azure.WaitUntil.Started,
            sender,
            email,
            "Your portal sign-in PIN",
            $"Your PIN is {pin}. It expires in 10 minutes.");
        return true;
    }

    public static void Record(this AuditEntry entry, string contentRoot)
    {
        var path = Path.Combine(contentRoot, "App_Data", "portal-audit.jsonl");
        lock (AuditLock)
        {
            File.AppendAllText(path, JsonSerializer.Serialize(entry) + Environment.NewLine);
        }
    }
}
