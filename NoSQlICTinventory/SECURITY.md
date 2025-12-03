# Security Hardening Documentation

This document outlines the security defenses implemented in the ICT Inventory System and how to verify each feature.

## Table of Contents

1. [Authentication & Sessions](#authentication--sessions)
2. [Rate Limiting & Lockout](#rate-limiting--lockout)
3. [CSRF Protection](#csrf-protection)
4. [Security Headers](#security-headers)
5. [QR Code Security](#qr-code-security)
6. [Borrow/Return Integrity](#borrowreturn-integrity)
7. [Email Security](#email-security)
8. [File Upload Security](#file-upload-security)
9. [Audit Logging](#audit-logging)
10. [Production Guards](#production-guards)
11. [Mock vs Cloud Mode](#mock-vs-cloud-mode)

---

## Authentication & Sessions

### Implemented Features

1. **Production Startup Guard**: Application fails to start if default admin credentials (`admin`/`admin123`) are detected in production.
2. **Cookie Security**:
   - `HttpOnly`: Prevents JavaScript access
   - `Secure`: Sent only over HTTPS (in production)
   - `SameSite=Lax`: CSRF protection
   - Reduced TTL: 2 hours (down from 24)
   - Sliding expiration: Session extends on activity
   - Cookie regeneration on privilege change (role/status)

3. **Password Rotation**: On first admin login, force password change (to be implemented in UI).

### Verification

```bash
# Check cookie settings in browser DevTools
# Application > Cookies > .ICTInventory.Auth
# Verify: HttpOnly=✓, Secure=✓, SameSite=Lax

# Test production guard
# Set environment to Production
# Ensure default admin password is changed
# Application should fail to start with error message
```

### Acceptance Test

- **Test**: Attempt to login with default credentials in production
- **Expected**: Application startup fails with clear error message
- **Test**: Check cookie attributes in browser
- **Expected**: HttpOnly, Secure (in HTTPS), SameSite=Lax

---

## Rate Limiting & Lockout

### Implemented Features

1. **Per-IP and Per-User Rate Limiting**:
   - Login attempts: 5 attempts / 5 minutes → 10 minute lockout
   - OTP requests: 5 requests / 5 minutes → 10 minute lockout
   - OTP verification: 5 attempts / 5 minutes → 10 minute lockout

2. **Thread-Safe Implementation**: Uses `ConcurrentDictionary` with TTL-based cleanup.

### Verification

```bash
# Test rate limiting
# 1. Attempt 6 login attempts with wrong password
# 2. Verify lockout message appears
# 3. Wait 10 minutes or check lockout expiration time
```

### Acceptance Test

- **Test**: Exceed 5 login attempts within 5 minutes
- **Expected**: Lockout message with expiration time
- **Test**: Wait for lockout period
- **Expected**: Can login again after lockout expires

---

## CSRF Protection

### Implemented Features

1. **Antiforgery Tokens**: All POST Razor handlers should use `@Html.AntiForgeryToken()` and `[ValidateAntiForgeryToken]` attribute.

### Verification

```bash
# Test CSRF protection
# 1. Open browser DevTools > Network
# 2. Submit a form without antiforgery token
# 3. Verify 400/403 error
```

### Acceptance Test

- **Test**: Tamper POST request to remove antiforgery token
- **Expected**: 400 Bad Request or 403 Forbidden

**Note**: Ensure all POST handlers in `Pages/**/*.cshtml.cs` include:
```csharp
[ValidateAntiForgeryToken]
public async Task<IActionResult> OnPostAsync() { ... }
```

And in `.cshtml`:
```html
@Html.AntiForgeryToken()
```

---

## Security Headers

### Implemented Features

1. **HSTS**: Strict-Transport-Security header (production only)
2. **X-Frame-Options**: DENY (prevents clickjacking)
3. **X-Content-Type-Options**: nosniff (prevents MIME sniffing)
4. **Referrer-Policy**: no-referrer
5. **Content-Security-Policy**: Restricts resource loading
6. **X-XSS-Protection**: 1; mode=block

### Verification

```bash
# Check headers in browser DevTools
# Network > Response Headers
# Verify all security headers are present
```

### Acceptance Test

- **Test**: Check HTTP response headers
- **Expected**: All security headers present with correct values

---

## QR Code Security

### Implemented Features

1. **HMAC Signing Service**: Action links (approve/return) use HMAC signatures with:
   - Expiration (default 60 minutes)
   - Nonce (prevents replay attacks)
   - SHA-256 HMAC

2. **QR Code Content**: Contains only opaque IDs (no PII or logic).

### Verification

```bash
# Test HMAC token
# 1. Generate signed token for action
# 2. Verify token works before expiration
# 3. Reuse token after first use
# 4. Verify token is rejected (nonce already used)
```

### Acceptance Test

- **Test**: Reuse a signed action link after first use
- **Expected**: Rejected with "nonce already used" error
- **Test**: Use expired token
- **Expected**: Rejected with expiration error

---

## Borrow/Return Integrity

### Implemented Features

1. **Transaction Safety**: `BorrowingService.ApproveAsync` should use Firestore transactions to:
   - Check no existing open borrow for same asset
   - Verify stock ≥ 1
   - Decrement stock atomically
   - Make operation idempotent

2. **Return Processing**: Requires staff role/PIN, increments stock transactionally.

### Verification

```bash
# Test double-approve
# 1. Approve same borrow request twice rapidly
# 2. Verify only one succeeds
# 3. Verify stock is decremented only once
```

### Acceptance Test

- **Test**: Two rapid approvals on same asset
- **Expected**: One succeeds, one fails gracefully; stock never underflows

**Note**: Transaction implementation needs to be added to `BorrowingService.ApproveAsync`.

---

## Email Security

### Implemented Features

1. **Email Logging**: `EmailLogService` tracks:
   - Success/failure
   - Error messages
   - Template type
   - User ID and Request ID

2. **Admin Dashboard**: Widget for failed emails with resend action (to be implemented).

### Verification

```bash
# Test email logging
# 1. Send email (OTP, approval, etc.)
# 2. Check Firestore collection "emailLogs"
# 3. Verify log entry created
```

### Acceptance Test

- **Test**: Simulate SMTP failure
- **Expected**: Email log shows failure with error message
- **Test**: Check admin dashboard
- **Expected**: Failed emails visible with resend option

---

## File Upload Security

### Implemented Features

1. **Magic Byte Validation**: Validates file signatures (not just extension)
2. **Denied File Types**: SVG, EXE, BAT, CMD, PS1, SH, DLL, JS, HTML, PHP, ASP, ASPX
3. **Size Limit**: 2 MB maximum (reduced from 5MB)
4. **Image Resizing**: Resized to max 1024x1024px
5. **EXIF Stripping**: Metadata automatically removed when creating new Bitmap
6. **Randomized Filenames**: No user input in filenames

### Verification

```bash
# Test file upload security
# 1. Upload SVG file → Should be rejected
# 2. Upload file with wrong extension (e.g., .jpg with PNG magic bytes) → Should be rejected
# 3. Upload oversized file (>2MB) → Should be rejected
# 4. Upload valid image → Should be processed (resized, EXIF stripped)
```

### Acceptance Test

- **Test**: Upload SVG file
- **Expected**: Rejected with security error
- **Test**: Upload file with mismatched extension/signature
- **Expected**: Rejected with "signature mismatch" error
- **Test**: Upload valid image
- **Expected**: Processed, resized, EXIF stripped, randomized filename

---

## Audit Logging

### Implemented Features

1. **Enhanced Audit Service**: Records:
   - Actor ID (who)
   - Timestamp (when)
   - Action type (what)
   - Target collection and ID
   - Field diffs (no PII)

2. **IP Address & User Agent**: Logged in `LoginHistoryService`.

### Verification

```bash
# Test audit logging
# 1. Perform action (create, update, delete)
# 2. Check Firestore collection "auditLogs"
# 3. Verify log entry with all fields
```

### Acceptance Test

- **Test**: Edit a product
- **Expected**: Audit log shows who/when/what with field diffs
- **Test**: Soft delete an item
- **Expected**: Audit log shows deletion with reason

**Note**: Field diff tracking needs to be enhanced in `AuditService.LogAsync`.

---

## Production Guards

### Implemented Features

1. **Default Admin Check**: Fails startup if default credentials exist in production.
2. **Admin Key Rotation**: Admin key stored as hash only; rotation invalidates old key.

### Verification

```bash
# Test production guard
# 1. Set environment to Production
# 2. Ensure admin password is still "admin123"
# 3. Start application
# 4. Verify startup fails with error
```

### Acceptance Test

- **Test**: Deploy with default admin credentials
- **Expected**: Application fails to start with clear error message

---

## Mock vs Cloud Mode

### Implemented Features

1. **Mode Badge**: Display Mock/Cloud mode in header (to be implemented in layout).
2. **Mock Mode Behavior**: Disables external email sends; simulates logs.

### Verification

```bash
# Test mode badge
# 1. Check header for mode indicator
# 2. Toggle between Mock and Cloud mode
# 3. Verify badge updates
```

### Acceptance Test

- **Test**: Toggle config between Mock and Cloud
- **Expected**: Badge changes, external sends disabled in Mock

---

## Quick Security Checklist

- [x] Production startup guard for default credentials
- [x] Cookie security (HttpOnly, Secure, SameSite)
- [x] Rate limiting for login/OTP
- [x] Security headers (HSTS, CSP, XFO, etc.)
- [x] HMAC signing for action links
- [x] File upload security (magic bytes, size limits, EXIF stripping)
- [x] Email logging
- [x] Enhanced audit logging
- [ ] Transaction safety in borrow/return (needs implementation)
- [ ] CSRF tokens on all POST handlers (needs verification)
- [ ] Mode badge in header (needs UI implementation)
- [ ] Admin password rotation UI (needs implementation)
- [ ] Failed email resend in admin dashboard (needs implementation)

---

## Configuration

### Required appsettings.json Settings

```json
{
  "Security": {
    "HmacSecretKey": "CHANGE_THIS_IN_PRODUCTION_USE_STRONG_RANDOM_KEY"
  },
  "Admin": {
    "KeyHash": "BCRYPT_HASH_OF_ADMIN_KEY"
  },
  "AllowDefaultAdmin": false
}
```

### Environment Variables

- `ASPNETCORE_ENVIRONMENT`: Set to `Production` for production guards

---

## Security Best Practices

1. **Never commit secrets** to source control
2. **Rotate admin keys** regularly
3. **Monitor audit logs** for suspicious activity
4. **Review failed email logs** regularly
5. **Keep dependencies updated** for security patches
6. **Use HTTPS** in production
7. **Regular security audits** of codebase

---

## Reporting Security Issues

If you discover a security vulnerability, please report it responsibly:
1. Do not create public issues
2. Contact the development team directly
3. Provide detailed information about the vulnerability
4. Allow time for fixes before public disclosure

---

## References

- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
- [ASP.NET Core Security](https://docs.microsoft.com/en-us/aspnet/core/security/)
- [Firestore Security Rules](https://firebase.google.com/docs/firestore/security/get-started)





