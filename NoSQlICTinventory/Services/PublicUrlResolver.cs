using Microsoft.AspNetCore.Http;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Resolves public base URL for QR codes and external links.
/// Uses PublicBaseUrl config if set, otherwise derives from current request.
/// </summary>
public class PublicUrlResolver
{
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PublicUrlResolver(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Gets the public base URL (scheme + host + path base).
    /// Returns PublicBaseUrl if configured, otherwise derives from current request.
    /// </summary>
    public string GetBaseUrl()
    {
        var publicBaseUrl = _configuration["PublicBaseUrl"];
        if (!string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            // Remove trailing slash
            return publicBaseUrl.TrimEnd('/');
        }

        // Fallback to current request
        var request = _httpContextAccessor.HttpContext?.Request;
        if (request == null)
        {
            return "https://localhost:5001"; // Default fallback
        }

        var scheme = request.Scheme;
        var host = request.Host.Value;
        var pathBase = request.PathBase.Value;

        return $"{scheme}://{host}{pathBase}".TrimEnd('/');
    }

    /// <summary>
    /// Builds an absolute URL from a relative path.
    /// </summary>
    public string BuildAbsoluteUrl(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return GetBaseUrl();
        }

        // Ensure path starts with /
        if (!relativePath.StartsWith("/"))
        {
            relativePath = "/" + relativePath;
        }

        return $"{GetBaseUrl()}{relativePath}";
    }
}


