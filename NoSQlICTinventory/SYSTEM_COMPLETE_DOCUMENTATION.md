# CWTP Asset Inventory Management System - Complete Documentation

## Table of Contents
1. [System Overview](#system-overview)
2. [Technology Stack](#technology-stack)
3. [Architecture](#architecture)
4. [Project Structure](#project-structure)
5. [Database Models](#database-models)
6. [Services Layer](#services-layer)
7. [Pages & Routing](#pages--routing)
8. [Authentication & Authorization](#authentication--authorization)
9. [Key Features](#key-features)
10. [Workflows](#workflows)
11. [Configuration](#configuration)
12. [Important Implementation Details](#important-implementation-details)

---

## System Overview

**CWTP Asset Inventory Management System** is a comprehensive web-based application for managing ICT (Information and Communication Technology) assets for the "Companion With The Poor" organization. The system enables users to track products, manage borrowing requests, generate QR codes, and maintain detailed audit logs.

### Core Purpose
- Track ICT assets (products) with categories, quantities, and statuses
- Manage borrowing/returning workflows with approval processes
- Generate and scan QR codes for quick product access
- Maintain user accounts with role-based access control
- Provide analytics and reporting dashboards
- Support dual-database architecture (Firestore + MySQL)

### Key Capabilities
- **Product Management**: Create, edit, delete, and categorize products
- **Borrowing System**: Request, approve, reject, and process returns
- **QR Code Integration**: Generate QR codes for products and borrow requests
- **User Management**: Registration, approval, role assignment
- **Analytics**: Dashboard statistics, charts, and reports
- **Audit Trail**: Complete logging of all system actions
- **Email Notifications**: Automated emails for approvals, rejections, returns

---

## Technology Stack

### Backend
- **Framework**: ASP.NET Core 8.0 (Razor Pages)
- **Language**: C# (.NET 8.0)
- **Primary Database**: Google Cloud Firestore (NoSQL)
- **Secondary Database**: MySQL 8.0+ (Relational, for synchronization)
- **ORM**: Entity Framework Core (for MySQL)
- **Authentication**: Cookie-based authentication with claims

### Frontend
- **UI Framework**: Razor Pages with server-side rendering
- **CSS Framework**: Custom CSS with CSS Variables for theming
- **Icons**: Font Awesome 6.4.0
- **Charts**: Chart.js 4.4.0
- **Fonts**: Inter (Google Fonts)
- **JavaScript**: Vanilla JS (no frameworks)

### Third-Party Services
- **Firebase/Firestore**: Primary data storage
- **Email Service**: SMTP-based email sending
- **QR Code Generation**: QRCoder library
- **Password Hashing**: BCrypt.Net

### Development Tools
- **IDE**: Visual Studio / VS Code
- **Version Control**: Git
- **Package Manager**: NuGet

---

## Architecture

### Dual-Database Architecture

The system uses a **dual-database approach**:

1. **Primary: Firestore (NoSQL)**
   - Document-based storage
   - Real-time capabilities
   - Flexible schema
   - Used for all primary operations

2. **Secondary: MySQL (Relational)**
   - Table-based storage
   - Synchronized with Firestore
   - Used for complex queries and reporting
   - Maintains referential integrity

### Synchronization Strategy

The `DualDatabaseService` (`Services/DualDatabaseService.cs`) handles synchronization:
- **Write Operations**: Data is written to Firestore first, then synced to MySQL
- **Read Operations**: Primary reads from Firestore, MySQL used for reporting
- **Fallback**: If MySQL is unavailable, system continues with Firestore only

### Service Mode Options

The system can operate in different modes:
- **Production Mode**: Uses Firestore + MySQL
- **Development Mode**: Can use in-memory mock data
- **Firestore-Only Mode**: If MySQL connection fails

Configuration is controlled via `ServiceModeOptions` (`Models/ServiceModeOptions.cs`).

---

## Project Structure

```
NoSQlICTinventory/
├── Models/                          # Data models
│   ├── AppUser.cs                   # User model
│   ├── Product.cs                   # Product model
│   ├── BorrowRequest.cs             # Borrow request model
│   ├── LoginHistory.cs              # Login tracking
│   ├── AuditLog.cs                  # Audit trail
│   ├── QrScanLog.cs                 # QR scan analytics
│   ├── Notification.cs              # User notifications
│   ├── AdminMessage.cs              # Admin messages
│   ├── EmailSendLog.cs              # Email logging
│   └── MySql/                       # MySQL-specific models
│       ├── MySqlUser.cs
│       ├── MySqlProduct.cs
│       ├── MySqlBorrowRequest.cs
│       └── ...
│
├── Services/                        # Business logic layer
│   ├── UserService.cs               # User management
│   ├── ProductService.cs            # Product management
│   ├── BorrowingService.cs          # Borrow/return logic
│   ├── QrCodeService.cs            # QR code generation
│   ├── QrCodeSecurityService.cs    # QR security (HMAC)
│   ├── QrScanAnalyticsService.cs   # QR scan tracking
│   ├── EmailService.cs              # Email notifications
│   ├── OtpService.cs                # OTP management
│   ├── LoginHistoryService.cs       # Login tracking
│   ├── AuditService.cs              # Audit logging
│   ├── DualDatabaseService.cs       # Firestore/MySQL sync
│   ├── CategoryImageService.cs      # Category images
│   ├── ImageUploadService.cs        # Image handling
│   ├── NotificationService.cs       # Notifications
│   ├── AdminMessageService.cs       # Admin messages
│   ├── EmailLogService.cs           # Email logging
│   ├── RateLimitService.cs          # Rate limiting
│   ├── HmacSigningService.cs        # HMAC signatures
│   ├── AdminInitializationService.cs # Admin setup
│   └── ErrorHandlingMiddleware.cs   # Error handling
│
├── Pages/                           # Razor Pages (UI)
│   ├── Account/                     # Authentication pages
│   │   ├── Login.cshtml             # Login page
│   │   ├── Logout.cshtml            # Logout handler
│   │   ├── ForgotPassword.cshtml    # Password reset
│   │   └── ResetPassword.cshtml     # Password reset form
│   │
│   ├── Admin/                       # Admin-only pages
│   │   ├── Dashboard.cshtml         # Admin dashboard
│   │   ├── Inventory.cshtml         # Product inventory
│   │   ├── BorrowRequests.cshtml    # Borrow/return requests
│   │   ├── Categories.cshtml        # Category management
│   │   ├── Products.cshtml         # Product status page
│   │   ├── Statistics.cshtml       # Analytics & charts
│   │   ├── RecycleBin.cshtml        # Deleted items
│   │   ├── LoginHistory.cshtml      # User login history
│   │   └── Products/                # Product CRUD
│   │       ├── Create.cshtml        # Create product
│   │       └── Edit.cshtml         # Edit product
│   │
│   ├── User/                        # Regular user pages
│   │   ├── Products.cshtml          # Browse products
│   │   ├── ProductDetail.cshtml     # Product details
│   │   ├── MyBorrows.cshtml         # User's borrows
│   │   ├── Profile.cshtml           # User profile
│   │   ├── Settings.cshtml          # User settings
│   │   ├── Dashboard.cshtml         # User dashboard
│   │   └── LoginHistory.cshtml     # User login history
│   │
│   ├── Editor/                      # Editor role pages
│   │   ├── Dashboard.cshtml        # Editor dashboard
│   │   └── BorrowedItems.cshtml     # View borrowed items
│   │
│   ├── QR/                          # QR code pages
│   │   ├── ProductDetail.cshtml     # QR → Product info
│   │   ├── BorrowDetail.cshtml      # QR → Borrow info
│   │   ├── ActionSelector.cshtml    # Multi-purpose QR
│   │   └── Offline.cshtml          # Offline QR data
│   │
│   ├── Shared/                      # Shared components
│   │   ├── _AdminSidebar.cshtml     # Admin navigation
│   │   ├── _UserSidebar.cshtml      # User navigation
│   │   ├── _EditorSidebar.cshtml    # Editor navigation
│   │   ├── _Layout.cshtml           # Main layout
│   │   └── ...
│   │
│   ├── Index.cshtml                 # Landing page
│   ├── Registration.cshtml         # User registration
│   └── Error.cshtml                 # Error page
│
├── Data/                            # Database context
│   └── ApplicationDbContext.cs      # EF Core DbContext
│
├── wwwroot/                         # Static files
│   ├── css/                         # Stylesheets
│   │   ├── tokens.css               # CSS variables (theme)
│   │   ├── theme.css                # Theme-aware icons
│   │   ├── admin-dashboard.css      # Admin dashboard styles
│   │   ├── admin-sidebar.css        # Admin sidebar styles
│   │   ├── user-sidebar.css         # User sidebar styles
│   │   ├── borrow-requests.css      # Borrow requests styles
│   │   ├── my-borrows.css           # My borrows styles
│   │   └── ...                      # Other page-specific CSS
│   ├── js/                          # JavaScript files
│   │   ├── theme-toggle.js          # Dark mode toggle
│   │   └── header-functions.js     # Header utilities
│   ├── images/                      # Image assets
│   └── qr/                          # Generated QR codes
│
├── Program.cs                       # Application entry point
└── appsettings.json                 # Configuration

```

---

## Database Models

### Firestore Models (Primary)

#### 1. AppUser (`Models/AppUser.cs`)
**Collection**: `users`

**Properties**:
- `Id` (string, PK): Unique user identifier
- `Email` (string): User email/username (unique)
- `PasswordHash` (string): BCrypt hashed password
- `Role` (string): `"user"`, `"editor"`, `"admin"`, `"useradmin"`
- `Status` (string): `"pending"`, `"approved"`, `"rejected"`
- `Nickname` (string, nullable): Display name
- `ProfilePictureUrl` (string, nullable): Profile image URL
- `CreatedAt` (Timestamp): Account creation time
- `ApprovedAt` (Timestamp, nullable): Approval time
- `LastLoginAt` (Timestamp, nullable): Last login time

**Key Methods**:
- Located in `Services/UserService.cs`
- `GetAllAsync()`: Get all users
- `GetByEmailAsync(email)`: Get user by email
- `GetByIdAsync(id)`: Get user by ID
- `CreateUserAsync(user)`: Create new user
- `ApproveAsync(userId)`: Approve user registration
- `RejectAsync(userId)`: Reject user registration
- `UpdateUserAsync(userId, email, role, status)`: Update user

#### 2. Product (`Models/Product.cs`)
**Collection**: `products`

**Properties**:
- `Id` (string, PK): Unique product identifier
- `Name` (string): Product name
- `Description` (string): Product description
- `Category` (string): Product category
- `Quantity` (int): Available quantity
- `Status` (string): `"available"`, `"borrowed"`, `"broken"`, `"maintenance"`, `"out of stock"`
- `ImageUrl` (string): Product image URL
- `QrUrl` (string): QR code image URL
- `QrData` (string): Editable QR code data
- `LastUpdatedBy` (string): User who last updated
- `LastUpdatedAt` (Timestamp): Last update time
- `IsDeleted` (bool): Soft delete flag
- `DeletedAt` (Timestamp, nullable): Deletion time
- `DeletedBy` (string, nullable): User who deleted

**Key Methods**:
- Located in `Services/ProductService.cs`
- `GetAllAsync()`: Get all non-deleted products
- `GetAsync(id)`: Get product by ID
- `CreateAsync(product, userId)`: Create new product
- `UpdateAsync(product, userId)`: Update product
- `DeleteAsync(id, userId)`: Soft delete product
- `AdjustQuantityAsync(id, adjustment, userId)`: Adjust quantity
- `UpdateCategoryAsync(oldCategory, newCategory, userId)`: Update category

#### 3. BorrowRequest (`Models/BorrowRequest.cs`)
**Collection**: `borrowRequests`

**Properties**:
- `Id` (string, PK): Unique request identifier
- `ProductId` (string, FK): Reference to product
- `UserId` (string, FK): Reference to user
- `ProductName` (string): Cached product name
- `UserEmail` (string): Cached user email
- `Status` (string): `"pending"`, `"approved"`, `"rejected"`, `"return_requested"`, `"returned"`
- `Reason` (string, nullable): Borrow reason
- `RejectionReason` (string, nullable): Rejection reason
- `RequestedAt` (Timestamp): Request creation time
- `FromDate` (Timestamp, nullable): User-requested start date
- `ToDate` (Timestamp, nullable): User-requested end date
- `BorrowDate` (Timestamp, nullable): Actual borrow date
- `DueDate` (Timestamp, nullable): Due date
- `ReturnDate` (Timestamp, nullable): Return date
- `ProcessedAt` (Timestamp, nullable): Processing time
- `ProcessedBy` (string, nullable): Admin who processed
- `QrCodeUrl` (string, nullable): QR code for borrow request
- `ExtensionRequestDate` (Timestamp, nullable): Extension request time
- `ExtensionToDate` (Timestamp, nullable): Extended due date
- `ExtensionStatus` (string, nullable): Extension status
- `ExtensionApprovedDate` (Timestamp, nullable): Extension approval time
- `ExtensionApprovedBy` (string, nullable): Admin who approved extension

**Key Methods**:
- Located in `Services/BorrowingService.cs`
- `GetAllAsync(lastDays, maxResults)`: Get all requests (filtered)
- `GetPendingAsync()`: Get pending requests
- `GetByIdAsync(id)`: Get request by ID
- `GetByUserIdAsync(userId)`: Get user's requests
- `CreateAsync(productId, userId, reason, fromDate, toDate)`: Create request
- `ApproveAsync(requestId, adminEmail, qrCodeUrl, productService)`: Approve request
- `RejectAsync(requestId, adminEmail, reason)`: Reject request
- `ProcessReturnAsync(requestId, adminEmail)`: Process return
- `RequestReturnAsync(requestId, userId)`: User requests return

#### 4. LoginHistory (`Models/LoginHistory.cs`)
**Collection**: `loginHistory`

**Properties**:
- `Id` (string, PK)
- `UserId` (string, FK)
- `Email` (string)
- `Timestamp` (Timestamp): Login time
- `LogoutTimestamp` (Timestamp, nullable): Logout time
- `IpAddress` (string, nullable)

**Key Methods**:
- Located in `Services/LoginHistoryService.cs`
- `RecordLoginAsync(userId, email, ipAddress)`: Record login
- `RecordLogoutAsync(userId)`: Record logout
- `GetAllAsync(limit)`: Get all login history
- `GetByUserIdAsync(userId)`: Get user's login history

#### 5. AuditLog (`Models/AuditLog.cs`)
**Collection**: `auditLogs`

**Properties**:
- `Id` (string, PK)
- `UserId` (string, FK)
- `UserEmail` (string)
- `Action` (string): Action performed
- `EntityType` (string): Entity type (Product, User, etc.)
- `EntityId` (string): Entity identifier
- `Details` (string, nullable): Action details
- `Timestamp` (Timestamp)
- `IpAddress` (string, nullable)

**Key Methods**:
- Located in `Services/AuditService.cs`
- `LogAsync(userId, userEmail, action, entityType, entityId, details, ipAddress)`: Log action

#### 6. QrScanLog (`Models/QrScanLog.cs`)
**Collection**: `qrScanLogs`

**Properties**:
- `Id` (string, PK)
- `QrType` (string): `"product"` or `"borrow"`
- `EntityId` (string): Product ID or Borrow Request ID
- `ScannedBy` (string, nullable): User email
- `ScannedAt` (Timestamp)
- `IpAddress` (string, nullable)
- `UserAgent` (string, nullable)
- `Action` (string, nullable): Action taken

**Key Methods**:
- Located in `Services/QrScanAnalyticsService.cs`
- `LogScanAsync(qrType, entityId, scannedBy, ipAddress, userAgent, action)`: Log scan
- `GetScanStatsAsync(entityId, qrType)`: Get scan statistics

### MySQL Models (Secondary)

Located in `Models/MySql/`:
- `MySqlUser.cs`: Mirrors AppUser
- `MySqlProduct.cs`: Mirrors Product
- `MySqlBorrowRequest.cs`: Mirrors BorrowRequest
- `MySqlLoginHistory.cs`: Mirrors LoginHistory
- `MySqlAuditLog.cs`: Mirrors AuditLog
- `MySqlQrScanLog.cs`: Mirrors QrScanLog
- `MySqlCategory.cs`: Category information

**Synchronization**: Handled by `DualDatabaseService` (`Services/DualDatabaseService.cs`)

---

## Services Layer

### Core Services

#### 1. UserService (`Services/UserService.cs`)
**Purpose**: User account management

**Key Methods**:
- `GetAllAsync()`: Get all users
- `GetByEmailAsync(email)`: Get user by email
- `GetByIdAsync(id)`: Get user by ID
- `CreateUserAsync(user)`: Create new user
- `UpdateUserAsync(userId, email, role, status)`: Update user
- `ApproveAsync(userId)`: Approve user
- `RejectAsync(userId)`: Reject user
- `DeleteUserAsync(userId)`: Delete user
- `ChangePasswordAsync(userId, newPassword)`: Change password

**Dependencies**: FirestoreDb, ServiceModeOptions, DualDatabaseService

#### 2. ProductService (`Services/ProductService.cs`)
**Purpose**: Product management and inventory

**Key Methods**:
- `GetAllAsync()`: Get all products (cached)
- `GetAsync(id)`: Get product by ID
- `CreateAsync(product, userId)`: Create product
- `UpdateAsync(product, userId)`: Update product
- `DeleteAsync(id, userId)`: Soft delete product
- `AdjustQuantityAsync(id, adjustment, userId)`: Adjust quantity
- `UpdateCategoryAsync(oldCategory, newCategory, userId)`: Update category
- `RestoreAsync(id, userId)`: Restore deleted product

**Features**:
- In-memory caching for performance
- Automatic QR code generation
- Category placeholder management

**Dependencies**: FirestoreDb, QrCodeService, IMemoryCache, DualDatabaseService

#### 3. BorrowingService (`Services/BorrowingService.cs`)
**Purpose**: Borrow/return request management

**Key Methods**:
- `GetAllAsync(lastDays, maxResults)`: Get all requests
- `GetPendingAsync()`: Get pending requests (cached)
- `GetByIdAsync(id)`: Get request by ID
- `GetByUserIdAsync(userId)`: Get user's requests
- `CreateAsync(productId, userId, reason, fromDate, toDate)`: Create request
- `ApproveAsync(requestId, adminEmail, qrCodeUrl, productService)`: Approve request
- `RejectAsync(requestId, adminEmail, reason)`: Reject request
- `ProcessReturnAsync(requestId, adminEmail)`: Process return
- `RequestReturnAsync(requestId, userId)`: User requests return
- `RequestExtensionAsync(requestId, userId, newDueDate)`: Request extension
- `ApproveExtensionAsync(requestId, adminEmail, newDueDate)`: Approve extension

**Features**:
- Automatic stock decrement on approval
- Automatic stock increment on return
- QR code generation for approved requests
- Email notifications

**Dependencies**: FirestoreDb, IMemoryCache, DualDatabaseService

#### 4. QrCodeService (`Services/QrCodeService.cs`)
**Purpose**: QR code generation

**Key Methods**:
- `GenerateQrCode(productId, qrData, productImageUrl, productName, productDescription, action, useSignedUrl, includeOfflineData, offlineMetadata)`: Generate product QR
- `GenerateBorrowRequestQrCode(requestId, productId, productName, borrowDate, dueDate, productImageUrl, action, useSignedUrl, includeOfflineData, offlineMetadata)`: Generate borrow QR

**Features**:
- Embeds product image in QR code
- Supports signed URLs (HMAC)
- Supports offline data (Base64 JSON)
- Saves QR images to `wwwroot/qr/`

**Dependencies**: IWebHostEnvironment, QrCodeSecurityService

#### 5. QrCodeSecurityService (`Services/QrCodeSecurityService.cs`)
**Purpose**: QR code security (HMAC signing, offline data)

**Key Methods**:
- `GenerateSignedQrUrl(baseUrl, entityId, qrType, expirationMinutes)`: Generate signed URL
- `VerifySignedQrUrl(url, expectedQrType)`: Verify signed URL
- `GenerateOfflineQrData(entityId, qrType, metadata)`: Generate offline data
- `ParseOfflineQrData(data)`: Parse offline data

**Dependencies**: HmacSigningService, IConfiguration

#### 6. EmailService (`Services/EmailService.cs`)
**Purpose**: Email notifications

**Key Methods**:
- `SendBorrowApprovalEmailAsync(userEmail, productName, reason, dueDate, qrCodeUrl, baseUrl)`: Send approval email
- `SendBorrowRejectionEmailAsync(userEmail, productName, reason)`: Send rejection email
- `SendReturnConfirmationEmailAsync(userEmail, productName)`: Send return confirmation
- `SendApprovalEmailAsync(userEmail, username, regDate, role)`: Send user approval email
- `SendOtpEmailAsync(userEmail, otp)`: Send OTP email

**Configuration**: `EmailSettings` in `appsettings.json`

**Dependencies**: IOptions<EmailSettings>, IWebHostEnvironment, EmailLogService

#### 7. OtpService (`Services/OtpService.cs`)
**Purpose**: OTP (One-Time Password) management

**Key Methods**:
- `GenerateAsync(userEmail)`: Generate OTP
- `VerifyAsync(userEmail, otp)`: Verify OTP
- `ClearAsync(userEmail)`: Clear OTP
- `IsRememberedAsync(userEmail)`: Check if OTP is remembered (30-day)

**Features**:
- 6-digit numeric OTP
- 5-minute expiration
- 30-day "remember me" option
- In-memory storage (singleton)

#### 8. DualDatabaseService (`Services/DualDatabaseService.cs`)
**Purpose**: Firestore/MySQL synchronization

**Key Methods**:
- `SyncUserToMySqlAsync(user)`: Sync user to MySQL
- `SyncProductToMySqlAsync(product)`: Sync product to MySQL
- `SyncBorrowRequestToMySqlAsync(request)`: Sync borrow request to MySQL
- `SyncLoginHistoryToMySqlAsync(loginHistory)`: Sync login history to MySQL
- `SyncAuditLogToMySqlAsync(auditLog)`: Sync audit log to MySQL
- `SyncQrScanLogToMySqlAsync(qrScanLog)`: Sync QR scan log to MySQL

**Features**:
- Automatic synchronization on write operations
- Error handling (continues if MySQL fails)
- Scoped lifetime (per-request)

**Dependencies**: ApplicationDbContext, ServiceModeOptions

#### 9. LoginHistoryService (`Services/LoginHistoryService.cs`)
**Purpose**: Login/logout tracking

**Key Methods**:
- `RecordLoginAsync(userId, email, ipAddress)`: Record login
- `RecordLogoutAsync(userId)`: Record logout
- `GetAllAsync(limit)`: Get all login history
- `GetByUserIdAsync(userId)`: Get user's login history

**Dependencies**: FirestoreDb, DualDatabaseService

#### 10. AuditService (`Services/AuditService.cs`)
**Purpose**: Audit trail logging

**Key Methods**:
- `LogAsync(userId, userEmail, action, entityType, entityId, details, ipAddress)`: Log action

**Features**:
- Logs all create, update, delete operations
- Tracks user, timestamp, IP address
- Stored in Firestore and MySQL

#### 11. QrScanAnalyticsService (`Services/QrScanAnalyticsService.cs`)
**Purpose**: QR scan analytics

**Key Methods**:
- `LogScanAsync(qrType, entityId, scannedBy, ipAddress, userAgent, action)`: Log scan
- `GetScanStatsAsync(entityId, qrType)`: Get scan statistics

**Dependencies**: FirestoreDb, DualDatabaseService, IMemoryCache

### Supporting Services

- **CategoryImageService** (`Services/CategoryImageService.cs`): Manages category images
- **ImageUploadService** (`Services/ImageUploadService.cs`): Handles image uploads
- **NotificationService** (`Services/NotificationService.cs`): User notifications
- **AdminMessageService** (`Services/AdminMessageService.cs`): Admin messages
- **EmailLogService** (`Services/EmailLogService.cs`): Email logging
- **RateLimitService** (`Services/RateLimitService.cs`): Rate limiting
- **HmacSigningService** (`Services/HmacSigningService.cs`): HMAC signatures
- **AdminInitializationService** (`Services/AdminInitializationService.cs`): Admin account setup
- **ErrorHandlingMiddleware** (`Services/ErrorHandlingMiddleware.cs`): Global error handling

---

## Pages & Routing

### Authentication Pages (`Pages/Account/`)

#### Login (`Pages/Account/Login.cshtml`)
**Route**: `/Account/Login`

**Features**:
- Email/username and password login
- OTP verification (optional)
- Admin key modal for admin/editor login
- Mode toggle (User/Admin)
- Dark mode toggle
- Remember me (30-day OTP)

**Page Model**: `Pages/Account/Login.cshtml.cs`
- `OnPostAsync()`: Handle login
- `OnPostVerifyOtpAsync()`: Verify OTP
- `OnPostVerifyAdminKeyAsync()`: Verify admin key

#### Logout (`Pages/Account/Logout.cshtml`)
**Route**: `/Account/Logout`

**Features**:
- Signs out user
- Records logout in LoginHistory
- Redirects to login page

### Admin Pages (`Pages/Admin/`)

#### Dashboard (`Pages/Admin/Dashboard.cshtml`)
**Route**: `/Admin/Dashboard`
**Authorization**: `AdminOrEditor` policy

**Features**:
- KPI cards: Total Products, Total Borrows, Active Borrows, Pending Requests
- Charts: Most Borrowed Products (bar chart), Status Breakdown (donut chart)
- User management section (Super Admin only)
- Recent login history
- Pending borrow requests
- User usage time statistics

**Page Model**: `Pages/Admin/Dashboard.cshtml.cs`
- `OnGetAsync()`: Load dashboard data (cached)
- `OnPostApproveAsync(userId)`: Approve user
- `OnPostRejectAsync(userId)`: Reject user
- `OnPostEditUserAsync(userId, email, role, status)`: Edit user
- `OnPostDeleteUserAsync(userId)`: Delete user
- `OnPostCreateEditorAsync(email, password)`: Create editor account

**Data Sources**:
- Products: `ProductService.GetAllAsync()`
- Users: `UserService.GetAllAsync()`
- Borrow Requests: `BorrowingService.GetAllAsync(SelectedDays, 500)`
- Login History: `LoginHistoryService.GetAllAsync(50)`

#### Inventory (`Pages/Admin/Inventory.cshtml`)
**Route**: `/Admin/Inventory`
**Authorization**: `AdminOrEditor` policy

**Features**:
- Product list with search and category filter
- QR code display (clickable, 120x120px)
- Quantity adjustment modal (green/red indicators)
- Product status management
- Category management

**Page Model**: `Pages/Admin/Inventory.cshtml.cs`
- `OnGetAsync()`: Load products with filters
- `OnPostAdjustQuantityAsync(id, adjustment)`: Adjust quantity
- `OnPostDeleteAsync(id)`: Delete product
- `OnPostRestoreAsync(id)`: Restore deleted product

#### Borrow Requests (`Pages/Admin/BorrowRequests.cshtml`)
**Route**: `/Admin/BorrowRequests`
**Authorization**: `AdminOrEditor` policy

**Features**:
- Table of all borrow/return requests
- Status chips (Pending, Approved, Rejected, Return Requested)
- Action buttons: Approve, Reject, Process Return
- AJAX-based approve/reject (no page reload)
- Date columns: Requested, Borrow, Due, Return
- KPI cards: Pending, Approved, Rejected counts

**Page Model**: `Pages/Admin/BorrowRequests.cshtml.cs`
- `OnGetAsync()`: Load requests
- `OnPostApproveAsync(requestId)`: Approve request (returns JSON for AJAX)
- `OnPostRejectAsync(requestId)`: Reject request (returns JSON for AJAX)
- `OnPostProcessReturnAsync(requestId)`: Process return
- `OnPostDeleteSelectedAsync()`: Delete selected requests (Super Admin)
- `OnGetExportCsvAsync()`: Export to CSV
- `OnGetGetRequestAsync(requestId)`: Get request JSON (for AJAX)

**JavaScript Functions** (in page):
- `handleApprove(requestId)`: AJAX approve
- `handleReject(requestId)`: AJAX reject
- `updateBorrowRow(rowId, payload)`: Update row after action
- `showToast(message, type)`: Show notification toast

#### Categories (`Pages/Admin/Categories.cshtml`)
**Route**: `/Admin/Categories`
**Authorization**: `AdminOrEditor` policy

**Features**:
- Category list with product counts
- Category image management
- Create/edit/delete categories
- Category name updates (updates all products)

**Page Model**: `Pages/Admin/Categories.cshtml.cs`
- `OnGetAsync()`: Load categories
- `OnPostCreateCategoryAsync(name, imageUrl)`: Create category
- `OnPostUpdateCategoryAsync(oldName, newName, imageUrl)`: Update category
- `OnPostDeleteCategoryAsync(name)`: Delete category

#### Products (`Pages/Admin/Products.cshtml`)
**Route**: `/Admin/Products`
**Authorization**: `AdminOrEditor` policy

**Features**:
- Product status overview
- KPI cards by status
- Product table with filters

#### Statistics (`Pages/Admin/Statistics.cshtml`)
**Route**: `/Admin/Statistics`
**Authorization**: `AdminOrEditor` policy

**Features**:
- Time-based statistics (7, 30, 90, 365 days)
- Charts: Borrow trends, Status breakdown, User usage time
- Maroon theme (brand colors)

#### Recycle Bin (`Pages/Admin/RecycleBin.cshtml`)
**Route**: `/Admin/RecycleBin`
**Authorization**: `AdminOrEditor` policy

**Features**:
- List of soft-deleted products
- Restore functionality
- Permanent delete (Super Admin)

### User Pages (`Pages/User/`)

#### Products (`Pages/User/Products.cshtml`)
**Route**: `/User/Products`
**Authorization**: `ApprovedUserOrAdminOrEditor` policy

**Features**:
- Category-based product browsing
- Product cards with images
- Borrow modal with date pickers
- Search and sort functionality
- Dark mode support

**Page Model**: `Pages/User/Products.cshtml.cs`
- `OnGetAsync()`: Load products and categories
- `OnPostBorrowFromModalAsync(productId, reason, fromDate, toDate)`: Create borrow request

**Borrow Modal Features**:
- Date/time pickers with calendar icons (`fa-regular fa-calendar`)
- Clear buttons for date inputs
- Theme-aware icons (white in dark mode)
- Success/error alerts

#### My Borrows (`Pages/User/MyBorrows.cshtml`)
**Route**: `/User/MyBorrows`
**Authorization**: `ApprovedUserOrAdminOrEditor` policy

**Features**:
- Tabbed view: All, Pending, Approved, Return Requested, Rejected
- Borrow cards with status chips
- QR code display for approved requests
- Return request button
- Extension request button
- Dark mode support

**Page Model**: `Pages/User/MyBorrows.cshtml.cs`
- `OnGetAsync()`: Load user's borrow requests
- `OnPostRequestReturnAsync(requestId)`: Request return
- `OnPostRequestExtensionAsync(requestId, newDueDate)`: Request extension

#### Profile (`Pages/User/Profile.cshtml`)
**Route**: `/User/Profile`
**Authorization**: `ApprovedUserOrAdminOrEditor` policy

**Features**:
- User profile information
- Edit nickname
- Change password
- Profile picture upload
- Dark mode support

#### Settings (`Pages/User/Settings.cshtml`)
**Route**: `/User/Settings`
**Authorization**: `ApprovedUserOrAdminOrEditor` policy

**Features**:
- User account information
- View Account Activity card
- Dark mode support

### QR Code Pages (`Pages/QR/`)

#### ProductDetail (`Pages/QR/ProductDetail.cshtml`)
**Route**: `/QR/ProductDetail?id={productId}&token={signedToken}&action={action}`

**Features**:
- Displays product information from QR code
- Context-aware actions (Borrow, Return, Manage)
- Signed URL verification
- Offline data parsing
- QR scan logging

**Page Model**: `Pages/QR/ProductDetail.cshtml.cs`
- `OnGetAsync(id, token, action, data)`: Handle QR scan
- Verifies signed URLs
- Parses offline data
- Logs scan event

#### BorrowDetail (`Pages/QR/BorrowDetail.cshtml`)
**Route**: `/QR/BorrowDetail?id={requestId}&token={signedToken}`

**Features**:
- Displays borrow request details from QR code
- Return action
- Signed URL verification

#### ActionSelector (`Pages/QR/ActionSelector.cshtml`)
**Route**: `/QR/ActionSelector?type={qrType}&id={entityId}`

**Features**:
- Multi-purpose QR code handler
- Action selection menu
- Routes to appropriate detail page

#### Offline (`Pages/QR/Offline.cshtml`)
**Route**: `/QR/Offline?data={base64Data}`

**Features**:
- Displays offline QR data
- Parses Base64 JSON
- Shows product/borrow information

### Shared Components (`Pages/Shared/`)

#### Sidebars
- `_AdminSidebar.cshtml`: Admin navigation (maroon theme)
- `_UserSidebar.cshtml`: User navigation (green theme)
- `_EditorSidebar.cshtml`: Editor navigation

**Features**:
- Role-based menu items
- Active page highlighting
- Dark mode support
- Hover effects

#### Layout
- `_Layout.cshtml`: Main layout template
- `_ViewStart.cshtml`: Sets default layout
- `_ViewImports.cshtml`: Common imports

---

## Authentication & Authorization

### Authentication Scheme
- **Type**: Cookie-based authentication
- **Configuration**: `Program.cs` lines 222-270
- **Cookie Name**: `.ICTInventory.Auth`
- **Expiration**: 2 hours (sliding)
- **Security**: HttpOnly, SameSite=Lax

### Authorization Policies

Defined in `Program.cs` lines 272-285:

1. **AdminOnly**: Requires `role="admin"`
2. **EditorOnly**: Requires `role="editor"`
3. **UserAdminOnly**: Requires `role="useradmin"`
4. **AdminOrEditor**: Requires `role="admin"` OR `role="editor"`
5. **ApprovedUser**: Requires `status="approved"`
6. **ApprovedUserOrAdminOrEditor**: Requires `status="approved"` OR admin/editor role

### User Roles

1. **admin** (Super Admin):
   - Full system access
   - User management
   - Product management
   - Borrow request approval/rejection
   - Statistics and analytics
   - Can delete transactions

2. **editor**:
   - Product management
   - Borrow request approval/rejection
   - Limited user management
   - Cannot delete transactions

3. **user** (Regular User):
   - Browse products
   - Create borrow requests
   - View own borrows
   - Request returns/extensions
   - View own profile

4. **useradmin**:
   - User management only
   - Cannot manage products

### User Status

1. **pending**: Awaiting approval
2. **approved**: Can login and use system
3. **rejected**: Registration rejected

### Login Flow

1. User enters email/username and password
2. System verifies credentials (BCrypt)
3. If user status is "pending", show pending message
4. If OTP is enabled, send OTP email
5. User enters OTP (if required)
6. System creates authentication cookie with claims:
   - `NameIdentifier`: User ID
   - `Name`: Email
   - `Email`: Email
   - `role`: User role
   - `status`: User status
7. Redirect based on role:
   - Admin/Editor → `/Admin/Dashboard`
   - User → `/User/Products`

### Admin Key

For admin/editor login:
- Modal appears after password entry
- User enters admin key (configured in `appsettings.json`)
- System verifies admin key
- Grants access if valid

### OTP System

- 6-digit numeric OTP
- 5-minute expiration
- Sent via email
- "Remember me" option (30-day)
- Managed by `OtpService`

---

## Key Features

### 1. QR Code System

**Generation**:
- Product QR codes: Generated on product creation/update
- Borrow QR codes: Generated on request approval
- Location: `wwwroot/qr/{id}.png`

**Features**:
- Embedded product images
- Signed URLs (HMAC) for security
- Offline data (Base64 JSON) for offline access
- Multi-purpose QR codes (action selector)

**Security**:
- HMAC signatures prevent tampering
- Expiration timestamps
- Nonce for replay protection

**Scanning**:
- Routes to appropriate detail page
- Logs scan events for analytics
- Context-aware actions based on user role

### 2. Borrowing Workflow

**User Flow**:
1. User browses products (`/User/Products`)
2. Clicks "Borrow" on product card
3. Modal opens with date pickers
4. User enters reason, from date, to date
5. Submits request
6. Request status: `pending`

**Admin Flow**:
1. Admin views requests (`/Admin/BorrowRequests`)
2. Sees pending requests with Approve/Reject buttons
3. Clicks Approve:
   - System generates QR code
   - Sets `BorrowDate` and `DueDate` from user's requested dates
   - Decrements product quantity
   - Updates product status if quantity = 0
   - Sends approval email with QR code
   - Status: `approved`
4. Clicks Reject:
   - Admin can enter rejection reason
   - Sends rejection email
   - Status: `rejected`

**Return Flow**:
1. User requests return (`/User/MyBorrows`)
2. Status: `return_requested`
3. Admin processes return (`/Admin/BorrowRequests`)
4. System increments product quantity
   - Updates product status if quantity > 0
   - Sets `ReturnDate`
   - Sends return confirmation email
   - Status: `returned`

**Extension Flow**:
1. User requests extension (`/User/MyBorrows`)
2. Admin approves extension
3. `DueDate` is updated
4. `ExtensionStatus` is set

### 3. Dark Mode

**Implementation**:
- CSS variables in `wwwroot/css/tokens.css`
- Theme toggle in `wwwroot/js/theme-toggle.js`
- Persists in `localStorage.theme`
- Single source of truth: `html[data-theme="dark"|"light"]`

**CSS Variables**:
- Light mode: `--bg: #f8fafc`, `--surface: #ffffff`, `--text: #1e293b`
- Dark mode: `--bg: #0b1220`, `--surface: #0f172a`, `--text: #e5e7eb`

**Theme Toggle**:
- Available on landing page (`/Index`)
- Available on login page (`/Account/Login`)
- Persists across all pages

### 4. Caching Strategy

**Memory Cache** (IMemoryCache):
- Product list: `"products_all"` (5 minutes)
- Pending requests: `"borrow_requests_pending"` (2 minutes)
- Dashboard stats: `"admin_dashboard_{days}"` (5 minutes)
- QR scan stats: Various keys (10 minutes)

**Cache Invalidation**:
- Product create/update/delete → Clear `"products_all"`
- Request approve/reject → Clear `"borrow_requests_pending"`
- Category update → Clear `"products_all"`

### 5. Email Notifications

**Types**:
- Borrow approval (with QR code)
- Borrow rejection (with reason)
- Return confirmation
- User approval
- OTP codes

**Configuration**: `appsettings.json` → `EmailSettings`
- SMTP server, port, credentials
- From address, display name

**Logging**: All emails logged to `emailSendLogs` collection

### 6. Audit Trail

**Logged Actions**:
- Product create/update/delete
- User create/update/delete/approve/reject
- Borrow request create/approve/reject/return
- Category create/update/delete

**Information Captured**:
- User ID and email
- Action type
- Entity type and ID
- Details (JSON)
- Timestamp
- IP address

**Storage**: Firestore (`auditLogs`) + MySQL (`audit_logs`)

### 7. Image Management

**Product Images**:
- Uploaded via `ImageUploadService`
- Stored in `wwwroot/images/products/`
- URL stored in `Product.ImageUrl`

**Category Images**:
- Managed by `CategoryImageService`
- Default images for common categories
- Custom images can be set
- Stored in `wwwroot/images/categories/`

**QR Code Images**:
- Generated by `QrCodeService`
- Stored in `wwwroot/qr/{id}.png`
- Embedded product image in QR code

### 8. Statistics & Analytics

**Dashboard KPIs**:
- Total Products: All products count
- Total Borrows: Approved + Returned requests
- Active Borrows: Approved requests without return date
- Pending Requests: Pending status count

**Charts**:
- Most Borrowed Products: Bar chart (top 10)
- Status Breakdown: Donut chart (product statuses)
- User Usage Time: Table (login duration)

**Time Filters**: 7, 30, 90, 365 days

**Super Admin**: Sees all data (not filtered by days for KPIs)

---

## Workflows

### User Registration Workflow

1. User visits `/Registration`
2. Enters email, password, nickname
3. System creates user with:
   - `Status: "pending"`
   - `Role: "user"`
   - `CreatedAt: now`
4. User receives confirmation
5. Admin approves/rejects in `/Admin/Dashboard`
6. If approved:
   - `Status: "approved"`
   - `ApprovedAt: now`
   - Approval email sent
7. User can now login

### Product Creation Workflow

1. Admin goes to `/Admin/Inventory`
2. Clicks "Add Product" or goes to `/Admin/Products/Create`
3. Enters product details:
   - Name, Description, Category
   - Quantity, Status
   - Image (optional)
4. System:
   - Creates product in Firestore
   - Generates QR code
   - Syncs to MySQL
   - Caches product list
5. Product appears in inventory

### Borrow Request Workflow

See [Borrowing Workflow](#2-borrowing-workflow) above.

### QR Code Scan Workflow

1. User scans QR code (product or borrow request)
2. QR contains URL: `/QR/ProductDetail?id={id}&token={signedToken}`
3. System:
   - Verifies signed token (HMAC)
   - Loads product/request data
   - Logs scan event
   - Determines user role and status
4. Displays appropriate page with context-aware actions:
   - Guest: View only
   - User: Borrow button
   - Admin/Editor: Manage button
5. User can take action (Borrow, Return, Manage)

### Category Update Workflow

1. Admin goes to `/Admin/Categories`
2. Edits category name (e.g., "drone" → "Drones")
3. System:
   - Updates all products with old category
   - Preserves category images
   - Updates product images if using category default
   - Syncs to MySQL
   - Clears product cache
4. All products now have new category name

---

## Configuration

### appsettings.json

```json
{
  "Firebase": {
    "ProjectId": "your-project-id",
    "CredentialPath": "firebase-service-account.json",
    "CredentialJson": null
  },
  "Database": {
    "UseMySql": true
  },
  "ConnectionStrings": {
    "MySqlConnection": "Server=localhost;Database=cwtp_inventory;User=root;Password=..."
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "SmtpUsername": "your-email@gmail.com",
    "SmtpPassword": "your-password",
    "FromEmail": "your-email@gmail.com",
    "FromName": "CWTP Asset Inventory"
  },
  "AdminKey": "your-admin-key",
  "AllowDefaultAdmin": false
}
```

### Environment Variables

- `ASPNETCORE_ENVIRONMENT`: `Development` or `Production`
- Firebase credentials can be provided via:
  - File: `firebase-service-account.json`
  - Environment variable: `Firebase:CredentialJson`
  - Configuration: `Firebase:CredentialPath`

### Service Mode Options

- `UseMockData`: If true, uses in-memory data (no Firestore)
- `UseMySql`: If true, enables MySQL synchronization

---

## Important Implementation Details

### 1. Timestamp Handling

**Firestore**: Uses `Google.Cloud.Firestore.Timestamp`
**MySQL**: Uses `DateTime` (UTC)

**Conversion**:
- `Timestamp.ToDateTime()`: Convert to DateTime
- `Timestamp.GetCurrentTimestamp()`: Get current timestamp
- All times stored in UTC, displayed in local time

### 2. Soft Deletes

Products use soft delete:
- `IsDeleted: true`
- `DeletedAt: timestamp`
- `DeletedBy: userId`
- Products filtered out in queries
- Restorable from Recycle Bin

### 3. Quantity Management

**On Borrow Approval**:
- `product.Quantity -= 1`
- If `Quantity == 0`: `Status = "borrowed"`
- If `Quantity > 0`: `Status = "available"`

**On Return**:
- `product.Quantity += 1`
- If `Quantity > 0`: `Status = "available"`
- If `Quantity == 0`: `Status = "borrowed"`

### 4. Status State Machine

**Borrow Request Statuses**:
- `pending` → `approved` or `rejected`
- `approved` → `return_requested` → `returned`
- Cannot go backwards (except admin override)

**Product Statuses**:
- `available`: Can be borrowed
- `borrowed`: All items borrowed
- `broken`: Needs repair
- `maintenance`: Under maintenance
- `out of stock`: No items available

### 5. AJAX Implementation

**Borrow Requests Page**:
- Approve/Reject use AJAX (no page reload)
- `X-Requested-With: XMLHttpRequest` header
- Server returns JSON
- Client updates row in place
- Toast notifications for feedback

### 6. Error Handling

**Global Middleware**: `ErrorHandlingMiddleware`
- Catches all exceptions
- Logs errors
- Returns user-friendly error pages
- Prevents sensitive information leakage

**Service-Level**:
- Try-catch blocks in all service methods
- Returns null or empty collections on error
- Logs errors to console
- Continues operation if possible

### 7. Security Features

**Password Hashing**: BCrypt with salt
**HMAC Signing**: For QR code URLs
**CSRF Protection**: AntiForgeryToken on forms
**XSS Protection**: Content Security Policy headers
**SQL Injection**: Parameterized queries (EF Core)
**Rate Limiting**: `RateLimitService` for sensitive operations

### 8. Performance Optimizations

**Caching**:
- Product list cached (5 minutes)
- Pending requests cached (2 minutes)
- Dashboard stats cached (5 minutes)

**Query Optimization**:
- Firestore queries limited (500 results)
- Time-based filtering (last 90 days default)
- Indexed fields for common queries

**Lazy Loading**:
- Images loaded on demand
- Charts rendered client-side
- AJAX for dynamic updates

### 9. Theme System

**CSS Variables** (in `tokens.css`):
- Light/Dark mode variables
- Brand colors (maroon: `#8B2635`)
- Consistent theming across pages

**Icon Colors** (in `theme.css`):
- Theme-aware icon colors
- `--icon-color` variable
- White in dark mode, dark in light mode

**Theme Toggle** (in `theme-toggle.js`):
- Reads `localStorage.theme`
- Sets `html[data-theme]`
- Persists across pages

### 10. File Organization

**Static Files**:
- CSS: `wwwroot/css/` (page-specific and shared)
- JS: `wwwroot/js/` (utilities and theme)
- Images: `wwwroot/images/` (products, categories, logos)
- QR Codes: `wwwroot/qr/` (generated QR images)

**Naming Conventions**:
- Pages: `{PageName}.cshtml` and `{PageName}.cshtml.cs`
- Services: `{ServiceName}Service.cs`
- Models: `{ModelName}.cs`
- CSS: `{page-name}.css` or `{feature}.css`

---

## Common Tasks & Locations

### Add a New Product
- **Page**: `/Admin/Products/Create` or `/Admin/Inventory`
- **Service**: `ProductService.CreateAsync()`
- **Model**: `Product`

### Approve a Borrow Request
- **Page**: `/Admin/BorrowRequests`
- **Handler**: `BorrowRequestsModel.OnPostApproveAsync()`
- **Service**: `BorrowingService.ApproveAsync()`
- **AJAX**: `handleApprove(requestId)` in page JavaScript

### Generate QR Code
- **Service**: `QrCodeService.GenerateQrCode()`
- **Location**: `wwwroot/qr/{id}.png`
- **Security**: `QrCodeSecurityService` for signed URLs

### Send Email
- **Service**: `EmailService`
- **Methods**: `SendBorrowApprovalEmailAsync()`, `SendBorrowRejectionEmailAsync()`, etc.
- **Configuration**: `appsettings.json` → `EmailSettings`

### Log Audit Event
- **Service**: `AuditService.LogAsync()`
- **Storage**: Firestore (`auditLogs`) + MySQL (`audit_logs`)

### Sync to MySQL
- **Service**: `DualDatabaseService`
- **Methods**: `Sync{Entity}ToMySqlAsync()`
- **Automatic**: Called after Firestore writes

### Change User Role
- **Page**: `/Admin/Dashboard` (User Management section)
- **Handler**: `DashboardModel.OnPostEditUserAsync()`
- **Service**: `UserService.UpdateUserAsync()`

### View Statistics
- **Page**: `/Admin/Statistics`
- **Data**: Cached dashboard stats
- **Charts**: Chart.js (client-side rendering)

---

## Development Notes

### Running the Application

1. **Prerequisites**:
   - .NET 8.0 SDK
   - Firebase service account JSON file
   - MySQL 8.0+ (optional)

2. **Configuration**:
   - Copy `firebase-service-account.example.json` to `firebase-service-account.json`
   - Update `appsettings.json` with your settings

3. **Run**:
   ```bash
   dotnet run
   ```
   - Application runs on `https://localhost:5001` (or configured port)

### Default Admin Account

- **Email**: `admin`
- **Password**: `admin123` (change in production!)
- **Role**: `admin`
- **Status**: `approved`

**Security**: Default admin is only created in Development mode or if `AllowDefaultAdmin: true`

### Testing

- **Mock Mode**: Set `Firebase:ProjectId` to empty to use in-memory data
- **MySQL Disabled**: Set `Database:UseMySql: false` to disable MySQL
- **Email Disabled**: Email service continues if email fails (logs error)

### Debugging

- **Logs**: Console output for errors
- **Firestore Console**: Use Firebase Console for data inspection
- **MySQL**: Use MySQL Workbench or command line
- **Browser DevTools**: Check Network tab for AJAX requests

---

## Summary

This system is a comprehensive asset inventory management solution with:
- **Dual-database architecture** (Firestore + MySQL)
- **Role-based access control** (admin, editor, user)
- **QR code integration** (generation, scanning, analytics)
- **Borrowing workflow** (request, approve, return)
- **Email notifications** (approvals, rejections, OTP)
- **Audit trail** (complete action logging)
- **Dark mode** (theme toggle with persistence)
- **Analytics** (dashboards, charts, statistics)
- **Security** (HMAC signing, CSRF protection, rate limiting)

All code is organized in a clear structure with separation of concerns:
- **Models**: Data structures
- **Services**: Business logic
- **Pages**: UI and routing
- **wwwroot**: Static assets

The system is production-ready with error handling, caching, and security features.



