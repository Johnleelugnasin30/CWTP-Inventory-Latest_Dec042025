using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;

namespace NoSQlICTinventory.Services;

[SupportedOSPlatform("windows")]
public class ImageUploadService
{
    private readonly IWebHostEnvironment _environment;
    private const string ImagesDirectory = "images/products";
    private const int MaxImageWidth = 1024;
    private const int MaxImageHeight = 1024;
    private const int MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB (reduced from 5MB)
    private const int ThumbnailSize = 200;

    // Magic bytes for image formats (first few bytes of file)
    private static readonly Dictionary<string, byte[][]> MagicBytes = new()
    {
        { ".jpg", new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".jpeg", new[] { new byte[] { 0xFF, 0xD8, 0xFF } } },
        { ".png", new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } } },
        { ".gif", new[] { new byte[] { 0x47, 0x49, 0x46, 0x38, 0x37, 0x61 }, new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 } } },
        { ".webp", new[] { new byte[] { 0x52, 0x49, 0x46, 0x46 } } } // RIFF header
    };

    // Denied file extensions (security risk)
    private static readonly HashSet<string> DeniedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".svg", ".exe", ".bat", ".cmd", ".ps1", ".sh", ".dll", ".js", ".html", ".htm", ".php", ".asp", ".aspx"
    };

    public ImageUploadService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> UploadImageAsync(IFormFile file, string productId)
    {
        if (file == null || file.Length == 0)
        {
            return string.Empty;
        }

        // Validate file extension
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        // Deny dangerous file types
        if (DeniedExtensions.Contains(fileExtension))
        {
            throw new ArgumentException($"File type {fileExtension} is not allowed for security reasons.");
        }

        // Validate allowed extensions
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        if (!allowedExtensions.Contains(fileExtension))
        {
            throw new ArgumentException("Invalid file type. Only image files (JPG, PNG, GIF, WebP) are allowed.");
        }

        // Validate file size (max 2MB)
        if (file.Length > MaxFileSizeBytes)
        {
            throw new ArgumentException($"File size exceeds {MaxFileSizeBytes / (1024 * 1024)}MB limit.");
        }

        // Validate magic bytes (file signature)
        await using var fileStream = file.OpenReadStream();
        var header = new byte[8];
        await fileStream.ReadAsync(header, 0, 8);
        fileStream.Position = 0;

        if (!MagicBytes.TryGetValue(fileExtension, out var validSignatures))
        {
            throw new ArgumentException("Unable to validate file signature.");
        }

        bool isValidSignature = validSignatures.Any(sig => 
            header.Take(sig.Length).SequenceEqual(sig));
        
        if (!isValidSignature)
        {
            throw new ArgumentException("File signature does not match file extension. File may be corrupted or malicious.");
        }

        // Create directory if it doesn't exist
        string imagesPath = Path.Combine(_environment.WebRootPath, ImagesDirectory);
        if (!Directory.Exists(imagesPath))
        {
            Directory.CreateDirectory(imagesPath);
        }

        // Generate unique randomized filename (no user input in filename)
        string randomFileName = $"{Guid.NewGuid():N}{fileExtension}";
        string filePath = Path.Combine(imagesPath, randomFileName);

        // Read image from stream
        using (var memoryStream = new MemoryStream())
        {
            await file.CopyToAsync(memoryStream);
            memoryStream.Position = 0;

            // Load and resize image (this also strips EXIF data)
            using (Bitmap originalImage = new Bitmap(memoryStream))
            {
                // Calculate new dimensions maintaining aspect ratio
                int newWidth = originalImage.Width;
                int newHeight = originalImage.Height;

                if (originalImage.Width > MaxImageWidth || originalImage.Height > MaxImageHeight)
                {
                    double ratioX = (double)MaxImageWidth / originalImage.Width;
                    double ratioY = (double)MaxImageHeight / originalImage.Height;
                    double ratio = Math.Min(ratioX, ratioY);

                    newWidth = (int)(originalImage.Width * ratio);
                    newHeight = (int)(originalImage.Height * ratio);
                }

                // Create resized image (this strips EXIF metadata automatically)
                using (Bitmap resizedImage = new Bitmap(originalImage, newWidth, newHeight))
                {
                    // Save resized image (EXIF data is automatically stripped when creating new Bitmap)
                    ImageFormat format = fileExtension switch
                    {
                        ".png" => ImageFormat.Png,
                        ".gif" => ImageFormat.Gif,
                        ".webp" => ImageFormat.Png, // WebP not directly supported, save as PNG
                        _ => ImageFormat.Jpeg
                    };

                    // Use encoder parameters to ensure no EXIF data
                    var encoder = ImageCodecInfo.GetImageEncoders().FirstOrDefault(e => e.FormatID == format.Guid);
                    var encoderParams = new EncoderParameters(1);
                    encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 85L); // Quality for JPEG

                    if (encoder != null)
                    {
                        resizedImage.Save(filePath, encoder, encoderParams);
                    }
                    else
                    {
                        resizedImage.Save(filePath, format);
                    }
                }
            }
        }

        // Return URL path (filename is randomized, no user input)
        return $"/{ImagesDirectory}/{randomFileName}";
    }

    public void DeleteImage(string imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith($"/{ImagesDirectory}/"))
        {
            return;
        }

        string fileName = Path.GetFileName(imageUrl);
        string filePath = Path.Combine(_environment.WebRootPath, ImagesDirectory, fileName);
        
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

