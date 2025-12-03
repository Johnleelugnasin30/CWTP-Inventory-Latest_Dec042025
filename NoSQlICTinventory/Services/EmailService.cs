using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Hosting;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class EmailService
{
    private readonly EmailSettings _settings;
    private readonly IWebHostEnvironment? _environment;
    private readonly EmailLogService? _emailLogService;
    private readonly ServiceModeOptions? _serviceMode;

    public EmailService(IOptions<EmailSettings> options, IWebHostEnvironment? environment = null, EmailLogService? emailLogService = null, ServiceModeOptions? serviceMode = null)
    {
        _settings = options.Value;
        _environment = environment;
        _emailLogService = emailLogService;
        _serviceMode = serviceMode;
    }

    public async Task SendOtpAsync(string recipient, string code, string? userId = null)
    {
        // Skip actual email send in mock mode
        if (_serviceMode?.UseMockData == true)
        {
            await (_emailLogService?.LogEmailAsync("OTP", recipient, true, userId: userId) ?? Task.CompletedTask);
            return;
        }

        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 30000
            };

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = "🔐 Your Verification Code - ICT Inventory System",
                Body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #2D7A4F 0%, #1B4965 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .otp-box {{ background: white; border: 3px solid #2D7A4F; border-radius: 10px; padding: 20px; text-align: center; margin: 20px 0; }}
        .otp-code {{ font-size: 32px; font-weight: bold; color: #2D7A4F; letter-spacing: 5px; }}
        .footer {{ text-align: center; margin-top: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>🔐 Verification Code</h2>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>Your one-time verification code is:</p>
            <div class=""otp-box"">
                <div class=""otp-code"">{code}</div>
            </div>
            <p><strong>⚠️ Important:</strong> This code will expire in 5 minutes. Do not share this code with anyone.</p>
            <p>If you did not request this code, please ignore this email.</p>
            <div class=""footer"">
                <p>CWTP Asset Inventory System</p>
                <p>This is an automated message. Please do not reply.</p>
            </div>
        </div>
    </div>
</body>
</html>",
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
            await (_emailLogService?.LogEmailAsync("OTP", recipient, true, userId: userId) ?? Task.CompletedTask);
        }
        catch (SmtpException ex)
        {
            await (_emailLogService?.LogEmailAsync("OTP", recipient, false, ex.Message, userId) ?? Task.CompletedTask);
            throw new Exception($"SMTP Error: {ex.Message}. Please check your email settings.", ex);
        }
        catch (Exception ex)
        {
            await (_emailLogService?.LogEmailAsync("OTP", recipient, false, ex.Message, userId) ?? Task.CompletedTask);
            throw new Exception($"Error sending email: {ex.Message}", ex);
        }
    }

    public async Task SendApprovalEmailAsync(string recipient, string userName = "", DateTime? registrationDate = null, string role = "user")
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            string displayName = string.IsNullOrEmpty(userName) ? recipient.Split('@')[0] : userName.Split('@')[0];
            string registrationInfo = registrationDate.HasValue 
                ? $"You registered on {registrationDate.Value:MMMM dd, yyyy 'at' HH:mm}." 
                : "Thank you for your registration.";
            string roleDescription = role.ToLower() == "admin" 
                ? "You have been granted <strong>Administrator</strong> privileges, which allows you to manage users, products, and system settings." 
                : "You have been granted <strong>User</strong> access, which allows you to view and manage inventory items.";

            string subject = "🎉 Account Approved - Welcome to ICT Inventory System";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #2D7A4F 0%, #1e5a3a 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .header p {{ margin: 10px 0 0 0; opacity: 0.9; }}
        .content {{ padding: 30px; }}
        .greeting {{ font-size: 18px; color: #2D7A4F; margin-bottom: 20px; }}
        .info-box {{ background-color: #e8f5e9; border-left: 4px solid #2D7A4F; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box strong {{ color: #2D7A4F; }}
        .button-container {{ text-align: center; margin: 30px 0; }}
        .button {{ display: inline-block; background: linear-gradient(135deg, #2D7A4F 0%, #1e5a3a 100%); color: white; padding: 14px 35px; text-decoration: none; border-radius: 5px; font-weight: bold; box-shadow: 0 4px 6px rgba(0,0,0,0.1); transition: transform 0.2s; }}
        .button:hover {{ transform: translateY(-2px); box-shadow: 0 6px 8px rgba(0,0,0,0.15); }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
        .footer p {{ margin: 5px 0; }}
        .highlight {{ background-color: #fff3cd; padding: 2px 6px; border-radius: 3px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>✅ Account Approved</h2>
            <p>Welcome to ICT Inventory System</p>
        </div>
        <div class=""content"">
            <div class=""greeting"">
                <p>Dear <strong>{displayName}</strong>,</p>
            </div>
            
            <p>We are pleased to inform you that your account registration has been <span class=""highlight""><strong>approved</strong></span> by the system administrator.</p>
            
            <div class=""info-box"">
                <p style=""margin: 0 0 10px 0;""><strong>Account Details:</strong></p>
                <p style=""margin: 5px 0;"">📧 Email: <strong>{recipient}</strong></p>
                <p style=""margin: 5px 0;"">👤 Role: {roleDescription}</p>
                <p style=""margin: 5px 0; font-size: 14px; color: #666;"">📅 {registrationInfo}</p>
            </div>
            
            <p><strong>What's Next?</strong></p>
            <p>You can now log in to the ICT Inventory System using your registered email address and password. Once logged in, you'll be able to:</p>
            <ul style=""margin: 15px 0; padding-left: 25px;"">
                <li>View and search inventory items</li>
                <li>Access product details via QR codes</li>
                <li>{(role.ToLower() == "admin" ? "Manage users, products, and system settings" : "Track inventory status")}</li>
            </ul>
            
            <div class=""button-container"">
                <a href=""#"" class=""button"">🚀 Access Your Account</a>
            </div>
            
            <p style=""margin-top: 30px; padding-top: 20px; border-top: 1px solid #dee2e6;"">
                If you have any questions, need assistance, or forgot your password, please don't hesitate to contact the system administrator.
            </p>
            
            <p style=""margin-top: 20px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
            <p style=""margin-top: 10px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} ICT Inventory System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send approval email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendBorrowApprovalEmailAsync(string recipient, string productName, string? reason = null, DateTime? dueDate = null, string? qrCodeUrl = null, string? baseUrl = null)
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            string subject = "✅ Borrowing Request Approved - ICT Inventory System";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #2D7A4F 0%, #1e5a3a 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .info-box {{ background-color: #e8f5e9; border-left: 4px solid #2D7A4F; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box strong {{ color: #2D7A4F; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>✅ Request Approved</h2>
            <p>Your borrowing request has been approved</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>We are pleased to inform you that your borrowing request has been <strong>approved</strong> by the administrator.</p>
            
            <div class=""info-box"">
                <p style=""margin: 0 0 10px 0;""><strong>Approved Item:</strong></p>
                <p style=""margin: 5px 0; font-size: 18px;"">📦 <strong>{productName}</strong></p>
                {(string.IsNullOrEmpty(reason) ? "" : $"<p style=\"margin: 5px 0;\"><strong>Your Reason:</strong> {reason}</p>")}
                {(dueDate.HasValue ? $"<p style=\"margin: 5px 0;\"><strong>Due Date:</strong> {dueDate.Value:yyyy-MM-dd HH:mm}</p>" : "")}
            </div>
            
                {(string.IsNullOrEmpty(qrCodeUrl) ? "" : $@"
            <div class=""info-box"" style=""text-align: center; margin: 20px 0; padding: 20px; background-color: #f0f9ff; border-left: 4px solid #0284c7;"">
                <p style=""margin: 0 0 15px 0; font-size: 18px;""><strong style=""color: #0284c7;"">📱 Your QR Code (Automatically Generated)</strong></p>
                <p style=""margin: 5px 0 15px 0; color: #475569;"">Your QR code has been automatically generated and is ready for download. Please download and keep this QR code. You'll need it when returning the item.</p>
                {(string.IsNullOrEmpty(baseUrl) ? $@"<img src=""{qrCodeUrl}"" alt=""QR Code"" style=""max-width: 300px; width: 100%; border: 3px solid #2D7A4F; border-radius: 8px; padding: 10px; background: white; margin: 10px 0; box-shadow: 0 4px 15px rgba(0,0,0,0.1);"" />" : $@"<img src=""{baseUrl.TrimEnd('/')}{qrCodeUrl}"" alt=""QR Code"" style=""max-width: 300px; width: 100%; border: 3px solid #2D7A4F; border-radius: 8px; padding: 10px; background: white; margin: 10px 0; box-shadow: 0 4px 15px rgba(0,0,0,0.1);"" />")}
                <div style=""margin: 20px 0;"">
                    <a href=""{(string.IsNullOrEmpty(baseUrl) ? qrCodeUrl : baseUrl.TrimEnd('/') + qrCodeUrl)}"" download=""QRCode_{productName.Replace(" ", "_").Replace("/", "_")}_{DateTime.Now:yyyyMMdd}.png"" style=""display: inline-block; background: linear-gradient(135deg, #2D7A4F 0%, #1e5a3a 100%); color: white; padding: 14px 28px; text-decoration: none; border-radius: 6px; font-weight: bold; font-size: 16px; box-shadow: 0 4px 15px rgba(45, 122, 79, 0.3); transition: all 0.3s ease;"">⬇️ Download QR Code Now</a>
                </div>
                <p style=""margin: 15px 0 0 0; font-size: 13px; color: #64748b;""><strong>Tip:</strong> You can also right-click the image above and select ""Save Image As"" to save it to your device. The QR code is also available in your ""My Borrows"" section in the system.</p>
            </div>
            ")}
            
            <p><strong>Next Steps:</strong></p>
            <ul style=""margin: 15px 0; padding-left: 25px;"">
                <li>Please contact the administrator to arrange item pickup</li>
                <li>Bring a valid ID for verification</li>
                <li>Sign the borrowing agreement upon receiving the item</li>
                <li>Return the item in good condition by {(dueDate.HasValue ? dueDate.Value.ToString("yyyy-MM-dd HH:mm") : "the agreed date")}</li>
            </ul>
            
            <p>If you have any questions, please contact the system administrator.</p>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            // Attach QR code if available
            if (!string.IsNullOrEmpty(qrCodeUrl) && _environment != null)
            {
                try
                {
                    // Get the full path to the QR code file
                    string qrCodePath;
                    if (qrCodeUrl.StartsWith("/"))
                    {
                        // If it's a relative path, get the physical path from wwwroot
                        qrCodePath = Path.Combine(_environment.WebRootPath, qrCodeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    }
                    else
                    {
                        qrCodePath = qrCodeUrl;
                    }

                    if (File.Exists(qrCodePath))
                    {
                        var attachment = new Attachment(qrCodePath, MediaTypeNames.Image.Png)
                        {
                            ContentId = "QRCode"
                        };
                        if (attachment.ContentDisposition != null)
                        {
                            attachment.ContentDisposition.FileName = $"QRCode_{productName?.Replace(" ", "_")?.Replace("/", "_") ?? "product"}.png";
                            attachment.ContentDisposition.DispositionType = DispositionTypeNames.Attachment;
                        }
                        message.Attachments.Add(attachment);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to attach QR code to email: {ex.Message}");
                    // Continue without attachment - not critical
                }
            }

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send borrow approval email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendBorrowRejectionEmailAsync(string recipient, string productName, string? rejectionReason = null)
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            string subject = "❌ Borrowing Request Not Available - ICT Inventory System";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #dc3545 0%, #c82333 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .info-box {{ background-color: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box strong {{ color: #856404; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>❌ Request Not Available</h2>
            <p>Item is currently not available for borrowing</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>We regret to inform you that your borrowing request for the following item cannot be approved at this time:</p>
            
            <div class=""info-box"">
                <p style=""margin: 0 0 10px 0;""><strong>Requested Item:</strong></p>
                <p style=""margin: 5px 0; font-size: 18px;"">📦 <strong>{productName}</strong></p>
                {(string.IsNullOrEmpty(rejectionReason) ? "<p style=\"margin: 5px 0;\">The item is currently not available for borrowing. It may be already borrowed by another user, under maintenance, or marked as broken.</p>" : $"<p style=\"margin: 5px 0;\"><strong>Reason:</strong> {rejectionReason}</p>")}
            </div>
            
            <p><strong>What you can do:</strong></p>
            <ul style=""margin: 15px 0; padding-left: 25px;"">
                <li>Check back later when the item becomes available</li>
                <li>Contact the administrator for more information</li>
                <li>Request a different similar item if available</li>
            </ul>
            
            <p>We apologize for any inconvenience. If you have any questions, please contact the system administrator.</p>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send borrow rejection email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendPasswordResetEmailAsync(string recipient, string otp)
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            string subject = "🔐 Password Reset Request - ICT Inventory System";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .otp-box {{ background-color: #f0f0f0; border: 2px dashed #667eea; padding: 20px; margin: 20px 0; border-radius: 8px; text-align: center; }}
        .otp-code {{ font-size: 32px; font-weight: bold; color: #667eea; letter-spacing: 5px; font-family: 'Courier New', monospace; }}
        .info-box {{ background-color: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>🔐 Password Reset</h2>
            <p>Your verification code is ready</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>We received a request to reset your password for your ICT Inventory System account.</p>
            
            <div class=""otp-box"">
                <p style=""margin: 0 0 10px 0; color: #666;"">Your verification code:</p>
                <div class=""otp-code"">{otp}</div>
            </div>
            
            <div class=""info-box"">
                <p style=""margin: 0; color: #856404;"">
                    <strong>⚠️ Important:</strong> This code will expire in 5 minutes. 
                    Do not share this code with anyone. If you did not request a password reset, please ignore this email.
                </p>
            </div>
            
            <p><strong>Next Steps:</strong></p>
            <ol style=""margin: 15px 0; padding-left: 25px;"">
                <li>Go to the password reset page</li>
                <li>Enter your email address</li>
                <li>Enter the verification code above</li>
                <li>Create your new password</li>
            </ol>
            
            <p>If you have any questions or concerns, please contact the system administrator.</p>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send password reset email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendBorrowReminderEmailAsync(string recipient, string productName, DateTime dueDate)
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            var daysUntilDue = (dueDate - DateTime.UtcNow).Days;
            var urgencyLevel = daysUntilDue <= 1 ? "URGENT" : daysUntilDue <= 3 ? "IMPORTANT" : "REMINDER";

            string subject = $"⏰ {urgencyLevel}: Return Reminder - {productName}";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .info-box {{ background-color: #fff3cd; border-left: 4px solid #ffc107; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box.urgent {{ background-color: #f8d7da; border-left-color: #dc3545; }}
        .info-box strong {{ color: #856404; }}
        .info-box.urgent strong {{ color: #721c24; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>⏰ Return Reminder</h2>
            <p>Your borrowed item is due soon</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>This is a friendly reminder that you have a borrowed item that is due for return.</p>
            
            <div class=""info-box {(daysUntilDue <= 1 ? "urgent" : "")}"">
                <p style=""margin: 0 0 10px 0;""><strong>Borrowed Item:</strong></p>
                <p style=""margin: 5px 0; font-size: 18px;"">📦 <strong>{productName}</strong></p>
                <p style=""margin: 5px 0;""><strong>Due Date:</strong> {dueDate:yyyy-MM-dd HH:mm}</p>
                <p style=""margin: 5px 0;""><strong>Days Remaining:</strong> {daysUntilDue} day(s)</p>
            </div>
            
            <p><strong>Please remember to:</strong></p>
            <ul style=""margin: 15px 0; padding-left: 25px;"">
                <li>Return the item in good condition</li>
                <li>Return it on or before the due date</li>
                <li>Contact the administrator if you need to extend the borrowing period</li>
            </ul>
            
            {(daysUntilDue <= 1 ? "<p style=\"color: #dc3545; font-weight: bold;\">⚠️ URGENT: This item is due today or has passed the due date. Please return it immediately.</p>" : "")}
            
            <p>If you have any questions, please contact the system administrator.</p>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send borrow reminder email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendReturnConfirmationEmailAsync(string recipient, string productName)
    {
        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            string subject = "✅ Item Return Confirmed - ICT Inventory System";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #10b981 0%, #059669 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .info-box {{ background-color: #d1fae5; border-left: 4px solid #10b981; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box strong {{ color: #059669; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>✅ Return Confirmed</h2>
            <p>Your item return has been processed</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>We are pleased to confirm that your item return has been successfully processed by the administrator.</p>
            
            <div class=""info-box"">
                <p style=""margin: 0 0 10px 0;""><strong>Returned Item:</strong></p>
                <p style=""margin: 5px 0; font-size: 18px;"">📦 <strong>{productName}</strong></p>
                <p style=""margin: 5px 0;""><strong>Return Date:</strong> {DateTime.Now:yyyy-MM-dd HH:mm}</p>
            </div>
            
            <p><strong>Thank you for:</strong></p>
            <ul style=""margin: 15px 0; padding-left: 25px;"">
                <li>Returning the item in good condition</li>
                <li>Following the borrowing guidelines</li>
                <li>Using the ICT Inventory System</li>
            </ul>
            
            <p>You can now borrow other items if needed. If you have any questions, please contact the system administrator.</p>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send return confirmation email to {recipient}: {ex.Message}");
            throw;
        }
    }

    public async Task SendAccountDeletionEmailAsync(string recipient, string? reason = null)
    {
        // Skip actual email send in mock mode
        if (_serviceMode?.UseMockData == true)
        {
            await (_emailLogService?.LogEmailAsync("Account Deletion", recipient, true) ?? Task.CompletedTask);
            return;
        }

        try
        {
            using var smtp = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 30000
            };

            string subject = "⚠️ Account Deleted - ICT Inventory System";
            string reasonSection = string.IsNullOrWhiteSpace(reason) 
                ? "<p>Your account has been deleted by an administrator.</p>"
                : $@"
            <div class=""info-box"">
                <p style=""margin: 0 0 10px 0;""><strong>Reason for deletion:</strong></p>
                <p style=""margin: 5px 0;"">{System.Web.HttpUtility.HtmlEncode(reason)}</p>
            </div>";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; line-height: 1.6; color: #333; margin: 0; padding: 0; background-color: #f4f4f4; }}
        .container {{ max-width: 600px; margin: 20px auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background: linear-gradient(135deg, #ef4444 0%, #dc2626 100%); color: white; padding: 30px 20px; text-align: center; }}
        .header h2 {{ margin: 0; font-size: 24px; }}
        .content {{ padding: 30px; }}
        .info-box {{ background-color: #fee2e2; border-left: 4px solid #ef4444; padding: 15px; margin: 20px 0; border-radius: 4px; }}
        .info-box strong {{ color: #dc2626; }}
        .footer {{ background-color: #f8f9fa; padding: 20px; text-align: center; color: #666; font-size: 12px; border-top: 1px solid #dee2e6; }}
        .warning {{ background-color: #fef3c7; border-left: 4px solid #f59e0b; padding: 15px; margin: 20px 0; border-radius: 4px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h2>⚠️ Account Deleted</h2>
            <p>Your account has been removed from the system</p>
        </div>
        <div class=""content"">
            <p>Dear User,</p>
            <p>We are writing to inform you that your account has been deleted from the ICT Inventory Management System.</p>
            
            {reasonSection}
            
            <div class=""warning"">
                <p style=""margin: 0;""><strong>⚠️ Important:</strong> You will no longer be able to access the system or borrow items. If you believe this was done in error, please contact the system administrator immediately.</p>
            </div>
            
            <p style=""margin-top: 30px;"">
                Best regards,<br>
                <strong>ICT Inventory System Team</strong>
            </p>
        </div>
        <div class=""footer"">
            <p><strong>ICT Inventory Management System</strong></p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.Sender, _settings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(recipient);

            await smtp.SendMailAsync(message);
            await (_emailLogService?.LogEmailAsync("Account Deletion", recipient, true) ?? Task.CompletedTask);
        }
        catch (Exception ex)
        {
            await (_emailLogService?.LogEmailAsync("Account Deletion", recipient, false, ex.Message) ?? Task.CompletedTask);
            Console.WriteLine($"Failed to send account deletion email to {recipient}: {ex.Message}");
            throw;
        }
    }
}

