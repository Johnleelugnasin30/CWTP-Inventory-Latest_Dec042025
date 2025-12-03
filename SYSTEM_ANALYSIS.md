# NoSQL ICT Inventory System - Comprehensive Analysis

## Executive Summary

The **NoSQL ICT Inventory System** is an ASP.NET Core 8.0 Razor Pages web application designed for managing ICT (Information and Communication Technology) assets. The system uses Google Cloud Firestore as its NoSQL database backend and implements a role-based access control system with three user roles: Admin, Editor, and User.

**Key Characteristics:**
- **Framework:** ASP.NET Core 8.0 (Razor Pages)
- **Database:** Google Cloud Firestore (NoSQL)
- **Authentication:** Cookie-based with OTP verification
- **Architecture:** Service-oriented with dependency injection
- **Deployment:** Supports both production (Firebase) and development (in-memory mock) modes

---

## 1. System Architecture

### 1.1 Technology Stack

| Component | Technology | Version/Package |
|-----------|-----------|----------------|
| **Framework** | ASP.NET Core | 8.0 |
| **Database** | Google Cloud Firestore | 3.13.0 |
| **Authentication** | Google.Apis.Auth | 1.73.0 |
| **Password Hashing** | BCrypt.Net-Next | 4.0.3 |
| **QR Code Generation** | QRCoder | 1.4.3 |
| **UI Framework** | Razor Pages | Built-in |
| **Email** | System.Net.Mail (SMTP) | Built-in |

### 1.2 Architecture Pattern

The system follows a **Service-Oriented Architecture (SOA)** with clear separation of concerns:

```
┌─────────────────────────────────────────┐
│         Razor Pages (UI Layer)           │
│  (Admin, Editor, User, Account Pages)   │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│         Service Layer                    │
│  (Business Logic & Data Access)         │
│  - UserService                          │
│  - ProductService                       │
│  - BorrowingService                     │
│  - EmailService                         │
│  - OtpService                           │
│  - AuditService                         │
│  - NotificationService                  │
└──────────────┬──────────────────────────┘
               │
┌──────────────▼──────────────────────────┐
│      Data Layer (Firestore)              │
│  Collections: users, products,          │
│  borrowRequests, auditLogs, etc.        │
└─────────────────────────────────────────┘
```

### 1.3 Service Mode Options

The system supports two operational modes:

1. **Production Mode:** Uses Google Cloud Firestore
   - Requires Firebase project ID and service account credentials
   - Persistent data storage
   - Real-time database operations

2. **Mock/Development Mode:** Uses in-memory collections
   - No Firebase connection required
   - Data stored in `ConcurrentDictionary` collections
   - Seeded with sample data for testing
   - Automatically enabled if Firebase configuration is missing

---

## 2. Data Models

### 2.1 Core Entities

#### **AppUser**
- **Purpose:** User accounts and authentication
- **Key Fields:**
  - `Id` (string, GUID)
  - `Email` (string, unique, lowercase)
  - `PasswordHash` (BCrypt hash)
  - `Role` (enum: "user", "admin", "editor")
  - `Status` (enum: "pending", "approved", "rejected")
  - `CreatedAt`, `ApprovedAt`, `LastLoginAt` (timestamps)
  - `Nickname`, `ProfilePictureUrl` (optional profile data)

#### **Product**
- **Purpose:** Inventory items/assets
- **Key Fields:**
  - `Id` (string, GUID)
  - `Name`, `Description`, `Category`
  - `Quantity` (integer, stock count)
  - `ImageUrl`, `QrUrl`, `QrData`
  - `Status` (enum: "available", "borrowed", "broken")
  - `LastUpdatedBy`, `LastUpdatedAt`

#### **BorrowRequest**
- **Purpose:** Borrowing requests and tracking
- **Key Fields:**
  - `Id` (string, GUID)
  - `ProductId`, `ProductName`
  - `UserId`, `UserEmail`
  - `Status` (enum: "pending", "approved", "rejected", "returned", "return_requested")
  - `Reason`, `RejectionReason`
  - `RequestedAt`, `ProcessedAt`, `ReturnDate`
  - `DurationValue`, `DurationUnit` (hours/days/weeks)
  - `BorrowDate`, `DueDate`
  - `QrCodeUrl` (per-request QR code)

#### **LoginHistory**
- **Purpose:** Track user login activity
- **Key Fields:** UserId, Email, IPAddress, Timestamp, UserAgent

#### **AdminMessage**
- **Purpose:** User-to-admin communication
- **Key Fields:** Id, UserId, UserEmail, Subject, Message, Status, CreatedAt, ReadAt

#### **Notification**
- **Purpose:** System notifications
- **Key Fields:** Type, Title, Message, Status, RecipientRole, CreatedAt, ReadAt

#### **AuditLog**
- **Purpose:** System activity audit trail
- **Key Fields:** ActorId, ActionType, TargetCollection, TargetId, Diff, Timestamp

---

## 3. Authentication & Authorization

### 3.1 Authentication Flow

#### **Regular Users:**
1. User enters email and password
2. System validates credentials
3. **OTP Verification Required:**
   - OTP sent via email (6-digit code)
   - Valid for 5 minutes by default
   - "Remember Me" option extends to 3 days
4. User enters OTP
5. Cookie-based session created
6. Redirected to appropriate dashboard

#### **Admin/Editor Users:**
1. User enters email/username and password
2. System detects admin/editor role
3. **Admin Key Required:**
   - Additional security layer
   - Stored as BCrypt hash in `appsettings.json`
   - No OTP required
4. Cookie-based session created
5. Redirected to admin/editor dashboard

### 3.2 Authorization Policies

Defined in `Program.cs`:

| Policy | Description | Claims Required |
|--------|-------------|-----------------|
| `AdminOnly` | Admin-only access | `role: "admin"` |
| `EditorOnly` | Editor-only access | `role: "editor"` |
| `AdminOrEditor` | Admin or Editor | `role: "admin"` OR `role: "editor"` |
| `ApprovedUser` | Approved users only | `status: "approved"` |
| `ApprovedUserOrAdminOrEditor` | Approved users, admins, or editors | `status: "approved"` OR `role: "admin"` OR `role: "editor"` |

### 3.3 User Roles

1. **Admin:**
   - Full system access
   - User management (approve/reject/edit/delete)
   - Product management (CRUD)
   - Borrow request management
   - System configuration
   - Access to all dashboards and reports

2. **Editor:**
   - Limited administrative access
   - Product management
   - Borrow request processing
   - View borrowed items
   - Cannot manage users

3. **User:**
   - View products
   - Create borrow requests
   - View own borrow history
   - Manage profile (nickname, settings)
   - Cannot access admin features

---

## 4. Core Services

### 4.1 UserService
- **Responsibilities:**
  - User CRUD operations
  - User approval/rejection
  - Password management
  - Profile updates
  - Role and status management
- **Key Methods:**
  - `GetByEmailAsync()`, `GetByIdAsync()`
  - `CreateAsync()`, `ApproveAsync()`, `RejectAsync()`
  - `UpdatePasswordAsync()`, `UpdateProfileAsync()`

### 4.2 ProductService
- **Responsibilities:**
  - Product CRUD operations
  - Category-based image assignment
  - Quantity management
  - Status updates
- **Key Methods:**
  - `GetAllAsync()`, `GetAsync()`
  - `CreateAsync()`, `UpdateAsync()`, `DeleteAsync()`

### 4.3 BorrowingService
- **Responsibilities:**
  - Borrow request lifecycle management
  - Request approval/rejection
  - Return processing
  - Duration and date tracking
- **Key Methods:**
  - `CreateRequestAsync()`
  - `ApproveAsync()` (with duration, dates, QR code)
  - `RejectAsync()`, `ProcessReturnAsync()`
  - `GetPendingAsync()`, `GetByUserIdAsync()`

### 4.4 EmailService
- **Responsibilities:**
  - Email notifications via SMTP
  - HTML email templates
  - Multiple email types
- **Email Types:**
  - OTP verification codes
  - Account approval notifications
  - Borrow request approval/rejection
  - Return confirmations
  - Password reset codes
  - Borrow reminders
- **Configuration:** SMTP settings in `appsettings.json`

### 4.5 OtpService
- **Responsibilities:**
  - OTP generation (6-digit codes)
  - OTP validation
  - "Remember Me" functionality (3-day expiration)
  - OTP storage in Firestore or in-memory
- **Security:** OTPs stored as BCrypt hashes

### 4.6 QrCodeService
- **Responsibilities:**
  - QR code generation for products
  - QR code generation for borrow requests
  - QR code file management
- **Library:** QRCoder
- **Storage:** `wwwroot/qr/` directory

### 4.7 NotificationService
- **Responsibilities:**
  - System notification creation
  - Notification retrieval by role/user
  - Read/unread status management
- **Notification Types:**
  - Borrow requests
  - Return requests
  - Editor messages

### 4.8 AuditService
- **Responsibilities:**
  - Activity logging
  - Change tracking
  - Audit trail maintenance
- **Logged Actions:** User actions, product changes, borrow operations

### 4.9 LoginHistoryService
- **Responsibilities:**
  - Login activity recording
  - Login history retrieval
  - IP address and user agent tracking

### 4.10 AdminMessageService
- **Responsibilities:**
  - User-to-admin message handling
  - Message status management
  - Unread message tracking

### 4.11 AdminInitializationService
- **Responsibilities:**
  - Initial admin account creation
  - Admin account synchronization with config
  - Runs on application startup

---

## 5. Key Features

### 5.1 User Management
- **Registration:** Users can register with email and password
- **Approval Workflow:** Admin must approve new registrations
- **Role Management:** Admins can assign roles (user/admin/editor)
- **Profile Management:** Users can set nicknames and profile pictures
- **Password Reset:** Forgot password functionality with OTP

### 5.2 Product Management
- **CRUD Operations:** Full create, read, update, delete
- **Category System:** Products organized by categories
- **Quantity Tracking:** Stock management with quantity field
- **Status Management:** Available, borrowed, broken states
- **Image Management:** Product images with category defaults
- **QR Code Integration:** Automatic QR code generation

### 5.3 Borrowing System
- **Request Creation:** Users can request to borrow items
- **Approval Process:** Admin/Editor approves with duration
- **Duration Management:** Hours, days, or weeks
- **Due Date Tracking:** Automatic due date calculation
- **Return Processing:** Return workflow with stock updates
- **QR Code per Request:** Unique QR code for each borrow
- **Email Notifications:** Automated emails for all borrow events

### 5.4 Security Features
- **Password Hashing:** BCrypt with salt
- **OTP Verification:** Two-factor authentication for users
- **Admin Key:** Additional security for admin/editor login
- **Session Management:** Cookie-based authentication
- **Authorization Policies:** Role-based access control
- **Audit Logging:** Activity tracking

### 5.5 Email System
- **SMTP Integration:** Gmail SMTP configured
- **HTML Templates:** Professional email templates
- **Multiple Email Types:** OTP, approvals, rejections, reminders
- **QR Code Attachments:** QR codes attached to approval emails

### 5.6 QR Code System
- **Product QR Codes:** Generated for each product
- **Borrow Request QR Codes:** Unique QR per borrow request
- **File Storage:** Stored in `wwwroot/qr/` directory
- **QR Data:** Customizable QR code content

---

## 6. Database Structure (Firestore Collections)

### 6.1 Collections

| Collection | Purpose | Key Fields |
|------------|---------|------------|
| `users` | User accounts | Email, Role, Status, PasswordHash |
| `products` | Inventory items | Name, Category, Quantity, Status |
| `borrowRequests` | Borrowing requests | ProductId, UserId, Status, DueDate |
| `loginHistory` | Login logs | UserId, IPAddress, Timestamp |
| `adminMessages` | User messages | UserId, Subject, Message, Status |
| `notifications` | System notifications | Type, RecipientRole, Status |
| `auditLogs` | Audit trail | ActorId, ActionType, TargetId |
| `otpChallenges` | OTP storage | Email, CodeHash, ExpiresAt |

### 6.2 Data Relationships

```
AppUser (1) ────< (Many) BorrowRequest
Product (1) ────< (Many) BorrowRequest
AppUser (1) ────< (Many) LoginHistory
AppUser (1) ────< (Many) AdminMessage
AppUser (1) ────< (Many) AuditLog
```

---

## 7. Configuration

### 7.1 appsettings.json

```json
{
  "Firebase": {
    "ProjectId": "inventorydb-ba961",
    "CredentialPath": "firebase-service-account.json",
    "CredentialJson": null
  },
  "EmailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UseSsl": true,
    "Sender": "email@example.com",
    "SenderName": "ICT Inventory System",
    "Username": "email@example.com",
    "Password": "app_password"
  },
  "Admin": {
    "KeyHash": "$2a$11$..."
  }
}
```

### 7.2 Firebase Setup
- Requires `firebase-service-account.json` file
- Service account with Firestore permissions
- Project ID configuration

---

## 8. Page Structure

### 8.1 Admin Pages (`/Admin/`)
- **Dashboard:** Overview, statistics, pending users/requests
- **Products:** Product management (CRUD)
- **BorrowRequests:** Borrow request management
- **LoginHistory:** User login activity
- **FirebaseTest:** Firebase connection testing

### 8.2 Editor Pages (`/Editor/`)
- **Dashboard:** Editor overview
- **BorrowedItems:** View and manage borrowed items

### 8.3 User Pages (`/User/`)
- **Products:** Browse available products
- **ProductDetail:** Product details and borrow request
- **MyBorrows:** User's borrow history
- **Settings:** Profile management
- **LoginHistory:** User's login history

### 8.4 Account Pages (`/Account/`)
- **Login:** Authentication
- **Logout:** Session termination
- **Registration:** New user signup
- **ForgotPassword:** Password reset initiation
- **ResetPassword:** Password reset completion

### 8.5 Setup Pages (`/Setup/`)
- **InitialAdmin:** First-time admin setup

---

## 9. Security Considerations

### 9.1 Strengths
✅ Password hashing with BCrypt  
✅ OTP verification for regular users  
✅ Admin key protection  
✅ Role-based authorization  
✅ Session management  
✅ Audit logging  
✅ Input validation  

### 9.2 Areas for Improvement
⚠️ **Email credentials in appsettings.json** - Should use environment variables or Azure Key Vault  
⚠️ **Admin key hash in appsettings.json** - Should be in secure storage  
⚠️ **No rate limiting** - OTP requests could be abused  
⚠️ **No CSRF tokens** - Razor Pages has built-in protection, but should verify  
⚠️ **No password complexity requirements** - Should enforce strong passwords  
⚠️ **No account lockout** - Brute force protection needed  

---

## 10. Error Handling

### 10.1 Current Implementation
- Try-catch blocks in service methods
- Console logging for errors
- User-friendly error messages
- Graceful fallback to mock mode if Firebase fails

### 10.2 Areas for Improvement
- Structured logging (Serilog, NLog)
- Error tracking (Application Insights, Sentry)
- Centralized error handling middleware
- Detailed error logging for debugging

---

## 11. Testing & Quality

### 11.1 Current State
- No unit tests found
- No integration tests
- Manual testing likely

### 11.2 Recommendations
- Unit tests for services
- Integration tests for API endpoints
- End-to-end tests for critical flows
- Code coverage metrics

---

## 12. Performance Considerations

### 12.1 Current Implementation
- Singleton services (good for performance)
- In-memory caching for mock mode
- Firestore queries with limits

### 12.2 Potential Optimizations
- Response caching for product listings
- Pagination for large datasets
- Index optimization in Firestore
- Lazy loading for images
- CDN for static assets

---

## 13. Deployment & DevOps

### 13.1 Current Setup
- Development and production configurations
- PowerShell scripts for setup
- Firebase configuration

### 13.2 Recommendations
- CI/CD pipeline (GitHub Actions, Azure DevOps)
- Environment-specific configurations
- Docker containerization
- Health check endpoints
- Monitoring and alerting

---

## 14. Documentation

### 14.1 Existing Documentation
✅ Data Dictionary  
✅ ERD Guidelines  
✅ DFD Guidelines  
✅ Setup guides (Firebase, MySQL, Admin)  
✅ README files  

### 14.2 Additional Documentation Needed
- API documentation
- Deployment guide
- Troubleshooting guide
- User manual
- Developer onboarding guide

---

## 15. Dependencies & Packages

### 15.1 NuGet Packages
- `Google.Cloud.Firestore` (3.13.0) - Firestore database
- `Google.Apis.Auth` (1.73.0) - Google authentication
- `BCrypt.Net-Next` (4.0.3) - Password hashing
- `QRCoder` (1.4.3) - QR code generation
- `System.Drawing.Common` (8.0.0) - Image processing

### 15.2 Framework Dependencies
- ASP.NET Core 8.0
- Razor Pages
- Cookie Authentication
- SMTP (built-in)

---

## 16. System Strengths

1. **Clean Architecture:** Well-organized service layer
2. **Flexible Database:** Supports both Firestore and in-memory modes
3. **Comprehensive Features:** Full inventory management lifecycle
4. **Security Layers:** Multiple authentication mechanisms
5. **Email Integration:** Automated notifications
6. **QR Code System:** Modern asset tracking
7. **Role-Based Access:** Clear permission model
8. **Audit Trail:** Activity logging

---

## 17. Recommendations for Improvement

### 17.1 High Priority
1. **Move secrets to secure storage** (Azure Key Vault, environment variables)
2. **Add rate limiting** for OTP requests
3. **Implement password complexity requirements**
4. **Add account lockout** after failed attempts
5. **Add unit and integration tests**

### 17.2 Medium Priority
1. **Implement structured logging**
2. **Add response caching**
3. **Implement pagination** for large lists
4. **Add health check endpoints**
5. **Create API documentation**

### 17.3 Low Priority
1. **Add Docker support**
2. **Implement CI/CD pipeline**
3. **Add monitoring and alerting**
4. **Optimize Firestore queries**
5. **Add export/import functionality**

---

## 18. Conclusion

The **NoSQL ICT Inventory System** is a well-structured ASP.NET Core application with comprehensive inventory management features. It demonstrates good architectural patterns, security practices, and feature completeness. The system is production-ready with some security enhancements recommended.

**Overall Assessment:**
- **Architecture:** ⭐⭐⭐⭐ (4/5)
- **Security:** ⭐⭐⭐ (3/5)
- **Features:** ⭐⭐⭐⭐⭐ (5/5)
- **Code Quality:** ⭐⭐⭐⭐ (4/5)
- **Documentation:** ⭐⭐⭐⭐ (4/5)

**Recommendation:** The system is suitable for production use after addressing the high-priority security improvements listed above.

---

**Document Generated:** 2024-01-20  
**System Version:** 1.0  
**Framework:** ASP.NET Core 8.0














