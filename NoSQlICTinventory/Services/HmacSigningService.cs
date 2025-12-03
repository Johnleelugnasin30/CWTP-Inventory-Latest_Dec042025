using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Service for generating and verifying HMAC signatures for action links (approve/return/etc.).
/// Prevents tampering and replay attacks using nonces and expiration.
/// </summary>
public class HmacSigningService
{
    private readonly string _secretKey;
    private readonly ConcurrentDictionary<string, DateTime> _usedNonces = new();
    private readonly Timer _cleanupTimer;
    private readonly ILogger<HmacSigningService>? _logger;

    public HmacSigningService(IConfiguration configuration, ILogger<HmacSigningService>? logger = null)
    {
        _logger = logger;
        // Derive key from app secret or use default (should be in appsettings)
        _secretKey = configuration["Security:HmacSecretKey"] 
            ?? configuration["AppSecret"] 
            ?? "CHANGE_THIS_IN_PRODUCTION_USE_STRONG_RANDOM_KEY";
        
        if (_secretKey == "CHANGE_THIS_IN_PRODUCTION_USE_STRONG_RANDOM_KEY")
        {
            _logger?.LogWarning("Using default HMAC secret key. Change this in production!");
        }

        // Cleanup used nonces every hour
        _cleanupTimer = new Timer(CleanupExpiredNonces, null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
    }

    /// <summary>
    /// Generate a signed action link with expiration and nonce.
    /// </summary>
    /// <param name="action">Action type (e.g., "approve", "return")</param>
    /// <param name="id">Resource ID</param>
    /// <param name="expirationMinutes">Expiration in minutes (default 60)</param>
    /// <returns>Signed token string</returns>
    public string GenerateSignedToken(string action, string id, int expirationMinutes = 60)
    {
        var nonce = Guid.NewGuid().ToString("N");
        var exp = DateTimeOffset.UtcNow.AddMinutes(expirationMinutes).ToUnixTimeSeconds();
        
        // Format: action:id:exp:nonce
        var payload = $"{action}:{id}:{exp}:{nonce}";
        var signature = ComputeHmac(payload);
        
        // Return: payload:signature
        return $"{payload}:{signature}";
    }

    /// <summary>
    /// Verify a signed token and check for replay attacks.
    /// </summary>
    /// <param name="token">Signed token</param>
    /// <param name="expectedAction">Expected action type</param>
    /// <returns>Parsed token data if valid, null otherwise</returns>
    public SignedTokenData? VerifyToken(string token, string expectedAction)
    {
        if (string.IsNullOrEmpty(token))
        {
            _logger?.LogWarning("Empty token provided");
            return null;
        }

        var parts = token.Split(':');
        if (parts.Length != 5) // action:id:exp:nonce:signature
        {
            _logger?.LogWarning("Invalid token format");
            return null;
        }

        var action = parts[0];
        var id = parts[1];
        var expStr = parts[2];
        var nonce = parts[3];
        var signature = parts[4];

        // Verify action matches
        if (!string.Equals(action, expectedAction, StringComparison.OrdinalIgnoreCase))
        {
            _logger?.LogWarning("Token action mismatch: expected {Expected}, got {Actual}", expectedAction, action);
            return null;
        }

        // Check expiration
        if (!long.TryParse(expStr, out var exp))
        {
            _logger?.LogWarning("Invalid expiration in token");
            return null;
        }

        var expDateTime = DateTimeOffset.FromUnixTimeSeconds(exp);
        if (expDateTime < DateTimeOffset.UtcNow)
        {
            _logger?.LogWarning("Token expired at {Expiration}", expDateTime);
            return null;
        }

        // Check for replay (nonce already used)
        if (_usedNonces.ContainsKey(nonce))
        {
            _logger?.LogWarning("Token nonce already used (replay attack detected): {Nonce}", nonce);
            return null;
        }

        // Verify signature
        var payload = $"{action}:{id}:{expStr}:{nonce}";
        var expectedSignature = ComputeHmac(payload);
        
        if (!string.Equals(signature, expectedSignature, StringComparison.Ordinal))
        {
            _logger?.LogWarning("Token signature mismatch");
            return null;
        }

        // Mark nonce as used (expires when token expires)
        _usedNonces.TryAdd(nonce, expDateTime.DateTime);

        return new SignedTokenData
        {
            Action = action,
            Id = id,
            Expiration = expDateTime.DateTime,
            Nonce = nonce
        };
    }

    private string ComputeHmac(string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToBase64String(hash);
    }

    private void CleanupExpiredNonces(object? state)
    {
        var now = DateTime.UtcNow;
        var keysToRemove = new List<string>();

        foreach (var kvp in _usedNonces)
        {
            if (kvp.Value < now)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        foreach (var key in keysToRemove)
        {
            _usedNonces.TryRemove(key, out _);
        }
    }

    public class SignedTokenData
    {
        public string Action { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public DateTime Expiration { get; set; }
        public string Nonce { get; set; } = string.Empty;
    }
}

