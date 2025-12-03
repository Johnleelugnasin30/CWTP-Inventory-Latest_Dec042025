using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;

namespace NoSQlICTinventory.Services;

[SupportedOSPlatform("windows")]
public class QrCodeService
{
    private readonly IWebHostEnvironment _environment;
    private readonly QrCodeSecurityService? _securityService;
    private readonly PublicUrlResolver? _urlResolver;
    private const string QrDirectory = "qr";
    private const string ProductsQrSubdir = "products";
    private const string BorrowsQrSubdir = "borrows";

    public QrCodeService(IWebHostEnvironment environment, QrCodeSecurityService? securityService = null, PublicUrlResolver? urlResolver = null)
    {
        _environment = environment;
        _securityService = securityService;
        _urlResolver = urlResolver;
    }

    public string GenerateQrCode(string productId, string qrData, string? productImageUrl = null, string productName = "", string productDescription = "")
    {
        return GenerateQrCode(productId, qrData, productImageUrl, productName, productDescription, null);
    }

    public string GenerateQrCode(string productId, string qrData, string? productImageUrl = null, string productName = "", string productDescription = "", string? action = null, bool useSignedUrl = false, bool includeOfflineData = false)
    {
        // Create QR directory structure if it doesn't exist
        string productsQrPath = Path.Combine(_environment.WebRootPath, QrDirectory, ProductsQrSubdir);
        if (!Directory.Exists(productsQrPath))
        {
            Directory.CreateDirectory(productsQrPath);
        }

        // Build relative path for product QR - use /QR/Asset/{id}
        string relativePath = $"/QR/Asset/{Uri.EscapeDataString(productId)}";
        
        // Generate signed token if requested (long-lived for products)
        string qrDataUrl;
        if (useSignedUrl && _securityService != null)
        {
            // Generate signed URL
            string signedUrl = _securityService.GenerateSignedQrUrl(relativePath, productId, "product");
            // Extract token from signed URL
            var uri = new Uri(signedUrl, UriKind.RelativeOrAbsolute);
            var query = uri.Query;
            string signedToken = "";
            if (query.Contains("token="))
            {
                var tokenParam = query.Split('&').FirstOrDefault(p => p.StartsWith("token="));
                if (tokenParam != null)
                {
                    signedToken = tokenParam.Substring(6); // Remove "token="
                }
            }
            
            // Build absolute URL with signed token
            if (_urlResolver != null)
            {
                qrDataUrl = _urlResolver.BuildAbsoluteUrl($"{relativePath}&token={Uri.EscapeDataString(signedToken)}");
            }
            else
            {
                qrDataUrl = $"{relativePath}&token={Uri.EscapeDataString(signedToken)}";
            }
        }
        else
        {
            // No signing - use plain URL
            if (_urlResolver != null)
            {
                qrDataUrl = _urlResolver.BuildAbsoluteUrl(relativePath);
            }
            else
            {
                qrDataUrl = relativePath;
            }
        }

        // Include offline data if requested
        if (includeOfflineData && _securityService != null)
        {
            var metadata = new Dictionary<string, object>
            {
                ["name"] = productName,
                ["description"] = productDescription,
                ["imageUrl"] = productImageUrl ?? ""
            };
            var offlineData = _securityService.GenerateOfflineQrData(productId, "product", metadata);
            // Append offline data as additional parameter
            qrDataUrl += qrDataUrl.Contains("?") ? "&" : "?";
            qrDataUrl += $"offline={Uri.EscapeDataString(offlineData.Split('?').LastOrDefault() ?? "")}";
        }
        
        // Generate QR code with higher ECC level for better error correction when embedding image
        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrDataUrl, QRCodeGenerator.ECCLevel.H);
        
        // Generate QR code as PNG bytes (larger size - 30 pixels per module)
        PngByteQRCode pngQrCode = new PngByteQRCode(qrCodeData);
        byte[] qrCodeBytes = pngQrCode.GetGraphic(30);
        
        // Convert PNG bytes to Bitmap for image embedding
        Bitmap qrBitmap;
        using (MemoryStream ms = new MemoryStream(qrCodeBytes))
        {
            qrBitmap = new Bitmap(ms);
        }
        
        // If product image exists, embed it in the center of QR code
        if (!string.IsNullOrEmpty(productImageUrl) && File.Exists(Path.Combine(_environment.WebRootPath, productImageUrl.TrimStart('/'))))
        {
            string imagePath = Path.Combine(_environment.WebRootPath, productImageUrl.TrimStart('/'));
            Bitmap productImage = new Bitmap(imagePath);
            
            try
            {
                // Resize product image to fit in QR code center (about 20% of QR code size)
                int qrSize = qrBitmap.Width;
                int iconSize = (int)(qrSize * 0.2); // 20% of QR code size
                
                Bitmap resizedImage = new Bitmap(productImage, new Size(iconSize, iconSize));
                
                try
                {
                    // Calculate center position for embedding image
                    int x = (qrBitmap.Width - iconSize) / 2;
                    int y = (qrBitmap.Height - iconSize) / 2;
                    
                    // Draw the product image in the center of QR code
                    using (Graphics g = Graphics.FromImage(qrBitmap))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                        g.DrawImage(resizedImage, x, y, iconSize, iconSize);
                    }
                }
                finally
                {
                    resizedImage.Dispose();
                }
            }
            finally
            {
                productImage.Dispose();
            }
        }
        
        // Save to file in products subdirectory
        string fileName = $"{productId}.png";
        string filePath = Path.Combine(productsQrPath, fileName);
        
        try
        {
            qrBitmap.Save(filePath, ImageFormat.Png);
        }
        finally
        {
            qrBitmap.Dispose();
            qrGenerator.Dispose();
        }
        
        // Return URL path
        return $"/{QrDirectory}/{fileName}";
    }

    public string GenerateBorrowRequestQrCode(string requestId, string productId, string productName, DateTime borrowDate, DateTime dueDate, string? productImageUrl = null, string? action = null, bool useSignedUrl = false, bool includeOfflineData = false)
    {
        // Create QR directory structure if it doesn't exist
        string borrowsQrPath = Path.Combine(_environment.WebRootPath, QrDirectory, BorrowsQrSubdir);
        if (!Directory.Exists(borrowsQrPath))
        {
            Directory.CreateDirectory(borrowsQrPath);
        }

        // Build relative path for borrow QR - use /QR/Borrow/{id}
        string relativePath = $"/QR/Borrow/{Uri.EscapeDataString(requestId)}";
        
        // Generate signed token if requested (expires in 7 days for borrows)
        string qrDataUrl;
        if (useSignedUrl && _securityService != null)
        {
            // Borrow QR codes expire in 7 days (configurable)
            int expirationDays = 7;
            int expirationMinutes = expirationDays * 24 * 60;
            string signedUrl = _securityService.GenerateSignedQrUrl(relativePath, requestId, "borrow", expirationMinutes);
            // Extract token from signed URL
            var uri = new Uri(signedUrl, UriKind.RelativeOrAbsolute);
            var query = uri.Query;
            string signedToken = "";
            if (query.Contains("token="))
            {
                var tokenParam = query.Split('&').FirstOrDefault(p => p.StartsWith("token="));
                if (tokenParam != null)
                {
                    signedToken = tokenParam.Substring(6); // Remove "token="
                }
            }
            
            // Build absolute URL with signed token
            if (_urlResolver != null)
            {
                qrDataUrl = _urlResolver.BuildAbsoluteUrl($"{relativePath}&token={Uri.EscapeDataString(signedToken)}");
            }
            else
            {
                qrDataUrl = $"{relativePath}&token={Uri.EscapeDataString(signedToken)}";
            }
        }
        else
        {
            // No signing - use plain URL
            if (_urlResolver != null)
            {
                qrDataUrl = _urlResolver.BuildAbsoluteUrl(relativePath);
            }
            else
            {
                qrDataUrl = relativePath;
            }
        }

        // Include offline data if requested
        if (includeOfflineData && _securityService != null)
        {
            var metadata = new Dictionary<string, object>
            {
                ["productName"] = productName,
                ["productId"] = productId,
                ["borrowDate"] = borrowDate.ToString("yyyy-MM-dd HH:mm"),
                ["dueDate"] = dueDate.ToString("yyyy-MM-dd HH:mm"),
                ["imageUrl"] = productImageUrl ?? ""
            };
            var offlineData = _securityService.GenerateOfflineQrData(requestId, "borrow", metadata);
            // Append offline data as additional parameter
            qrDataUrl += qrDataUrl.Contains("?") ? "&" : "?";
            qrDataUrl += $"offline={Uri.EscapeDataString(offlineData.Split('?').LastOrDefault() ?? "")}";
        }
        
        // Generate QR code with higher ECC level
        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrDataUrl, QRCodeGenerator.ECCLevel.H);
        
        // Generate QR code as PNG bytes
        PngByteQRCode pngQrCode = new PngByteQRCode(qrCodeData);
        byte[] qrCodeBytes = pngQrCode.GetGraphic(30);
        
        // Convert PNG bytes to Bitmap
        Bitmap qrBitmap;
        using (MemoryStream ms = new MemoryStream(qrCodeBytes))
        {
            qrBitmap = new Bitmap(ms);
        }
        
        // If product image exists, embed it in the center
        if (!string.IsNullOrEmpty(productImageUrl) && File.Exists(Path.Combine(_environment.WebRootPath, productImageUrl.TrimStart('/'))))
        {
            string imagePath = Path.Combine(_environment.WebRootPath, productImageUrl.TrimStart('/'));
            Bitmap productImage = new Bitmap(imagePath);
            
            try
            {
                int qrSize = qrBitmap.Width;
                int iconSize = (int)(qrSize * 0.2);
                
                Bitmap resizedImage = new Bitmap(productImage, new Size(iconSize, iconSize));
                
                try
                {
                    int x = (qrBitmap.Width - iconSize) / 2;
                    int y = (qrBitmap.Height - iconSize) / 2;
                    
                    using (Graphics g = Graphics.FromImage(qrBitmap))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                        g.DrawImage(resizedImage, x, y, iconSize, iconSize);
                    }
                }
                finally
                {
                    resizedImage.Dispose();
                }
            }
            finally
            {
                productImage.Dispose();
            }
        }
        
        // Save to file in borrows subdirectory
        string fileName = $"{requestId}.png";
        string filePath = Path.Combine(borrowsQrPath, fileName);
        
        try
        {
            qrBitmap.Save(filePath, ImageFormat.Png);
        }
        finally
        {
            qrBitmap.Dispose();
            qrGenerator.Dispose();
        }
        
        // Return URL path
        return $"/{QrDirectory}/{fileName}";
    }

    public void DeleteQrCode(string qrUrl)
    {
        if (string.IsNullOrEmpty(qrUrl) || !qrUrl.StartsWith($"/{QrDirectory}/"))
        {
            return;
        }

        string fileName = Path.GetFileName(qrUrl);
        string filePath = Path.Combine(_environment.WebRootPath, QrDirectory, fileName);
        
        if (File.Exists(filePath))
        {
            try
            {
                File.Delete(filePath);
            }
            catch
            {
                // Ignore deletion errors
            }
        }
    }
}

