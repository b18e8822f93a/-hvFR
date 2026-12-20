using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Azure.Communication.Email;

namespace MvcHv.Models;

public class PortalOptions
{
    public bool RequireNhsEmail { get; set; } = true;
}

public class LoginViewModel
{
    public string Email { get; set; } = "";
    public string? Error { get; set; }
    public bool RequireNhsEmail { get; set; } = true;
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
    public string UserId { get; set; } = "";
    public string Action { get; set; } = "";
}

public static class PortalAuth
{
    private const int MaxAttempts = 5;
    private static readonly ConcurrentDictionary<string, PinChallenge> Challenges = new();
    private static readonly object AuditLock = new();
    private static byte[] _userIdKey = [];

    // The email address is only ever used transiently; everything stored or logged uses this keyed hash instead.
    // Uses Portal:UserIdKey when configured, otherwise a random key persisted in keyDirectory.
    public static void Configure(string? configuredKey, string keyDirectory)
    {
        if (!string.IsNullOrEmpty(configuredKey))
        {
            _userIdKey = System.Text.Encoding.UTF8.GetBytes(configuredKey);
            return;
        }

        Directory.CreateDirectory(keyDirectory);
        var path = Path.Combine(keyDirectory, "user-id.key");
        if (!File.Exists(path)) File.WriteAllBytes(path, RandomNumberGenerator.GetBytes(32));
        _userIdKey = File.ReadAllBytes(path);
    }

    public static string UserId(this string email) =>
        Convert.ToHexString(HMACSHA256.HashData(_userIdKey, System.Text.Encoding.UTF8.GetBytes(email)))[..32];

    public static string Normalise(this string? email) => (email ?? "").Trim().ToLowerInvariant();

    public static string EmailDomain(this string email) => email[(email.IndexOf('@') + 1)..];

    public static bool IsNhsEmail(this string email) =>
        email.IndexOf('@') > 0 && email.EndsWith(".nhs", StringComparison.Ordinal);

    public static string IssuePin(this string email)
    {
        var pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        Challenges[email.UserId()] = new PinChallenge { Pin = pin, ExpiresUtc = DateTime.UtcNow.AddMinutes(10) };
        return pin;
    }

    public static bool CheckPin(this string email, string? pin)
    {
        var id = email.UserId();
        if (!Challenges.TryGetValue(id, out var challenge)) return false;
        if (challenge.ExpiresUtc < DateTime.UtcNow || ++challenge.Attempts > MaxAttempts)
        {
            Challenges.TryRemove(id, out _);
            return false;
        }
        var ok = CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(challenge.Pin),
            System.Text.Encoding.UTF8.GetBytes(pin?.Trim() ?? ""));
        if (ok) Challenges.TryRemove(id, out _);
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
