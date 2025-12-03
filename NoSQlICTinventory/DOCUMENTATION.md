# CWTP Asset Inventory System - Documentation

## PART 2 — REQUIREMENT ANALYSIS

### 2.1 Software Requirements Specification (SRS)

#### Functional Requirements

**FR1: User Management**
- FR1.1: The system shall allow new users to register with email and password
- FR1.2: The system shall require admin approval before users can access the system
- FR1.3: The system shall support multiple user roles: Super Admin, Admin, Editor, User, and UserAdmin
- FR1.4: The system shall allow users to edit their profile (nickname, profile picture)
- FR1.5: The system shall allow super admin to delete user accounts
- FR1.6: The system shall track user login and logout history with timestamps

**FR2: Product Management**
- FR2.1: The system shall allow super admin to create, edit, and delete products
- FR2.2: The system shall automatically generate QR codes for each product
- FR2.3: The system shall support product categories (Laptop, Desktop, Camera, Printer, Monitor, Other, and custom categories)
- FR2.4: The system shall track product quantity and automatically update status based on availability
- FR2.5: The system shall support soft delete with recycle bin functionality
- FR2.6: The system shall allow product image upload via URL
- FR2.7: The system shall display product status: Available, Not Return Yet, Under Maintenance

**FR3: Borrowing Management**
- FR3.1: The system shall allow users to request borrowing of available products
- FR3.2: The system shall require users to specify borrowing period (from date and to date)
- FR3.3: The system shall require admin/editor approval for borrow requests
- FR3.4: The system shall generate QR codes for approved borrow requests
- FR3.5: The system shall allow users to request item return
- FR3.6: The system shall allow admin/editor to process returns and update product quantity
- FR3.7: The system shall support extension requests for borrowing periods
- FR3.8: The system shall allow super admin to bulk delete borrow requests
- FR3.9: The system shall allow super admin to export borrow history to CSV

**FR4: Authentication & Authorization**
- FR4.1: The system shall support email/password authentication for regular users
- FR4.2: The system shall support OTP (One-Time Password) verification for regular users
- FR4.3: The system shall require admin key for admin/editor/useradmin login
- FR4.4: The system shall implement role-based access control (RBAC)
- FR4.5: The system shall maintain user sessions with cookie-based authentication

**FR5: Dashboard & Reporting**
- FR5.1: The system shall provide role-specific dashboards (Super Admin, Admin, Editor, User)
- FR5.2: The system shall display statistics including:
  - Most borrowed products (with time range filters: 7, 30, 90 days)
  - Product status breakdown (donut chart)
  - Total products, total borrows, active borrows, pending requests
- FR5.3: The system shall track user system usage time
- FR5.4: The system shall display login history with login and logout timestamps

**FR6: Notifications**
- FR6.1: The system shall send email notifications for:
  - User registration approval/rejection
  - Borrow request approval/rejection
  - Borrow request reminders
  - Return confirmations

#### Non-Functional Requirements (Based on ISO 25010)

**NFR1: Usability**
- NFR1.1: The system shall provide an intuitive user interface with consistent navigation
- NFR1.2: The system shall use the Inter font family for consistent typography
- NFR1.3: The system shall provide responsive design for different screen sizes
- NFR1.4: The system shall display clear error messages and success notifications
- NFR1.5: The system shall provide welcome messages personalized with user nickname/email

**NFR2: Performance**
- NFR2.1: The system shall load pages within 2 seconds under normal load
- NFR2.2: The system shall support concurrent access by multiple users
- NFR2.3: The system shall efficiently handle product image loading and QR code generation
- NFR2.4: The system shall optimize database queries to minimize response time

**NFR3: Reliability**
- NFR3.1: The system shall maintain 99% uptime availability
- NFR3.2: The system shall implement soft delete to prevent accidental data loss
- NFR3.3: The system shall handle errors gracefully without crashing
- NFR3.4: The system shall maintain data integrity through validation and constraints

**NFR4: Security**
- NFR4.1: The system shall hash passwords using BCrypt before storage
- NFR4.2: The system shall implement role-based access control to restrict unauthorized access
- NFR4.3: The system shall track login history with IP addresses for security auditing
- NFR4.4: The system shall require admin key for privileged account access
- NFR4.5: The system shall implement session management with secure cookies
- NFR4.6: The system shall validate all user inputs to prevent injection attacks

**NFR5: Maintainability**
- NFR5.1: The system shall follow service-oriented architecture for modularity
- NFR5.2: The system shall use dependency injection for loose coupling
- NFR5.3: The system shall support both in-memory and Firestore database modes
- NFR5.4: The system shall provide clear code structure and documentation

**NFR6: Portability**
- NFR6.1: The system shall run on Windows, Linux, and macOS platforms
- NFR6.2: The system shall be deployable on cloud platforms (Azure, AWS, GCP)
- NFR6.3: The system shall use cross-platform technologies (.NET Core)

#### User Requirements

**UR1: Super Admin Requirements**
- UR1.1: Super admin must be able to manage all products (create, edit, delete, restore)
- UR1.2: Super admin must be able to view and manage all borrow requests
- UR1.3: Super admin must be able to approve/reject user registrations
- UR1.4: Super admin must be able to view statistics and reports
- UR1.5: Super admin must be able to export borrow history to CSV
- UR1.6: Super admin must be able to bulk delete borrow requests
- UR1.7: Super admin must be able to access recycle bin for deleted products

**UR2: Admin/Editor Requirements**
- UR2.1: Admin/Editor must be able to view product status
- UR2.2: Admin/Editor must be able to approve/reject borrow requests
- UR2.3: Admin/Editor must be able to process item returns
- UR2.4: Admin/Editor must be able to send reminders to users
- UR2.5: Admin/Editor must be able to view statistics
- UR2.6: Admin/Editor must be able to view login history

**UR3: User Requirements**
- UR3.1: Users must be able to browse available products
- UR3.2: Users must be able to request borrowing with specified dates
- UR3.3: Users must be able to view their borrowing history
- UR3.4: Users must be able to request item returns
- UR3.5: Users must be able to request extension for borrowing period
- UR3.6: Users must be able to view and download QR codes for approved borrows
- UR3.7: Users must be able to edit their profile

**UR4: UserAdmin Requirements**
- UR4.1: UserAdmin must have access to user view (product browsing)
- UR4.2: UserAdmin must use admin key for authentication

#### System Requirements

**Hardware Requirements:**
- Processor: Intel Core i3 or equivalent (minimum), Intel Core i5 or better (recommended)
- RAM: 4GB (minimum), 8GB or more (recommended)
- Storage: 500MB free disk space (minimum), 2GB (recommended)
- Network: Internet connection for Firestore database access
- Display: 1280x720 resolution (minimum), 1920x1080 or higher (recommended)

**Software Requirements:**
- Operating System: Windows 10/11, Linux (Ubuntu 20.04+), or macOS 10.15+
- .NET Runtime: .NET 8.0 SDK or Runtime
- Web Browser: Google Chrome 90+, Microsoft Edge 90+, Firefox 88+, or Safari 14+
- Database: Google Cloud Firestore (cloud-based, no local installation required)
- Email Service: SMTP server for email notifications (optional)

---

### 2.2 Requirement Models

#### a. Entity Relationship Diagram (ERD)

```
┌─────────────────┐
│    AppUser      │
├─────────────────┤
│ Id (PK)         │
│ Email           │
│ PasswordHash    │
│ Role            │
│ Status          │
│ CreatedAt       │
│ ApprovedAt      │
│ LastLoginAt     │
│ Nickname        │
│ ProfilePictureUrl│
└────────┬────────┘
         │
         │ 1
         │
         │ N
┌────────▼────────┐
│ BorrowRequest   │
├─────────────────┤
│ Id (PK)         │
│ ProductId (FK)  │──┐
│ UserId (FK)     │  │
│ ProductName     │  │
│ UserEmail       │  │
│ Status          │  │
│ Reason          │  │
│ RequestedAt     │  │
│ ProcessedAt     │  │
│ ProcessedBy     │  │
│ FromDate        │  │
│ ToDate          │  │
│ BorrowDate      │  │
│ DueDate         │  │
│ ReturnDate      │  │
│ QrCodeUrl       │  │
│ ExtensionRequestDate│
│ ExtensionToDate │  │
│ ExtensionStatus │  │
└─────────────────┘  │
                     │
                     │ N
         ┌───────────┘
         │
         │ 1
┌────────▼────────┐
│    Product      │
├─────────────────┤
│ Id (PK)         │
│ Name            │
│ Description     │
│ Category        │
│ Quantity        │
│ ImageUrl        │
│ QrUrl           │
│ QrData          │
│ Status          │
│ LastUpdatedBy   │
│ LastUpdatedAt   │
│ IsDeleted       │
│ DeletedAt       │
│ DeletedBy       │
└─────────────────┘

┌─────────────────┐
│  LoginHistory   │
├─────────────────┤
│ Id (PK)         │
│ UserId (FK)     │──┐
│ Email           │  │
│ Timestamp       │  │
│ LogoutTimestamp │  │
│ IpAddress       │  │
└─────────────────┘  │
                     │
                     │ N
         ┌───────────┘
         │
         │ 1
┌────────▼────────┐
│    AppUser      │
└─────────────────┘
```

**Relationships:**
- AppUser (1) ──< (N) BorrowRequest: One user can have many borrow requests
- Product (1) ──< (N) BorrowRequest: One product can have many borrow requests
- AppUser (1) ──< (N) LoginHistory: One user can have many login history records

#### b. Data Flow Diagram (DFD)

**Context Diagram (Level 0):**

```
                    ┌─────────────────────┐
                    │                     │
    User            │                     │
    ────┐          │                     │
        │          │                     │
        │          │   Inventory         │
        │          │   Management        │
        │          │   System            │
        │          │                     │
        │          │                     │
    ────┘          │                     │
                   └─────────────────────┘
                            │
                            │
        ┌───────────────────┼───────────────────┐
        │                   │                   │
        ▼                   ▼                   ▼
   ┌────────┐         ┌──────────┐       ┌──────────┐
   │Firestore│         │Email     │       │QR Code   │
   │Database │         │Service   │       │Generator │
   └────────┘         └──────────┘       └──────────┘
```

**Level 1 Diagram:**

```
┌─────────────────────────────────────────────────────────────┐
│                    Inventory Management System              │
│                                                             │
│  ┌──────────────┐      ┌──────────────┐                   │
│  │  1.0 User    │      │  2.0 Product │                   │
│  │  Management  │      │  Management  │                   │
│  └──────┬───────┘      └──────┬───────┘                   │
│         │                     │                             │
│         │                     │                             │
│  ┌──────▼─────────────────────▼───────┐                   │
│  │  3.0 Borrowing Management          │                   │
│  └──────┬─────────────────────┬───────┘                   │
│         │                     │                             │
│  ┌──────▼───────┐    ┌────────▼────────┐                  │
│  │  4.0         │    │  5.0            │                  │
│  │  Authentication│  │  Reporting &   │                  │
│  │  & Authorization│ │  Statistics    │                  │
│  └──────┬───────┘    └─────────────────┘                  │
│         │                                                   │
│  ┌──────▼───────┐                                          │
│  │  6.0         │                                          │
│  │  Notification│                                         │
│  │  Service     │                                          │
│  └──────────────┘                                          │
└─────────────────────────────────────────────────────────────┘
         │              │              │              │
         │              │              │              │
         ▼              ▼              ▼              ▼
    ┌────────┐    ┌──────────┐   ┌──────────┐  ┌──────────┐
    │Firestore│    │Email     │   │QR Code   │  │Login     │
    │Database │    │Service   │   │Service   │  │History   │
    └────────┘    └──────────┘   └──────────┘  └──────────┘
```

**Process Descriptions:**
- **1.0 User Management**: Handles user registration, approval, profile management
- **2.0 Product Management**: Handles product CRUD operations, QR code generation
- **3.0 Borrowing Management**: Handles borrow requests, approvals, returns, extensions
- **4.0 Authentication & Authorization**: Handles login, logout, OTP, role-based access
- **5.0 Reporting & Statistics**: Generates reports, statistics, charts
- **6.0 Notification Service**: Sends email notifications for various events

#### c. Data Dictionary

**AppUser Collection:**

| Field Name | Description | Type | Sample |
|------------|-------------|------|--------|
| Id | Unique user identifier | string | "abc123def456" |
| Email | User email address (unique) | string | "user@example.com" |
| PasswordHash | BCrypt hashed password | string | "$2a$11$..." |
| Role | User role (admin, editor, user, useradmin) | string | "user" |
| Status | Account status (pending, approved, rejected) | string | "approved" |
| CreatedAt | Account creation timestamp | Timestamp | 2024-01-15 10:30:00 |
| ApprovedAt | Account approval timestamp | Timestamp? | 2024-01-16 09:00:00 |
| LastLoginAt | Last login timestamp | Timestamp? | 2024-01-20 14:25:00 |
| Nickname | User display name | string? | "John Doe" |
| ProfilePictureUrl | URL to profile picture | string? | "https://..." |

**Product Collection:**

| Field Name | Description | Type | Sample |
|------------|-------------|------|--------|
| Id | Unique product identifier | string | "prod_xyz789" |
| Name | Product name | string | "Dell Laptop XPS 15" |
| Description | Product description | string | "High-performance laptop..." |
| Category | Product category | string | "Laptop" |
| Quantity | Available quantity | int | 5 |
| ImageUrl | Product image URL | string | "https://..." |
| QrUrl | QR code image URL | string | "/qr/qr_prod_xyz789.png" |
| QrData | QR code data/content | string | "/User/ProductDetail/prod_xyz789" |
| Status | Product status (available, borrowed, broken) | string | "available" |
| LastUpdatedBy | Email of last updater | string | "admin@example.com" |
| LastUpdatedAt | Last update timestamp | Timestamp | 2024-01-18 11:20:00 |
| IsDeleted | Soft delete flag | bool | false |
| DeletedAt | Deletion timestamp | Timestamp? | null |
| DeletedBy | Email of deleter | string? | null |

**BorrowRequest Collection:**

| Field Name | Description | Type | Sample |
|------------|-------------|------|--------|
| Id | Unique request identifier | string | "req_abc123" |
| ProductId | Reference to product | string | "prod_xyz789" |
| ProductName | Product name (denormalized) | string | "Dell Laptop XPS 15" |
| UserId | Reference to user | string | "abc123def456" |
| UserEmail | User email (denormalized) | string | "user@example.com" |
| Status | Request status (pending, approved, rejected, returned) | string | "approved" |
| Reason | Borrowing reason | string? | "For project presentation" |
| RequestedAt | Request creation timestamp | Timestamp | 2024-01-20 09:00:00 |
| ProcessedAt | Processing timestamp | Timestamp? | 2024-01-20 10:30:00 |
| ProcessedBy | Email of processor | string? | "admin@example.com" |
| RejectionReason | Reason for rejection | string? | null |
| FromDate | User requested start date | Timestamp? | 2024-01-21 08:00:00 |
| ToDate | User requested end date | Timestamp? | 2024-01-25 17:00:00 |
| BorrowDate | Actual borrow date | Timestamp? | 2024-01-21 08:00:00 |
| DueDate | Calculated due date | Timestamp? | 2024-01-25 17:00:00 |
| ReturnDate | Actual return date | Timestamp? | null |
| QrCodeUrl | QR code URL for this request | string? | "/qr/qr_req_abc123.png" |
| ExtensionRequestDate | Extension request timestamp | Timestamp? | null |
| ExtensionToDate | New requested end date | Timestamp? | null |
| ExtensionStatus | Extension status (pending, approved, rejected) | string? | null |
| ExtensionApprovedDate | Extension approval timestamp | Timestamp? | null |
| ExtensionApprovedBy | Email of extension approver | string? | null |

**LoginHistory Collection:**

| Field Name | Description | Type | Sample |
|------------|-------------|------|--------|
| Id | Unique history record identifier | string | "hist_xyz123" |
| UserId | Reference to user | string | "abc123def456" |
| Email | User email (denormalized) | string | "user@example.com" |
| Timestamp | Login timestamp | Timestamp | 2024-01-20 14:25:00 |
| LogoutTimestamp | Logout timestamp | Timestamp? | 2024-01-20 18:30:00 |
| IpAddress | IP address of login | string | "192.168.1.100" |

#### d. Flowchart - Main System Process

```
                    START
                      │
                      ▼
            ┌─────────────────┐
            │  User Login      │
            └────────┬─────────┘
                     │
                     ▼
            ┌─────────────────┐
            │  Authenticate    │
            │  User            │
            └────────┬─────────┘
                     │
          ┌──────────┴──────────┐
          │                     │
          ▼                     ▼
    ┌──────────┐         ┌──────────┐
    │  Regular │         │  Admin/  │
    │  User    │         │  Editor  │
    └────┬─────┘         └────┬─────┘
         │                    │
         │                    │
    ┌────▼────────────────────▼────┐
    │  Role-Based Dashboard         │
    └────┬────────────────────┬─────┘
         │                    │
    ┌────▼────┐          ┌────▼────┐
    │ Browse  │          │ Manage   │
    │Products │          │Products  │
    └────┬────┘          └────┬─────┘
         │                    │
         │                    │
    ┌────▼────────────────────▼────┐
    │  Request to Borrow             │
    └────┬───────────────────────────┘
         │
         ▼
    ┌─────────────────┐
    │  Admin/Editor   │
    │  Approval       │
    └────┬────────────┘
         │
    ┌────┴────┐
    │         │
    ▼         ▼
┌──────┐  ┌──────┐
│Approve│  │Reject│
└───┬───┘  └───┬──┘
    │          │
    │          └─────────┐
    │                    │
    ▼                    ▼
┌─────────────┐    ┌──────────┐
│Generate QR  │    │Notify    │
│Code         │    │User      │
└──────┬──────┘    └──────────┘
       │
       ▼
┌─────────────┐
│Update       │
│Product      │
│Quantity     │
└──────┬──────┘
       │
       ▼
┌─────────────┐
│User Borrows│
│Item         │
└──────┬──────┘
       │
       ▼
┌─────────────┐
│Request      │
│Return       │
└──────┬──────┘
       │
       ▼
┌─────────────┐
│Process      │
│Return       │
└──────┬──────┘
       │
       ▼
┌─────────────┐
│Update       │
│Product      │
│Quantity     │
└──────┬──────┘
       │
       ▼
      END
```

---

### 2.3 SDLC Model Used

**Selected Model: Agile Methodology (Scrum Framework)**

**Explanation:**

The CWTP Asset Inventory System was developed using the **Agile/Scrum methodology** because it best fits the project requirements for the following reasons:

1. **Iterative Development**: The system required continuous refinement based on user feedback. Features were developed in sprints, allowing for incremental improvements and adjustments.

2. **Changing Requirements**: During development, requirements evolved (e.g., removal of queuing logic, addition of QR code generation, changes to borrowing workflow). Agile's flexibility allowed these changes to be incorporated without major restructuring.

3. **User-Centric Approach**: The system serves multiple user roles (Super Admin, Admin, Editor, User, UserAdmin) with different needs. Agile's focus on user stories and regular feedback ensured each role's requirements were properly addressed.

4. **Rapid Prototyping**: Features like dashboards, statistics, and product management were prototyped quickly and refined based on user testing and feedback.

5. **Collaborative Development**: The modular service-oriented architecture (ProductService, BorrowingService, UserService, etc.) aligns with Agile's emphasis on team collaboration and parallel development.

**How Agile was Utilized:**

- **Sprint Planning**: Features were broken down into user stories (e.g., "As a user, I want to request borrowing with specific dates")
- **Daily Standups**: Development progress was tracked through iterative feature additions
- **Sprint Reviews**: Each major feature (user management, product management, borrowing system, statistics) was developed and tested as a complete increment
- **Retrospectives**: Code refactoring occurred after each major feature (e.g., removing queuing logic, improving status display)
- **Continuous Integration**: The system supports both in-memory and Firestore modes, allowing for continuous testing and deployment

**Sprint Breakdown (Retrospective):**
- **Sprint 1**: User authentication and registration system
- **Sprint 2**: Product management (CRUD operations)
- **Sprint 3**: Borrowing request and approval workflow
- **Sprint 4**: QR code generation and integration
- **Sprint 5**: Statistics and reporting features
- **Sprint 6**: UI/UX improvements and refinements
- **Sprint 7**: Additional features (recycle bin, CSV export, profile management)

This Agile approach ensured the system could adapt to changing requirements while maintaining code quality and user satisfaction.

---

## PART 3 — SYSTEM DESIGN

### 3.1 Application of Design Principles

#### Abstraction
The system applies abstraction by hiding complex implementation details from users and presenting only essential information. For example, users see product availability status without knowing the internal logic of quantity management. The authentication process abstracts password hashing (BCrypt) and session management, allowing users to simply log in with credentials. Service classes like `ProductService` and `BorrowingService` abstract database operations, so pages don't need to know whether data comes from Firestore or in-memory storage. This abstraction simplifies the user interface and makes the system easier to maintain and modify.

#### Modularity
The system is designed with high modularity, where each major functionality is separated into independent service modules. User management is handled by `UserService`, product operations by `ProductService`, borrowing workflows by `BorrowingService`, and authentication by `OtpService` and `LoginHistoryService`. Each service can be developed, tested, and maintained independently. The Razor Pages are organized by role (Admin, Editor, User) and functionality, creating clear boundaries. This modular design allows developers to work on different features simultaneously without conflicts and makes it easy to add new features or modify existing ones without affecting other modules.

#### Problem Partitioning
The system applies problem partitioning by breaking down the complex inventory management problem into smaller, manageable sub-problems. The main problem is divided into: user management (registration, approval, profiles), product management (CRUD, categories, QR codes), borrowing management (requests, approvals, returns), authentication (login, OTP, sessions), and reporting (statistics, history). Each sub-problem is handled by dedicated services and pages. This partitioning makes the system easier to understand, develop, and debug. It also allows for parallel development where different team members can work on different partitions simultaneously.

#### Bottom-up Approach
The system was developed using a bottom-up approach, starting with foundational components and building upward. Development began with core services (`UserService`, `ProductService`, `BorrowingService`) that handle basic CRUD operations. These services were then integrated into page models (Razor Pages), which combine multiple services to provide complete functionality. Finally, the user interface (Razor views) was built on top of these page models. This approach ensured that each layer was thoroughly tested before building the next, resulting in a stable foundation. The bottom-up approach also allowed for early testing of core functionality and made it easier to identify and fix issues at the service level before they affected the entire system.

### 3.2 System Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                         USER LAYER                           │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐   │
│  │  Super   │  │  Admin   │  │  Editor  │  │   User   │   │
│  │  Admin   │  │          │  │          │  │          │   │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘  └────┬─────┘   │
└───────┼─────────────┼─────────────┼─────────────┼──────────┘
        │             │             │             │
        └─────────────┴─────────────┴─────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────┐
│                    PRESENTATION LAYER                        │
│  ┌──────────────────────────────────────────────────────┐  │
│  │              Razor Pages (ASP.NET Core)               │  │
│  │  ┌────────────┐  ┌────────────┐  ┌────────────┐     │  │
│  │  │   Admin    │  │   Editor   │  │    User    │     │  │
│  │  │   Pages    │  │   Pages    │  │   Pages    │     │  │
│  │  └────────────┘  └────────────┘  └────────────┘     │  │
│  └──────────────────────────────────────────────────────┘  │
└───────────────────────────┬─────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                    APPLICATION LAYER                         │
│  ┌──────────────────────────────────────────────────────┐  │
│  │                    Service Modules                    │  │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐│  │
│  │  │ UserService  │  │ProductService│  │Borrowing     ││  │
│  │  │              │  │              │  │Service       ││  │
│  │  └──────────────┘  └──────────────┘  └──────────────┘│  │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐│  │
│  │  │ OtpService   │  │EmailService │  │QrCodeService ││  │
│  │  │              │  │             │  │              ││  │
│  │  └──────────────┘  └──────────────┘  └──────────────┘│  │
│  │  ┌──────────────┐  ┌──────────────┐                 │  │
│  │  │LoginHistory  │  │AuditService │                 │  │
│  │  │Service       │  │             │                 │  │
│  │  └──────────────┘  └──────────────┘                 │  │
│  └──────────────────────────────────────────────────────┘  │
└───────────────────────────┬─────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                      DATA LAYER                              │
│  ┌──────────────────────────────────────────────────────┐  │
│  │              Google Cloud Firestore                   │  │
│  │  ┌────────────┐  ┌────────────┐  ┌────────────┐     │  │
│  │  │  AppUser   │  │  Product   │  │BorrowRequest│    │  │
│  │  │ Collection │  │ Collection │  │ Collection  │     │  │
│  │  └────────────┘  └────────────┘  └────────────┘     │  │
│  │  ┌────────────┐                                     │  │
│  │  │LoginHistory│                                     │  │
│  │  │ Collection │                                     │  │
│  │  └────────────┘                                     │  │
│  └──────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                  EXTERNAL COMPONENTS                         │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐       │
│  │   SMTP       │  │   QR Code    │  │  Firebase   │       │
│  │  Email       │  │  Generator   │  │  Cloud      │       │
│  │  Server      │  │  (QRCoder)   │  │  Services   │       │
│  └──────────────┘  └──────────────┘  └──────────────┘       │
└─────────────────────────────────────────────────────────────┘
```

**Architecture Explanation:**

The system follows a three-tier architecture pattern:

1. **Presentation Layer**: Razor Pages handle user interactions and display data. Pages are organized by user roles (Admin, Editor, User) with role-specific views and functionality.

2. **Application Layer**: Service modules encapsulate business logic. Each service is responsible for a specific domain (users, products, borrowing, authentication). Services communicate with the data layer and provide clean interfaces to the presentation layer.

3. **Data Layer**: Google Cloud Firestore (NoSQL database) stores all persistent data in collections. The system supports both Firestore and in-memory storage modes for development flexibility.

4. **External Components**: SMTP server for email notifications, QR code generation library (QRCoder), and Firebase Cloud Services for database and authentication infrastructure.

This architecture ensures separation of concerns, making the system maintainable, scalable, and testable.

### 3.3 User Interface (UI) Design

#### Wireframe 1: Login Page

```
┌─────────────────────────────────────────────────────────┐
│                    Browser Window                        │
├─────────────────────────────────────────────────────────┤
│                                                         │
│              ┌─────────────────────────┐                │
│              │                         │                │
│              │    [CWTP Logo/Icon]     │                │
│              │                         │                │
│              │  CWTP Asset Inventory   │                │
│              │      System             │                │
│              │                         │                │
│              │  Companion With The Poor│                │
│              │                         │                │
│              └─────────────────────────┘                │
│                                                         │
│              ┌─────────────────────────┐                │
│              │                         │                │
│              │  Email: [____________]   │                │
│              │                         │                │
│              │  Password: [_________]   │                │
│              │                         │                │
│              │  [ ] Remember Me         │                │
│              │                         │                │
│              │  [   Login Button   ]    │                │
│              │                         │                │
│              │  [Request OTP Button]   │                │
│              │                         │                │
│              │  For Admin/Editor:      │                │
│              │  Admin Key: [______]   │                │
│              │                         │                │
│              │  [Forgot Password?]     │                │
│              │                         │                │
│              └─────────────────────────┘                │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

#### Wireframe 2: Dashboard (Admin View)

```
┌─────────────────────────────────────────────────────────┐
│  [☰] Sidebar  │  Dashboard - CWTP Asset Inventory       │
├───────────────┼─────────────────────────────────────────┤
│               │                                         │
│  MAIN         │  Welcome back, Admin!                  │
│  [🏠] Dashboard│  Here's a quick overview...            │
│               │                                         │
│  MANAGEMENT   │  ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐  │
│  [📦] Product │  │Total │ │Total │ │Pending│ │Active│  │
│  [📋] Inventory│ │Products│ │Users │ │Requests│ │Borrows│ │
│  [➕] Add      │  │  50  │ │  25  │ │   5   │ │  12  │  │
│  [👥] Users    │  └──────┘ └──────┘ └──────┘ └──────┘  │
│  [📥] Borrow   │                                         │
│  [📊] Statistics│  Quick Actions:                        │
│  [🗑️] Recycle  │  [Product Status] [Items Borrowed]      │
│               │                                         │
│  SYSTEM       │  User Management:                        │
│  [🔧] Firebase │  ┌─────────────────────────────────┐  │
│               │  │ Name    │ Email    │ Role │ Status│  │
│  ACCOUNT      │  ├─────────────────────────────────┤  │
│  [🚪] Logout  │  │ John    │ j@ex.com │ User │ ✓    │  │
│               │  │ Jane    │ j2@ex.com│ Admin│ ✓    │  │
│               │  └─────────────────────────────────┘  │
│               │                                         │
│               │  Recent Activity:                       │
│               │  • Product "Laptop" was borrowed        │
│               │  • New user registered                  │
└───────────────┴─────────────────────────────────────────┘
```

#### Wireframe 3: Borrow Request Page (Transaction Page)

```
┌─────────────────────────────────────────────────────────┐
│  [☰] Sidebar  │  Borrow Requests                        │
├───────────────┼─────────────────────────────────────────┤
│               │                                         │
│  MAIN         │  ┌───────────────────────────────────┐  │
│  [🏠] Dashboard│  │ Filter: [All ▼] [Search: ____] │  │
│               │  └───────────────────────────────────┘  │
│  MANAGEMENT   │                                         │
│  [📦] Products │  ┌───────────────────────────────────┐  │
│  [📥] Borrow   │  │ ☑ │ Product  │ User    │ Status   │  │
│     Requests  │  ├───────────────────────────────────┤  │
│  [📊] Statistics│  │ ☑ │ Laptop   │ user@ex │ Pending  │  │
│               │  │   │          │         │ [Approve]│  │
│               │  │   │          │         │ [Reject] │  │
│               │  ├───────────────────────────────────┤  │
│               │  │ ☑ │ Camera   │ user2@ex│ Approved │  │
│               │  │   │          │         │ [View]  │  │
│               │  ├───────────────────────────────────┤  │
│               │  │ ☐ │ Monitor  │ user3@ex│ Returned │  │
│               │  └───────────────────────────────────┘  │
│               │                                         │
│               │  Request Details (Modal):               │
│               │  ┌───────────────────────────────────┐  │
│               │  │ Product: Dell Laptop XPS 15       │  │
│               │  │ User: user@example.com           │  │
│               │  │ Reason: For project presentation │  │
│               │  │ From Date: 2024-01-21 08:00      │  │
│               │  │ To Date: 2024-01-25 17:00        │  │
│               │  │                                   │  │
│               │  │ [Approve] [Reject] [Cancel]      │  │
│               │  └───────────────────────────────────┘  │
│               │                                         │
│               │  [Delete Selected] [Export CSV]         │
└───────────────┴─────────────────────────────────────────┘
```

---

## PART 4 — SOFTWARE QUALITY (ISO 25010)

### Functionality
The system meets functionality requirements by providing all core features needed for inventory management. Users can register, log in with OTP verification, browse products, request borrowing with specific dates, and manage their borrows. Administrators can approve/reject requests, manage products, view statistics, and export data. The system correctly handles product quantity updates, status changes, and QR code generation. All functional requirements specified in the SRS are implemented and working as expected, ensuring the system performs its intended purpose effectively.

### Usability
The system prioritizes usability through an intuitive interface design. The Inter font family provides consistent typography across all pages, and role-based dashboards show only relevant information to each user type. Clear navigation sidebars, welcome messages with user names, and color-coded status badges (green for available, red for not returned, orange for maintenance) make information easy to understand. Error messages are displayed clearly, and success notifications confirm user actions. The responsive design adapts to different screen sizes, and the consistent UI/UX patterns reduce the learning curve for new users.

### Performance Efficiency
The system is designed for efficient performance through optimized database queries and service architecture. Product and user data are fetched asynchronously, reducing page load times. The system supports both Firestore (cloud) and in-memory storage modes, allowing for fast development and testing. QR code generation is performed asynchronously and cached, preventing delays in user interactions. Statistics calculations are optimized to handle large datasets efficiently. The modular service architecture allows for parallel processing of independent operations, improving overall system responsiveness.

### Reliability
The system ensures reliability through multiple mechanisms. Soft delete functionality prevents accidental data loss by moving deleted items to a recycle bin instead of permanent deletion. Error handling is implemented throughout the application to gracefully handle exceptions without crashing. The system maintains data integrity through validation at both client and server sides. Login history tracking with logout timestamps provides audit trails for security. The dual-mode storage (Firestore and in-memory) ensures the system can function even if cloud services are temporarily unavailable during development.

### Security
Security is a top priority, implemented through multiple layers. Passwords are hashed using BCrypt before storage, ensuring they cannot be retrieved even if the database is compromised. Role-based access control (RBAC) restricts users to appropriate functionality based on their role. Admin/Editor accounts require an additional admin key for authentication. Session management uses secure cookies with expiration and sliding renewal. Login history tracks IP addresses for security auditing. Input validation prevents SQL injection and XSS attacks. OTP verification adds an extra layer of security for regular user logins.

### Maintainability
The system is highly maintainable due to its service-oriented architecture and modular design. Each service (UserService, ProductService, BorrowingService, etc.) is independent and can be modified without affecting others. Dependency injection allows for easy testing and replacement of components. Clear separation between presentation (Razor Pages), business logic (Services), and data access (Firestore) makes the codebase easy to understand and modify. Consistent naming conventions and code organization facilitate future enhancements. The system supports both production (Firestore) and development (in-memory) modes, making testing and debugging straightforward.

### Portability
The system is portable across different platforms and environments. Built on .NET 8.0, it runs on Windows, Linux, and macOS. The cloud-based Firestore database eliminates the need for local database installation. The system can be deployed on various cloud platforms (Azure, AWS, GCP) or on-premises servers. Browser compatibility ensures the web interface works on Chrome, Edge, Firefox, and Safari. The in-memory mode allows the system to run without any external dependencies for development purposes, making it easy to set up in any environment.

---

## PART 5 — BASIC SOFTWARE TESTING

### 5.1 Types of Testing Used

#### Unit Testing
Unit testing was performed on individual service components to ensure each module functions correctly in isolation. Services like `ProductService`, `UserService`, and `BorrowingService` were tested independently to verify CRUD operations, data validation, and business logic. For example, `ProductService.CreateAsync()` was tested to ensure it correctly generates product IDs, sets default status based on quantity, and generates QR codes. Unit testing helped identify and fix issues early in development, ensuring each component works as expected before integration.

#### System Testing
System testing was conducted to verify that all integrated components work together correctly. End-to-end workflows were tested, such as the complete borrowing process: user registration → login → browse products → request borrowing → admin approval → QR code generation → return processing. The system was tested with different user roles to ensure proper access control and functionality. Database operations, email notifications, and QR code generation were tested in integrated scenarios. System testing ensured that the application meets all functional requirements and works correctly as a complete system.

#### Acceptance Testing
Acceptance testing was performed to validate that the system meets user requirements and business needs. Real-world scenarios were tested, such as multiple users borrowing different products simultaneously, administrators managing large numbers of products, and generating reports for decision-making. The system was tested for usability, ensuring that users can complete tasks without confusion. Performance was validated under normal load conditions. Acceptance testing confirmed that the system is ready for deployment and meets stakeholder expectations.

### 5.2 Sample Test Cases

| Test Case ID | Description | Steps | Expected Result | Status |
|--------------|-------------|-------|-----------------|--------|
| TC001 | Login with valid credentials (Regular User) | 1. Navigate to login page<br>2. Enter valid email and password<br>3. Click "Request OTP"<br>4. Enter OTP received via email<br>5. Click "Login" | User is redirected to User Dashboard. Welcome message displays user's nickname/email. | Pass/Fail |
| TC002 | Login with invalid password | 1. Navigate to login page<br>2. Enter valid email but incorrect password<br>3. Click "Request OTP" | Error message "Invalid credentials" is displayed. OTP is not sent. | Pass/Fail |
| TC003 | Admin login with admin key | 1. Navigate to login page<br>2. Enter admin email and password<br>3. Enter correct admin key<br>4. Click "Login" | Admin is redirected to Admin Dashboard. All admin features are accessible. | Pass/Fail |
| TC004 | Create new product (Super Admin) | 1. Login as super admin<br>2. Navigate to "Add Product"<br>3. Fill in product name, category, description, quantity<br>4. Enter image URL<br>5. Click "Create Product" | Product is created successfully. QR code is generated. Success message is displayed. Product appears in Inventory page. | Pass/Fail |
| TC005 | Request to borrow product (User) | 1. Login as regular user<br>2. Browse products and select an available product<br>3. Click "Request to Borrow"<br>4. Enter borrowing reason<br>5. Select From Date and To Date<br>6. Click "Submit Request" | Borrow request is created with status "pending". Request appears in user's "My Borrows" page. Admin receives notification. | Pass/Fail |
| TC006 | Approve borrow request (Admin) | 1. Login as admin<br>2. Navigate to "Borrow Requests"<br>3. Select a pending request<br>4. Review request details<br>5. Click "Approve" | Request status changes to "approved". Product quantity decreases by 1. QR code is generated for the request. Email notification is sent to user. | Pass/Fail |
| TC007 | Process item return (Editor) | 1. Login as editor<br>2. Navigate to "Borrowed Items"<br>3. Find an approved borrow request<br>4. Click "Process Return"<br>5. Confirm return | Request status changes to "returned". Product quantity increases by 1. Return date is recorded. User is notified via email. | Pass/Fail |
| TC008 | Export borrow history to CSV (Super Admin) | 1. Login as super admin<br>2. Navigate to "Borrow Requests"<br>3. Click "Export CSV" button | CSV file is downloaded containing all borrow request data including product name, user email, dates, and status. File can be opened in Excel. | Pass/Fail |
| TC009 | Delete product (Soft Delete) | 1. Login as super admin<br>2. Navigate to "Inventory"<br>3. Select a product<br>4. Click "Delete"<br>5. Confirm deletion | Product is moved to Recycle Bin (IsDeleted = true). Product no longer appears in main inventory. Product can be restored from Recycle Bin. | Pass/Fail |
| TC010 | View statistics dashboard | 1. Login as admin<br>2. Navigate to "Statistics"<br>3. View charts and KPIs<br>4. Change time range filter (7, 30, 90 days) | Statistics page displays: Total Products, Total Borrows, Active Borrows, Pending Requests. Bar chart shows most borrowed products. Donut chart shows product status breakdown. Charts update when time range is changed. | Pass/Fail |

---

## Document Version
- **Version**: 2.0
- **Date**: January 2024
- **Author**: Development Team
- **Status**: Final

