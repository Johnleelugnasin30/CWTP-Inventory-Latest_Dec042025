# Entity Relationship Diagram (ERD) - CWTP Asset Inventory System

## Overview
This document provides a comprehensive Entity Relationship Diagram for the CWTP Asset Inventory Management System. The system uses a dual-database architecture with **Firestore (NoSQL)** as the primary database and **MySQL (Relational)** as the secondary database for synchronization and reporting purposes.

---

## Database Architecture

### Primary Database: Firestore (NoSQL)
- Document-based storage
- Collections: Users, Products, BorrowRequests, LoginHistory, QrScanLogs, AuditLogs, Notifications, AdminMessages, EmailSendLogs

### Secondary Database: MySQL (Relational)
- Table-based storage
- Synchronized with Firestore for reporting and analytics
- Supports complex queries and joins

---

## Entity Relationship Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                         CWTP ASSET INVENTORY SYSTEM ERD                      │
└─────────────────────────────────────────────────────────────────────────────┘

┌──────────────┐
│    USERS     │
├──────────────┤
│ PK Id        │
│    Email     │ (UNIQUE)
│    PasswordHash│
│    Role      │ (user, editor, admin)
│    Status    │ (pending, approved, rejected)
│    CreatedAt │
│    ApprovedAt│ (nullable)
│    LastLoginAt│ (nullable)
│    Nickname  │ (nullable)
│    ProfilePictureUrl│ (nullable)
└──────┬───────┘
       │
       │ 1
       │
       │ *
       │
┌──────▼──────────────┐         ┌──────────────────┐
│  BORROW_REQUESTS    │         │   LOGIN_HISTORY   │
├─────────────────────┤         ├──────────────────┤
│ PK Id               │         │ PK Id             │
│ FK ProductId        │────────▶│ FK UserId         │
│ FK UserId          │         │    Email           │
│    ProductName     │         │    Timestamp       │
│    UserEmail       │         │    LogoutTimestamp│ (nullable)
│    Status          │         │    IpAddress       │
│    Reason          │ (nullable)└──────────────────┘
│    RequestedAt     │
│    ProcessedAt     │ (nullable)
│    ProcessedBy     │ (nullable)
│    RejectionReason │ (nullable)
│    FromDate        │ (nullable)
│    ToDate          │ (nullable)
│    BorrowDate      │ (nullable)
│    DueDate         │ (nullable)
│    ReturnDate      │ (nullable)
│    QrCodeUrl       │ (nullable)
│    ExtensionRequestDate│ (nullable)
│    ExtensionToDate │ (nullable)
│    ExtensionStatus │ (nullable)
│    ExtensionApprovedDate│ (nullable)
│    ExtensionApprovedBy│ (nullable)
└──────┬──────────────┘
       │
       │ *
       │
       │ 1
       │
┌──────▼───────┐
│   PRODUCTS   │
├──────────────┤
│ PK Id        │
│    Name      │
│    Description│
│ FK Category  │──────────┐
│    Quantity  │          │
│    Status    │          │
│    ImageUrl  │          │
│    QrUrl     │          │
│    QrData    │          │
│    LastUpdatedBy│       │
│    LastUpdatedAt│       │
│    IsDeleted │          │
│    DeletedAt │ (nullable)│
│    DeletedBy │ (nullable)│
└──────────────┘          │
                          │
                          │ *
                          │
                          │ 1
                          │
                  ┌───────▼───────┐
                  │   CATEGORIES  │
                  ├───────────────┤
                  │ PK Name       │
                  │    ImageUrl   │ (nullable)
                  └───────────────┘

┌──────────────────┐
│   QR_SCAN_LOGS   │
├──────────────────┤
│ PK Id            │
│    QrType        │ (product, borrow, maintenance)
│    EntityId      │ (ProductId or BorrowRequestId)
│ FK UserId        │ (nullable) ────┐
│    UserEmail     │ (nullable)     │
│    UserRole      │ (nullable)     │
│    Action        │ (nullable)    │
│    IpAddress     │ (nullable)    │
│    UserAgent     │ (nullable)    │
│    ScannedAt     │               │
│    IsSuccessful  │               │
│    ErrorMessage  │ (nullable)    │
│    Metadata      │ (nullable)    │
└──────────────────┘               │
                                    │
                                    │ *
                                    │
                                    │ 1
                                    │
                          ┌─────────▼──────┐
                          │     USERS      │
                          └────────────────┘

┌──────────────────┐
│   AUDIT_LOGS    │
├──────────────────┤
│ PK Id            │
│    Action        │ (Create, Update, Delete, Login)
│    EntityType    │ (User, Product, BorrowRequest)
│    EntityId      │ (nullable)
│ FK UserId        │ (nullable) ────┐
│    UserEmail     │ (nullable)     │
│    Details       │ (nullable)     │
│    Timestamp     │                │
│    IpAddress     │ (nullable)     │
└──────────────────┘                │
                                    │
                                    │ *
                                    │
                                    │ 1
                                    │
                          ┌─────────▼──────┐
                          │     USERS      │
                          └────────────────┘

┌──────────────────┐
│  NOTIFICATIONS   │
├──────────────────┤
│ PK Id            │
│    Type          │ (borrow_request, return_request, editor_message)
│    Title         │
│    Message       │
│    RelatedId     │ (nullable) (BorrowRequestId)
│ FK UserId        │ (nullable) ────┐
│    UserEmail     │ (nullable)     │
│    Status        │ (unread, read) │
│    CreatedAt     │                │
│    ReadAt        │ (nullable)     │
│    RecipientRole │ (nullable)     │
└──────────────────┘                │
                                    │
                                    │ *
                                    │
                                    │ 1
                                    │
                          ┌─────────▼──────┐
                          │     USERS      │
                          └────────────────┘

┌──────────────────┐
│  ADMIN_MESSAGES  │
├──────────────────┤
│ PK Id            │
│ FK UserId        │──────────┐
│    UserEmail     │          │
│    UserName      │          │
│    Subject       │          │
│    Message       │          │
│    Status        │ (unread, read, replied)
│    CreatedAt     │          │
│    ReadAt        │ (nullable)│
└──────────────────┘          │
                               │
                               │ *
                               │
                               │ 1
                               │
                     ┌─────────▼──────┐
                     │     USERS      │
                     └────────────────┘

┌──────────────────┐
│ EMAIL_SEND_LOGS  │
├──────────────────┤
│ PK Id            │
│    Template      │ (OTP, Approval, BorrowApproval)
│    Recipient     │
│    Success       │
│    ErrorMessage  │ (nullable)
│ FK UserId        │ (nullable) ────┐
│ FK RequestId     │ (nullable) ────┼───┐
│    Timestamp     │                │   │
└──────────────────┘                │   │
                                    │   │
                                    │ * │ *
                                    │   │
                                    │ 1 │ 1
                                    │   │
                          ┌─────────▼───▼──────────┐
                          │     USERS              │
                          │  BORROW_REQUESTS       │
                          └────────────────────────┘
```

---

## Detailed Entity Specifications

### 1. USERS (AppUser / MySqlUser)

**Purpose**: Stores user account information and authentication data.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| Email | String | 255 | NO | User email address (UNIQUE) |
| PasswordHash | String | 255 | NO | Hashed password for authentication |
| Role | String | 50 | NO | User role: "user", "editor", "admin" |
| Status | String | 50 | NO | Account status: "pending", "approved", "rejected" |
| CreatedAt | DateTime/Timestamp | - | NO | Account creation timestamp |
| ApprovedAt | DateTime/Timestamp | - | YES | Account approval timestamp |
| LastLoginAt | DateTime/Timestamp | - | YES | Last login timestamp |
| Nickname | String | 100 | YES | User's display name |
| ProfilePictureUrl | String | 500 | YES | URL to profile picture |

**Indexes**:
- UNIQUE: Email
- INDEX: Role, Status

**Relationships**:
- One-to-Many with `BorrowRequests` (UserId)
- One-to-Many with `LoginHistory` (UserId)
- One-to-Many with `QrScanLogs` (UserId)
- One-to-Many with `AuditLogs` (UserId)
- One-to-Many with `Notifications` (UserId)
- One-to-Many with `AdminMessages` (UserId)
- One-to-Many with `EmailSendLogs` (UserId)

---

### 2. PRODUCTS (Product / MySqlProduct)

**Purpose**: Stores inventory product/item information.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| Name | String | 255 | NO | Product name |
| Description | TEXT | - | NO | Product description |
| Category | String | 100 | NO | Product category (FK to Categories) |
| Quantity | Integer | - | NO | Available quantity (default: 0) |
| Status | String | 50 | NO | Status: "available", "borrowed", "broken" |
| ImageUrl | String | 500 | YES | URL to product image |
| QrUrl | String | 500 | YES | URL to generated QR code image |
| QrData | String | 500 | YES | Editable QR code data string |
| LastUpdatedBy | String | 255 | YES | Email of user who last updated |
| LastUpdatedAt | DateTime/Timestamp | - | NO | Last update timestamp |
| IsDeleted | Boolean | - | NO | Soft delete flag (default: false) |
| DeletedAt | DateTime/Timestamp | - | YES | Deletion timestamp |
| DeletedBy | String | 255 | YES | Email of user who deleted |

**Indexes**:
- INDEX: Category, Status, IsDeleted

**Relationships**:
- Many-to-One with `Categories` (Category → Name)
- One-to-Many with `BorrowRequests` (ProductId)

**Business Rules**:
- Quantity cannot be negative
- When Quantity = 0 and Status = "available", product is out of stock
- Soft delete: IsDeleted = true instead of physical deletion

---

### 3. BORROW_REQUESTS (BorrowRequest / MySqlBorrowRequest)

**Purpose**: Tracks borrowing requests and their lifecycle.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| ProductId | String | 50 | NO | Foreign Key to Products |
| ProductName | String | 255 | NO | Denormalized product name |
| UserId | String | 50 | NO | Foreign Key to Users |
| UserEmail | String | 255 | NO | Denormalized user email |
| Status | String | 50 | NO | Status: "pending", "approved", "rejected", "return_requested", "returned" |
| Reason | TEXT | - | YES | User's reason for borrowing |
| RequestedAt | DateTime/Timestamp | - | NO | Request submission timestamp |
| ProcessedAt | DateTime/Timestamp | - | YES | Approval/rejection timestamp |
| ProcessedBy | String | 255 | YES | Email of admin who processed |
| RejectionReason | TEXT | - | YES | Reason for rejection (if rejected) |
| FromDate | DateTime/Timestamp | - | YES | User's requested start date |
| ToDate | DateTime/Timestamp | - | YES | User's requested end date |
| BorrowDate | DateTime/Timestamp | - | YES | Actual borrow date (when approved) |
| DueDate | DateTime/Timestamp | - | YES | Calculated due date |
| ReturnDate | DateTime/Timestamp | - | YES | Actual return date |
| QrCodeUrl | String | 500 | YES | QR code URL for this borrow request |
| ExtensionRequestDate | DateTime/Timestamp | - | YES | When extension was requested |
| ExtensionToDate | DateTime/Timestamp | - | YES | New end date requested |
| ExtensionStatus | String | 50 | YES | Extension status: "pending", "approved", "rejected" |
| ExtensionApprovedDate | DateTime/Timestamp | - | YES | Extension approval timestamp |
| ExtensionApprovedBy | String | 255 | YES | Email of admin who approved extension |

**Indexes**:
- INDEX: UserId, ProductId, Status, RequestedAt

**Relationships**:
- Many-to-One with `Products` (ProductId → Id)
- Many-to-One with `Users` (UserId → Id)
- One-to-Many with `EmailSendLogs` (RequestId)

**Business Rules**:
- Status transitions: pending → approved/rejected → return_requested → returned
- FromDate and ToDate must be provided for approval
- DueDate is calculated from BorrowDate + requested duration
- Extension can only be requested for approved/active borrows

---

### 4. CATEGORIES (MySqlCategory)

**Purpose**: Stores product category definitions.

**Primary Key**: `Name` (String, 100 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Name | String | 100 | NO | Primary Key - Category name |
| ImageUrl | String | 500 | YES | Default image URL for category |

**Relationships**:
- One-to-Many with `Products` (Name → Category)

**Business Rules**:
- Category name is unique
- Deleting a category should update all products to "Other" category

---

### 5. LOGIN_HISTORY (LoginHistory / MySqlLoginHistory)

**Purpose**: Tracks user login/logout events for security and auditing.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| UserId | String | 50 | NO | Foreign Key to Users |
| Email | String | 255 | NO | User email (denormalized) |
| Timestamp | DateTime/Timestamp | - | NO | Login timestamp |
| LogoutTimestamp | DateTime/Timestamp | - | YES | Logout timestamp |
| IpAddress | String | 50 | YES | IP address of login |

**Indexes**:
- INDEX: UserId, Email, Timestamp

**Relationships**:
- Many-to-One with `Users` (UserId → Id)

**Business Rules**:
- One record per login session
- LogoutTimestamp is null if user didn't explicitly logout

---

### 6. QR_SCAN_LOGS (QrScanLog / MySqlQrScanLog)

**Purpose**: Tracks QR code scan events for analytics and security.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| QrType | String | 50 | NO | Type: "product", "borrow", "maintenance" |
| EntityId | String | 50 | NO | ProductId or BorrowRequestId |
| UserId | String | 50 | YES | Foreign Key to Users |
| UserEmail | String | 255 | YES | User email (denormalized) |
| UserRole | String | 50 | YES | User role at time of scan |
| Action | String | 50 | YES | Action: "view", "borrow", "return", "checkin", "checkout" |
| IpAddress | String | 50 | YES | IP address of scanner |
| UserAgent | TEXT | - | YES | Browser/device user agent |
| ScannedAt | DateTime/Timestamp | - | NO | Scan timestamp |
| IsSuccessful | Boolean | - | NO | Whether scan was successful |
| ErrorMessage | TEXT | - | YES | Error message if scan failed |
| Metadata | TEXT/JSON | - | YES | Additional context data (JSON string in MySQL) |

**Indexes**:
- INDEX: EntityId, UserId, QrType, ScannedAt

**Relationships**:
- Many-to-One with `Users` (UserId → Id)
- Logical relationship with `Products` (EntityId when QrType = "product")
- Logical relationship with `BorrowRequests` (EntityId when QrType = "borrow")

**Business Rules**:
- EntityId references different tables based on QrType
- Metadata stored as JSON string in MySQL, Dictionary in Firestore

---

### 7. AUDIT_LOGS (AuditLog / MySqlAuditLog)

**Purpose**: Tracks all system actions for compliance and debugging.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| Action | String | 50 | NO | Action type: "Create", "Update", "Delete", "Login", etc. |
| EntityType | String | 50 | NO | Entity type: "User", "Product", "BorrowRequest", etc. |
| EntityId | String | 50 | YES | ID of affected entity |
| UserId | String | 50 | YES | Foreign Key to Users |
| UserEmail | String | 255 | YES | User email (denormalized) |
| Details | TEXT | - | YES | Additional action details |
| Timestamp | DateTime/Timestamp | - | NO | Action timestamp |
| IpAddress | String | 50 | YES | IP address of user |

**Indexes**:
- INDEX: Timestamp, UserId

**Relationships**:
- Many-to-One with `Users` (UserId → Id)

**Business Rules**:
- All critical actions should be logged
- Details field contains JSON or formatted text

---

### 8. NOTIFICATIONS (Notification)

**Purpose**: Stores in-app notifications for users.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| Type | String | - | NO | Type: "borrow_request", "return_request", "editor_message" |
| Title | String | - | NO | Notification title |
| Message | String | - | NO | Notification message |
| RelatedId | String | - | YES | Related entity ID (e.g., BorrowRequestId) |
| UserId | String | - | YES | Foreign Key to Users (who triggered) |
| UserEmail | String | - | YES | User email (denormalized) |
| Status | String | - | NO | Status: "unread", "read" (default: "unread") |
| CreatedAt | DateTime/Timestamp | - | NO | Creation timestamp |
| ReadAt | DateTime/Timestamp | - | YES | Read timestamp |
| RecipientRole | String | - | YES | Target role: "admin", "editor", "user" |

**Relationships**:
- Many-to-One with `Users` (UserId → Id)
- Logical relationship with `BorrowRequests` (RelatedId)

**Business Rules**:
- Status changes from "unread" to "read" when viewed
- ReadAt is set when status changes to "read"

---

### 9. ADMIN_MESSAGES (AdminMessage)

**Purpose**: Stores messages from users to administrators.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| UserId | String | - | NO | Foreign Key to Users |
| UserEmail | String | - | NO | User email |
| UserName | String | - | NO | User name |
| Subject | String | - | NO | Message subject |
| Message | String | - | NO | Message content |
| Status | String | - | NO | Status: "unread", "read", "replied" (default: "unread") |
| CreatedAt | DateTime/Timestamp | - | NO | Creation timestamp |
| ReadAt | DateTime/Timestamp | - | YES | Read timestamp |

**Relationships**:
- Many-to-One with `Users` (UserId → Id)

**Business Rules**:
- Status transitions: unread → read → replied

---

### 10. EMAIL_SEND_LOGS (EmailSendLog)

**Purpose**: Tracks email sending events for debugging and monitoring.

**Primary Key**: `Id` (String, 50 chars)

**Attributes**:
| Attribute | Type | Size | Nullable | Description |
|-----------|------|------|----------|-------------|
| Id | String | 50 | NO | Primary Key - Unique identifier |
| Template | String | - | NO | Email template: "OTP", "Approval", "BorrowApproval", etc. |
| Recipient | String | - | NO | Recipient email address |
| Success | Boolean | - | NO | Whether email was sent successfully |
| ErrorMessage | String | - | YES | Error message if failed |
| UserId | String | - | YES | Foreign Key to Users |
| RequestId | String | - | YES | Foreign Key to BorrowRequests |
| Timestamp | DateTime/Timestamp | - | NO | Send timestamp |

**Relationships**:
- Many-to-One with `Users` (UserId → Id)
- Many-to-One with `BorrowRequests` (RequestId → Id)

**Business Rules**:
- All email sends should be logged
- ErrorMessage is populated only if Success = false

---

## Relationship Summary

### One-to-Many Relationships

1. **Users → BorrowRequests** (1:N)
   - One user can have many borrow requests
   - Foreign Key: BorrowRequests.UserId → Users.Id

2. **Users → LoginHistory** (1:N)
   - One user can have many login sessions
   - Foreign Key: LoginHistory.UserId → Users.Id

3. **Users → QrScanLogs** (1:N)
   - One user can scan many QR codes
   - Foreign Key: QrScanLogs.UserId → Users.Id

4. **Users → AuditLogs** (1:N)
   - One user can perform many actions
   - Foreign Key: AuditLogs.UserId → Users.Id

5. **Users → Notifications** (1:N)
   - One user can trigger many notifications
   - Foreign Key: Notifications.UserId → Users.Id

6. **Users → AdminMessages** (1:N)
   - One user can send many messages
   - Foreign Key: AdminMessages.UserId → Users.Id

7. **Users → EmailSendLogs** (1:N)
   - One user can receive many emails
   - Foreign Key: EmailSendLogs.UserId → Users.Id

8. **Products → BorrowRequests** (1:N)
   - One product can be borrowed many times
   - Foreign Key: BorrowRequests.ProductId → Products.Id

9. **Categories → Products** (1:N)
   - One category can have many products
   - Foreign Key: Products.Category → Categories.Name

10. **BorrowRequests → EmailSendLogs** (1:N)
    - One borrow request can generate many emails
    - Foreign Key: EmailSendLogs.RequestId → BorrowRequests.Id

---

## Data Types Mapping

### Firestore to MySQL Type Mapping

| Firestore Type | MySQL Type | Notes |
|----------------|------------|-------|
| String | VARCHAR(n) | Based on MaxLength attribute |
| String (TEXT) | TEXT | For large text fields |
| Integer | INT | For numeric values |
| Boolean | BOOLEAN/TINYINT(1) | True/False values |
| Timestamp | DATETIME | UTC timestamp |
| Dictionary | TEXT (JSON) | Stored as JSON string in MySQL |

---

## Indexes Summary

### Performance Indexes

**Users Table**:
- UNIQUE INDEX: Email
- INDEX: Role, Status

**Products Table**:
- INDEX: Category, Status, IsDeleted

**BorrowRequests Table**:
- INDEX: UserId, ProductId, Status, RequestedAt

**LoginHistory Table**:
- INDEX: UserId, Email, Timestamp

**QrScanLogs Table**:
- INDEX: EntityId, UserId, QrType, ScannedAt

**AuditLogs Table**:
- INDEX: Timestamp, UserId

---

## Constraints and Business Rules

### Primary Key Constraints
- All tables have a primary key (Id or Name for Categories)
- Primary keys are strings (50 chars) except Categories.Name (100 chars)

### Foreign Key Constraints
- Foreign keys maintain referential integrity
- Cascade rules: ON DELETE SET NULL for optional relationships

### Check Constraints (Business Logic)
1. **Users.Status**: Must be "pending", "approved", or "rejected"
2. **Users.Role**: Must be "user", "editor", or "admin"
3. **Products.Status**: Must be "available", "borrowed", or "broken"
4. **Products.Quantity**: Must be >= 0
5. **BorrowRequests.Status**: Must be "pending", "approved", "rejected", "return_requested", or "returned"
6. **BorrowRequests.FromDate**: Must be <= ToDate (if both provided)
7. **BorrowRequests.DueDate**: Must be >= BorrowDate (if both provided)

### Unique Constraints
- Users.Email: Must be unique across all users

### Default Values
- Users.Role: "user"
- Users.Status: "pending"
- Products.Status: "available"
- Products.Quantity: 0
- Products.IsDeleted: false
- BorrowRequests.Status: "pending"
- Notifications.Status: "unread"
- AdminMessages.Status: "unread"
- QrScanLogs.IsSuccessful: true

---

## Denormalization Strategy

The system uses strategic denormalization for performance:

1. **BorrowRequests.ProductName**: Denormalized from Products.Name
   - Reduces joins when displaying borrow requests
   - Updated when product name changes

2. **BorrowRequests.UserEmail**: Denormalized from Users.Email
   - Reduces joins when displaying borrow requests
   - Updated when user email changes

3. **LoginHistory.Email**: Denormalized from Users.Email
   - Historical record preservation
   - Not updated if user email changes

4. **QrScanLogs.UserEmail, UserRole**: Denormalized from Users
   - Captures user state at time of scan
   - Historical record preservation

5. **AuditLogs.UserEmail**: Denormalized from Users.Email
   - Historical record preservation
   - Not updated if user email changes

---

## Data Synchronization

### Dual Database Architecture

The system maintains data in both Firestore and MySQL:

1. **Primary Write**: Firestore (NoSQL)
   - All writes go to Firestore first
   - Real-time updates and queries

2. **Secondary Sync**: MySQL (Relational)
   - Synchronized via `DualDatabaseService`
   - Used for complex queries and reporting
   - Maintains referential integrity

3. **Sync Strategy**:
   - Immediate sync for critical operations
   - Batch sync for bulk operations
   - Retry mechanism for failed syncs

---

## Entity Cardinality Summary

| Relationship | Cardinality | Description |
|--------------|-------------|-------------|
| Users ↔ BorrowRequests | 1:N | One user, many requests |
| Users ↔ LoginHistory | 1:N | One user, many logins |
| Users ↔ QrScanLogs | 1:N | One user, many scans |
| Users ↔ AuditLogs | 1:N | One user, many actions |
| Users ↔ Notifications | 1:N | One user, many notifications |
| Users ↔ AdminMessages | 1:N | One user, many messages |
| Users ↔ EmailSendLogs | 1:N | One user, many emails |
| Products ↔ BorrowRequests | 1:N | One product, many requests |
| Categories ↔ Products | 1:N | One category, many products |
| BorrowRequests ↔ EmailSendLogs | 1:N | One request, many emails |

---

## Notes

1. **Soft Deletes**: Products use soft delete (IsDeleted flag) instead of physical deletion
2. **Timestamps**: All timestamps are stored in UTC
3. **String IDs**: All primary keys are strings (not auto-increment integers) for Firestore compatibility
4. **Nullable Fields**: Fields marked as nullable can be NULL in database
5. **TEXT Fields**: Large text fields use TEXT type in MySQL, no size limit in Firestore
6. **JSON Storage**: Metadata fields stored as JSON strings in MySQL, Dictionary objects in Firestore

---

## Version History

- **Version 1.0**: Initial ERD documentation
- **Date**: December 2025
- **System**: CWTP Asset Inventory Management System

---

## Contact

For questions or updates to this ERD, please contact the development team.



