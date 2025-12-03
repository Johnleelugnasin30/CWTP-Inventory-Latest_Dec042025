# Level 1 Data Flow Diagram
## CWTP Asset Inventory Management System

---

## Overview

A Level 1 DFD decomposes the Level 0 context diagram into major processes within the system, showing how data flows between processes, data stores, and external entities.

---

## Major Processes Identified

1. **1.0 User Authentication & Authorization**
2. **2.0 User Management**
3. **3.0 Product Management**
4. **4.0 Borrowing/Return Management**
5. **5.0 QR Code Management**
6. **6.0 Analytics & Reporting**
7. **7.0 Email Notification Service**
8. **8.0 Audit Logging**

---

## Data Stores

- **D1**: Users (Firestore)
- **D2**: Products (Firestore)
- **D3**: Borrow Requests (Firestore)
- **D4**: Login History (Firestore)
- **D5**: Audit Logs (Firestore)
- **D6**: QR Scan Logs (Firestore)
- **D7**: MySQL Database (Synchronized Data)
- **D8**: Cache (In-Memory)

---

## Visual Representation

```
┌─────────────┐
│   Admin     │
└──────┬──────┘
       │
       │ Login Credentials
       │ User Mgmt Requests
       │ Product Mgmt Requests
       │ Borrow Decisions
       │ Analytics Queries
       │
┌──────▼──────────────────────────────────────────────────────────────────┐
│                                                                          │
│                    CWTP Asset Inventory Management System              │
│                                                                          │
│  ┌──────────────────────┐         ┌──────────────────────┐            │
│  │  1.0 User Auth &      │         │  2.0 User             │            │
│  │     Authorization     │────────▶│     Management       │            │
│  └──────────────────────┘         └──────────────────────┘            │
│         │                                   │                             │
│         │                                   │                             │
│         │                                   │                             │
│  ┌──────▼──────────────────┐      ┌────────▼────────┐                  │
│  │  3.0 Product            │      │  4.0 Borrowing/ │                  │
│  │     Management          │◀─────│     Return      │                  │
│  └─────────────────────────┘      │     Management  │                  │
│         │                          └─────────────────┘                  │
│         │                                   │                             │
│         │                                   │                             │
│  ┌──────▼──────────────────┐      ┌────────▼────────┐                  │
│  │  5.0 QR Code            │      │  6.0 Analytics  │                  │
│  │     Management          │      │     & Reporting │                  │
│  └─────────────────────────┘      └─────────────────┘                  │
│         │                                   │                             │
│         │                                   │                             │
│  ┌──────▼──────────────────┐      ┌────────▼────────┐                  │
│  │  7.0 Email              │      │  8.0 Audit      │                  │
│  │     Notification        │      │     Logging     │                  │
│  └─────────────────────────┘      └─────────────────┘                  │
│                                                                          │
└──────────────────────────────────────────────────────────────────────────┘
       │                    │                    │                    │
       │                    │                    │                    │
  ┌────▼────┐         ┌─────▼─────┐        ┌─────▼─────┐       ┌─────▼─────┐
  │  D1     │         │  D2       │        │  D3       │       │  D4       │
  │ Users   │         │ Products  │        │ Borrow    │       │ Login     │
  │(Firestore)│       │(Firestore)│      │ Requests  │       │ History   │
  └─────────┘         └──────────┘        │(Firestore)│       │(Firestore)│
                                            └───────────┘       └───────────┘
       │                    │                    │                    │
       │                    │                    │                    │
  ┌────▼────┐         ┌─────▼─────┐        ┌─────▼─────┐       ┌─────▼─────┐
  │  D5     │         │  D6       │        │  D7       │       │  D8       │
  │ Audit   │         │ QR Scan   │        │ MySQL     │       │ Cache     │
  │ Logs    │         │ Logs      │        │ Database  │       │(Memory)   │
  │(Firestore)│       │(Firestore)│      │(Sync)     │       └───────────┘
  └─────────┘         └──────────┘        └───────────┘
```

---

## Process Details

### 1.0 User Authentication & Authorization

**Purpose**: Handles user login, logout, password management, and session management.

**Inputs**:
- Login credentials (from Admin, Editor, User)
- Logout requests
- Password reset requests

**Outputs**:
- Authentication results (success/failure)
- Session tokens
- User role information
- Login history records

**Data Flows**:
- **From External Entities**: Login credentials → 1.0
- **To D1 (Users)**: Read user data, Update last login
- **To D4 (Login History)**: Write login/logout records
- **To D5 (Audit Logs)**: Write authentication events
- **To D7 (MySQL)**: Sync login history
- **To 2.0 (User Management)**: User data for authorization
- **To External Entities**: Authentication results, Session info

**Sub-processes** (conceptual):
- 1.1 Validate Credentials
- 1.2 Create Session
- 1.3 Record Login History
- 1.4 Generate OTP (if required)

---

### 2.0 User Management

**Purpose**: Manages user accounts, registration, approval, role assignment, and profile updates.

**Inputs**:
- Registration data (from User)
- User management requests (from Admin)
- Profile update requests (from User)
- Approval/rejection decisions (from Admin)

**Outputs**:
- User account information
- Approval/rejection confirmations
- User lists
- Profile update confirmations

**Data Flows**:
- **From External Entities**: Registration data, User mgmt requests → 2.0
- **To D1 (Users)**: Create, Read, Update, Delete user records
- **To D5 (Audit Logs)**: Log user management actions
- **To D7 (MySQL)**: Sync user data
- **To D8 (Cache)**: Invalidate user cache
- **To 7.0 (Email Notification)**: Send approval/rejection emails
- **To External Entities**: User lists, Confirmation messages

**Sub-processes** (conceptual):
- 2.1 User Registration
- 2.2 User Approval/Rejection
- 2.3 User Profile Management
- 2.4 Role Assignment
- 2.5 User Deletion

---

### 3.0 Product Management

**Purpose**: Manages product inventory, categories, quantities, and product information.

**Inputs**:
- Product creation/update requests (from Admin)
- Category management requests (from Admin)
- Quantity adjustment requests (from Admin)
- Product queries (from Admin, Editor, User)

**Outputs**:
- Product information
- Product lists
- Category lists
- Inventory status
- QR code images

**Data Flows**:
- **From External Entities**: Product data, Category data → 3.0
- **To D2 (Products)**: Create, Read, Update, Delete product records
- **To D5 (Audit Logs)**: Log product management actions
- **To D7 (MySQL)**: Sync product data
- **To D8 (Cache)**: Cache/invalidate product data
- **To 5.0 (QR Code Management)**: Request QR code generation
- **To External Entities**: Product lists, Product details, QR codes

**Sub-processes** (conceptual):
- 3.1 Product CRUD Operations
- 3.2 Category Management
- 3.3 Quantity Management
- 3.4 Product Status Updates
- 3.5 Soft Delete/Restore

---

### 4.0 Borrowing/Return Management

**Purpose**: Manages borrow requests, approvals, rejections, returns, and extensions.

**Inputs**:
- Borrow requests (from User)
- Approval/rejection decisions (from Admin)
- Return requests (from User)
- Return processing (from Admin)
- Extension requests (from User)

**Outputs**:
- Borrow request status
- Borrow request lists
- Return confirmations
- Borrow history

**Data Flows**:
- **From External Entities**: Borrow requests, Return requests → 4.0
- **To D3 (Borrow Requests)**: Create, Read, Update borrow request records
- **To D2 (Products)**: Read/Update product quantity and status
- **To D5 (Audit Logs)**: Log borrow/return actions
- **To D7 (MySQL)**: Sync borrow request data
- **To D8 (Cache)**: Cache/invalidate borrow request data
- **To 5.0 (QR Code Management)**: Request borrow QR code generation
- **To 7.0 (Email Notification)**: Send approval/rejection/return emails
- **To External Entities**: Borrow request status, Borrow lists

**Sub-processes** (conceptual):
- 4.1 Create Borrow Request
- 4.2 Approve/Reject Request
- 4.3 Process Return
- 4.4 Request Extension
- 4.5 Update Product Quantity

---

### 5.0 QR Code Management

**Purpose**: Generates QR codes for products and borrow requests, processes QR scans, and manages QR security.

**Inputs**:
- QR generation requests (from 3.0, 4.0)
- QR scan data (from QR Scanner)
- QR validation requests

**Outputs**:
- QR code images
- QR code URLs
- QR scan results
- Product/borrow information (for scans)

**Data Flows**:
- **From 3.0 (Product Management)**: Product data → 5.0
- **From 4.0 (Borrowing Management)**: Borrow request data → 5.0
- **From External Entities (QR Scanner)**: QR scan data → 5.0
- **To D2 (Products)**: Update QR URL in product records
- **To D3 (Borrow Requests)**: Update QR URL in borrow records
- **To D6 (QR Scan Logs)**: Log QR scan events
- **To D5 (Audit Logs)**: Log QR generation/scan actions
- **To D7 (MySQL)**: Sync QR scan logs
- **To External Entities**: QR code images, Product/borrow info

**Sub-processes** (conceptual):
- 5.1 Generate Product QR Code
- 5.2 Generate Borrow QR Code
- 5.3 Validate QR Token (HMAC)
- 5.4 Process QR Scan
- 5.5 Log QR Scan Analytics

---

### 6.0 Analytics & Reporting

**Purpose**: Generates statistics, charts, dashboards, and reports for administrators.

**Inputs**:
- Analytics queries (from Admin, Editor)
- Date range filters
- Report type requests

**Outputs**:
- Dashboard statistics
- Charts and graphs
- Reports
- KPI metrics

**Data Flows**:
- **From External Entities**: Analytics queries → 6.0
- **From D1 (Users)**: Read user data for statistics
- **From D2 (Products)**: Read product data for statistics
- **From D3 (Borrow Requests)**: Read borrow data for statistics
- **From D4 (Login History)**: Read login data for statistics
- **From D6 (QR Scan Logs)**: Read QR scan data for statistics
- **From D7 (MySQL)**: Read synchronized data for complex queries
- **From D8 (Cache)**: Read cached statistics
- **To D8 (Cache)**: Cache dashboard statistics
- **To External Entities**: Dashboard data, Charts, Reports

**Sub-processes** (conceptual):
- 6.1 Calculate KPIs
- 6.2 Generate Charts
- 6.3 Generate Reports
- 6.4 Aggregate Statistics
- 6.5 Cache Management

---

### 7.0 Email Notification Service

**Purpose**: Sends automated emails for user approvals, borrow notifications, and system alerts.

**Inputs**:
- Email requests (from 2.0, 4.0)
- Email content
- Recipient information

**Outputs**:
- Email delivery status
- Email logs

**Data Flows**:
- **From 2.0 (User Management)**: Approval/rejection email requests → 7.0
- **From 4.0 (Borrowing Management)**: Borrow notification requests → 7.0
- **To External Entities (Email Service)**: Email content, Recipient info
- **To D5 (Audit Logs)**: Log email sending events
- **To D7 (MySQL)**: Sync email logs
- **From External Entities (Email Service)**: Delivery status

**Sub-processes** (conceptual):
- 7.1 Compose Email
- 7.2 Send Email via SMTP
- 7.3 Log Email Status
- 7.4 Handle Email Errors

---

### 8.0 Audit Logging

**Purpose**: Records all significant system actions for security and compliance.

**Inputs**:
- Action events (from all processes)
- User information
- Action details

**Outputs**:
- Audit log records
- Audit reports

**Data Flows**:
- **From 1.0-7.0 (All Processes)**: Action events → 8.0
- **To D5 (Audit Logs)**: Write audit records
- **To D7 (MySQL)**: Sync audit logs
- **To External Entities**: Audit reports (to Admin)

**Sub-processes** (conceptual):
- 8.1 Capture Action Event
- 8.2 Format Audit Record
- 8.3 Store Audit Log
- 8.4 Generate Audit Reports

---

## Data Store Details

### D1: Users (Firestore)
- **Stores**: User accounts, profiles, roles, status
- **Accessed by**: 1.0, 2.0, 6.0
- **Operations**: Create, Read, Update, Delete

### D2: Products (Firestore)
- **Stores**: Product information, quantities, categories, QR URLs
- **Accessed by**: 3.0, 4.0, 5.0, 6.0
- **Operations**: Create, Read, Update, Delete, Soft Delete

### D3: Borrow Requests (Firestore)
- **Stores**: Borrow requests, status, dates, QR URLs
- **Accessed by**: 4.0, 5.0, 6.0
- **Operations**: Create, Read, Update

### D4: Login History (Firestore)
- **Stores**: Login/logout timestamps, IP addresses
- **Accessed by**: 1.0, 6.0
- **Operations**: Create, Read, Update

### D5: Audit Logs (Firestore)
- **Stores**: All system actions, user activities
- **Accessed by**: 8.0, 6.0
- **Operations**: Create, Read

### D6: QR Scan Logs (Firestore)
- **Stores**: QR scan events, timestamps, user info
- **Accessed by**: 5.0, 6.0
- **Operations**: Create, Read

### D7: MySQL Database
- **Stores**: Synchronized copies of all Firestore data
- **Accessed by**: All processes (for complex queries and reporting)
- **Operations**: Sync (Write), Read (for reporting)

### D8: Cache (In-Memory)
- **Stores**: Frequently accessed data (products, pending requests, dashboard stats)
- **Accessed by**: 3.0, 4.0, 6.0
- **Operations**: Read, Write, Invalidate

---

## External Entities

### Admin
- **Interacts with**: 1.0, 2.0, 3.0, 4.0, 6.0
- **Data flows**: Login, User management, Product management, Borrow decisions, Analytics queries

### Editor
- **Interacts with**: 1.0, 6.0
- **Data flows**: Login, View dashboard, View borrowed items

### User
- **Interacts with**: 1.0, 2.0, 3.0, 4.0
- **Data flows**: Registration, Login, Browse products, Create borrow requests, Manage profile

### QR Scanner
- **Interacts with**: 5.0
- **Data flows**: QR scan data, Product/borrow information

### Email Service (SMTP)
- **Interacts with**: 7.0
- **Data flows**: Email content, Delivery status

---

## Key Data Flows Between Processes

### Authentication → User Management
- User data for authorization checks
- Session information

### Product Management → Borrowing Management
- Product availability checks
- Product quantity updates after borrow/return

### Borrowing Management → QR Code Management
- Borrow request data for QR generation
- QR URL updates back to borrow request

### Product Management → QR Code Management
- Product data for QR generation
- QR URL updates back to product

### All Processes → Audit Logging
- Action events for logging
- User and system activity records

### All Processes → Email Notification
- Email requests from User Management and Borrowing Management
- Notification triggers

### Analytics → All Data Stores
- Read operations for statistics
- Cache management

---

## Process Interaction Matrix

| Process | 1.0 Auth | 2.0 User | 3.0 Product | 4.0 Borrow | 5.0 QR | 6.0 Analytics | 7.0 Email | 8.0 Audit |
|---------|----------|----------|------------|------------|--------|--------------|----------|-----------|
| 1.0 Auth | - | User data | - | - | - | - | - | Log events |
| 2.0 User | Auth check | - | - | - | - | - | Send emails | Log events |
| 3.0 Product | - | - | - | Check availability | Generate QR | Provide data | - | Log events |
| 4.0 Borrow | - | - | Update quantity | - | Generate QR | Provide data | Send emails | Log events |
| 5.0 QR | - | - | Update QR URL | Update QR URL | - | Provide scan data | - | Log events |
| 6.0 Analytics | - | Read users | Read products | Read borrows | Read scans | - | - | Read logs |
| 7.0 Email | - | - | - | - | - | - | - | Log events |
| 8.0 Audit | Receive | Receive | Receive | Receive | Receive | Provide logs | Receive | - |

---

## Notes

1. **Dual Database Strategy**: All processes write to Firestore (D1-D6) first, then DualDatabaseService syncs to MySQL (D7). Reads primarily from Firestore, with MySQL used for complex reporting queries.

2. **Caching Strategy**: Processes 3.0, 4.0, and 6.0 use in-memory cache (D8) to reduce database reads. Cache is invalidated when data is modified.

3. **Security**: QR codes use HMAC-signed tokens with expiration. Process 5.0 validates tokens before providing access.

4. **Asynchronous Operations**: Email notifications (7.0) are sent asynchronously and don't block main processes.

5. **Audit Trail**: All processes send events to 8.0 (Audit Logging) for comprehensive activity tracking.

6. **Role-Based Access**: Different external entities interact with different processes based on their roles and permissions.

---

*This Level 1 DFD shows the major processes and their interactions. For more detailed process flows, Level 2 DFDs can be created for each major process.*

