using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Service for securing QR codes with signatures and expiration timestamps
/// </summary>
public class QrCodeSecurityService
{
    private readonly HmacSigningService _hmacService;
    private readonly ILogger<QrCodeSecurityService>? _logger;
    private readonly int _defaultExpirationMinutes;

    public QrCodeSecurityService(HmacSigningService hmacService, IConfiguration configuration, ILogger<QrCodeSecurityService>? logger = null)
    {
        _hmacService = hmacService;
        _logger = logger;
        _defaultExpirationMinutes = configuration.GetValue<int>("QR:ExpirationMinutes", 365 * 24 * 60); // Default 1 year
    }

    /// <summary>
    /// Generate a signed QR code URL with expiration
    /// </summary>
    public string GenerateSignedQrUrl(string baseUrl, string entityId, string qrType = "product", int? expirationMinutes = null)
    {
        var expMinutes = expirationMinutes ?? _defaultExpirationMinutes;
        var token = _hmacService.GenerateSignedToken($"qr_{qrType}", entityId, expMinutes);
        
        // Encode token in URL-safe format
        var encodedToken = Uri.EscapeDataString(token);
        return $"{baseUrl}?token={encodedToken}";
    }

    /// <summary>
    /// Verify a signed QR code URL and extract entity ID
    /// </summary>
    public QrVerificationResult VerifySignedQrUrl(string url, string expectedQrType = "product")
    {
        try
        {
            var uri = new Uri(url, UriKind.RelativeOrAbsolute);
            var queryString = uri.Query; 
            
            // Parse query string manually
            var queryParams = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(queryString) && queryString.StartsWith("?"))
            {
                var pairs = queryString.Substring(1).Split('&');
                foreach (var pair in pairs)
                {
                    var parts = pair.Split('=', 2);
                    if (parts.Length == 2)
                    {
                        queryParams[Uri.UnescapeDataString(parts[0])] = Uri.UnescapeDataString(parts[1]);
                    }
                }
            }

            if (!queryParams.TryGetValue("token", out var tokenParam) || string.IsNullOrEmpty(tokenParam))
            {
                return new QrVerificationResult
                {
                    IsValid = false,
                    ErrorMessage = "No token found in QR code URL"
                };
            }

            var token = Uri.UnescapeDataString(tokenParam);
            var tokenData = _hmacService.VerifyToken(token, $"qr_{expectedQrType}");

            if (tokenData == null)
            {
                return new QrVerificationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid or expired QR code token"
                };
            }

            return new QrVerificationResult
            {
                IsValid = true,
                EntityId = tokenData.Id,
                QrType = expectedQrType,
                Expiration = tokenData.Expiration
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error verifying QR code URL: {Url}", url);
            return new QrVerificationResult
            {
                IsValid = false,
                ErrorMessage = "Error parsing QR code URL"
            };
        }
    }

    /// <summary>
    /// Generate QR data with embedded product information (for offline support)
    /// </summary>
    public string GenerateOfflineQrData(string entityId, string qrType, Dictionary<string, object>? metadata = null)
    {
        var data = new
        {
            id = entityId,
            type = qrType,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            metadata = metadata ?? new Dictionary<string, object>()
        };

        var json = JsonSerializer.Serialize(data);
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        
        // Create URL with embedded data
        return $"/QR/Offline?data={Uri.EscapeDataString(base64)}";
    }

    /// <summary>
    /// Parse offline QR data
    /// </summary>
    public OfflineQrData? ParseOfflineQrData(string data)
    {
        try
        {
            var decoded = Uri.UnescapeDataString(data);
            var jsonBytes = Convert.FromBase64String(decoded);
            var json = Encoding.UTF8.GetString(jsonBytes);
            
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var parsed = JsonSerializer.Deserialize<OfflineQrData>(json, options);
            
            return parsed;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error parsing offline QR data");
            return null;
        }
    }

    public class QrVerificationResult
    {
        public bool IsValid { get; set; }
        public string? EntityId { get; set; }
        public string? QrType { get; set; }
        public DateTime? Expiration { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class OfflineQrData
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public long Timestamp { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }
}

