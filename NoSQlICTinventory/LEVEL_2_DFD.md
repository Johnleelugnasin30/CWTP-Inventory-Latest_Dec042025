# Level 2 Data Flow Diagrams
## CWTP Asset Inventory Management System

---

## Overview

Level 2 DFDs decompose Level 1 processes into detailed sub-processes, showing the internal workflow and data transformations within each major process.

This document contains Level 2 DFDs for the most critical processes:
- **2.0 User Management** (decomposed)
- **3.0 Product Management** (decomposed)
- **4.0 Borrowing/Return Management** (decomposed)
- **1.0 User Authentication & Authorization** (decomposed)

---

## 2.0 User Management - Level 2 DFD

### Process Overview
Manages the complete user lifecycle: registration, approval, profile management, and account deletion.

### Sub-Processes

```
┌─────────────────────────────────────────────────────────────────┐
│                    2.0 User Management                          │
│                                                                  │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐     │
│  │  2.1 User    │    │  2.2 User     │    │  2.3 User     │     │
│  │  Registration│───▶│  Approval/   │───▶│  Profile      │     │
│  │              │    │  Rejection   │    │  Management   │     │
│  └──────────────┘    └──────────────┘    └──────────────┘     │
│         │                   │                      │            │
│         │                   │                      │            │
│  ┌──────▼──────────────────▼──────────────────────▼────────┐ │
│  │  2.4 Role Assignment & Status Management                  │ │
│  └──────────────────────────────────────────────────────────┘ │
│         │                                                      │
│         │                                                      │
│  ┌──────▼──────────┐                                           │
│  │  2.5 User       │                                           │
│  │  Deletion       │                                           │
│  └─────────────────┘                                           │
└─────────────────────────────────────────────────────────────────┘
```

### 2.1 User Registration

**Inputs**:
- Registration data (email, password, first name, last name, nickname)
- From: User (External Entity)

**Outputs**:
- User account created
- Registration confirmation

**Data Flows**:
- **From User**: Registration data → 2.1
- **To D1 (Users)**: Create user record (status: "pending")
- **To D7 (MySQL)**: Sync user to MySQL
- **To 8.0 (Audit Logging)**: Log registration event
- **To 7.0 (Email Notification)**: Send registration confirmation email
- **To User**: Registration success message

**Process Steps**:
1. Validate email format and uniqueness
2. Hash password using BCrypt
3. Create user record with "pending" status
4. Store first name, last name, nickname
5. Sync to MySQL
6. Log audit event
7. Send confirmation email
8. Return success

---

### 2.2 User Approval/Rejection

**Inputs**:
- Approval/rejection decision (from Admin)
- User ID
- Rejection reason (optional)

**Outputs**:
- User status updated
- Approval/rejection confirmation

**Data Flows**:
- **From Admin**: Approval/rejection decision → 2.2
- **From D1 (Users)**: Read user record
- **To D1 (Users)**: Update status ("approved" or "rejected"), Update ApprovedAt timestamp
- **To D7 (MySQL)**: Sync updated user
- **To D8 (Cache)**: Invalidate user cache
- **To 8.0 (Audit Logging)**: Log approval/rejection event
- **To 7.0 (Email Notification)**: Send approval/rejection email
- **To Admin**: Confirmation message

**Process Steps**:
1. Retrieve user record from D1
2. Validate user is in "pending" status
3. Update status to "approved" or "rejected"
4. Set ApprovedAt timestamp (if approved)
5. Store rejection reason (if rejected)
6. Sync to MySQL
7. Invalidate cache
8. Log audit event
9. Send email notification
10. Return confirmation

---

### 2.3 User Profile Management

**Inputs**:
- Profile update requests (from User or Admin)
- Email, nickname, profile picture, first name, last name

**Outputs**:
- Updated profile information
- Profile update confirmation

**Data Flows**:
- **From User/Admin**: Profile update data → 2.3
- **From D1 (Users)**: Read current user profile
- **To D1 (Users)**: Update profile fields
- **To D7 (MySQL)**: Sync updated profile
- **To D8 (Cache)**: Invalidate user cache
- **To 8.0 (Audit Logging)**: Log profile update event
- **To User/Admin**: Updated profile data

**Process Steps**:
1. Retrieve current user profile
2. Validate update permissions
3. Update profile fields (email, nickname, picture, names)
4. Sync to MySQL
5. Invalidate cache
6. Log audit event
7. Return updated profile

---

### 2.4 Role Assignment & Status Management

**Inputs**:
- Role assignment requests (from Admin)
- Status change requests
- User ID, new role, new status

**Outputs**:
- Updated role/status
- Confirmation

**Data Flows**:
- **From Admin**: Role/status change request → 2.4
- **From D1 (Users)**: Read user record
- **To D1 (Users)**: Update role and/or status
- **To D7 (MySQL)**: Sync updated user
- **To D8 (Cache)**: Invalidate user cache
- **To 8.0 (Audit Logging)**: Log role/status change
- **To Admin**: Confirmation

**Process Steps**:
1. Retrieve user record
2. Validate new role/status values
3. Update role and/or status
4. Set ApprovedAt if status changes to "approved"
5. Sync to MySQL
6. Invalidate cache
7. Log audit event
8. Return confirmation

---

### 2.5 User Deletion

**Inputs**:
- Deletion request (from Admin)
- User ID
- Deletion reason (optional)

**Outputs**:
- User account deleted
- Deletion confirmation

**Data Flows**:
- **From Admin**: Deletion request → 2.5
- **From D1 (Users)**: Read user record
- **To D1 (Users)**: Delete user record
- **To D7 (MySQL)**: Delete from MySQL
- **To D8 (Cache)**: Invalidate user cache
- **To 8.0 (Audit Logging)**: Log deletion event
- **To 7.0 (Email Notification)**: Send account deletion email
- **To Admin**: Deletion confirmation

**Process Steps**:
1. Retrieve user record
2. Validate user can be deleted (not self, no active borrows)
3. Delete user from Firestore
4. Delete from MySQL
5. Clear OTP data
6. Invalidate cache
7. Log audit event
8. Send deletion email
9. Return confirmation

---

## 3.0 Product Management - Level 2 DFD

### Process Overview
Manages product inventory including creation, updates, quantity management, category management, and soft deletion.

### Sub-Processes

```
┌─────────────────────────────────────────────────────────────────┐
│                    3.0 Product Management                       │
│                                                                  │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐     │
│  │  3.1 Product │    │  3.2 Product  │    │  3.3 Quantity │     │
│  │  CRUD        │───▶│  Category    │───▶│  Management   │     │
│  │  Operations  │    │  Management  │    │              │     │
│  └──────────────┘    └──────────────┘    └──────────────┘     │
│         │                   │                      │            │
│         │                   │                      │            │
│  ┌──────▼───────────────────▼──────────────────────▼────────┐ │
│  │  3.4 Product Status Updates                              │ │
│  └──────────────────────────────────────────────────────────┘ │
│         │                                                      │
│         │                                                      │
│  ┌──────▼──────────┐                                           │
│  │  3.5 Soft       │                                           │
│  │  Delete/Restore │                                           │
│  └─────────────────┘                                           │
└─────────────────────────────────────────────────────────────────┘
```

### 3.1 Product CRUD Operations

**Inputs**:
- Product creation/update data (from Admin)
- Product ID (for update/delete)
- Product information (name, description, category, quantity, image)

**Outputs**:
- Product created/updated
- Product information

**Data Flows**:
- **From Admin**: Product data → 3.1
- **From D2 (Products)**: Read existing product (for update)
- **To D2 (Products)**: Create/Update product record
- **To D7 (MySQL)**: Sync product to MySQL
- **To D8 (Cache)**: Invalidate product cache
- **To 5.0 (QR Code Management)**: Request QR code generation
- **To 8.0 (Audit Logging)**: Log product operation
- **To Admin**: Product information, Confirmation

**Process Steps**:
1. Validate product data
2. If update: retrieve existing product
3. Create or update product record
4. Set LastUpdatedBy and LastUpdatedAt
5. Sync to MySQL
6. Invalidate cache
7. Request QR code generation from 5.0
8. Log audit event
9. Return product information

---

### 3.2 Product Category Management

**Inputs**:
- Category creation/update requests (from Admin)
- Old category name, new category name
- Category image (optional)

**Outputs**:
- Category updated
- Products moved to new category

**Data Flows**:
- **From Admin**: Category update request → 3.2
- **From D2 (Products)**: Read products with old category
- **To D2 (Products)**: Update category for all matching products
- **To D7 (MySQL)**: Sync updated products
- **To D8 (Cache)**: Invalidate product cache
- **To 8.0 (Audit Logging)**: Log category update
- **To Admin**: Update confirmation

**Process Steps**:
1. Retrieve all products with old category
2. Update category field for each product
3. Update LastUpdatedBy and LastUpdatedAt
4. Sync all updated products to MySQL
5. Invalidate cache
6. Log audit event
7. Return confirmation

---

### 3.3 Quantity Management

**Inputs**:
- Quantity adjustment requests (from Admin)
- Product ID, adjustment amount, reason

**Outputs**:
- Updated quantity
- Adjustment confirmation

**Data Flows**:
- **From Admin**: Quantity adjustment → 3.3
- **From D2 (Products)**: Read current product quantity
- **From D3 (Borrow Requests)**: Check active borrows (to prevent going below)
- **To D2 (Products)**: Update quantity
- **To D7 (MySQL)**: Sync updated product
- **To D8 (Cache)**: Invalidate product cache
- **To 8.0 (Audit Logging)**: Log quantity adjustment (with reason)
- **To Admin**: Updated quantity, Confirmation

**Process Steps**:
1. Retrieve product record
2. Check active borrows for this product
3. Validate new quantity >= active borrows
4. Calculate new quantity (current + adjustment)
5. Update product quantity
6. Update status if quantity becomes 0
7. Sync to MySQL
8. Invalidate cache
9. Log audit event with reason
10. Return updated quantity

---

### 3.4 Product Status Updates

**Inputs**:
- Status change requests (from Admin)
- Product ID, new status

**Outputs**:
- Updated status
- Status confirmation

**Data Flows**:
- **From Admin**: Status change request → 3.4
- **From D2 (Products)**: Read product record
- **To D2 (Products)**: Update status field
- **To D7 (MySQL)**: Sync updated product
- **To D8 (Cache)**: Invalidate product cache
- **To 8.0 (Audit Logging)**: Log status change
- **To Admin**: Status confirmation

**Process Steps**:
1. Retrieve product record
2. Validate new status value
3. Update status field
4. Sync to MySQL
5. Invalidate cache
6. Log audit event
7. Return confirmation

---

### 3.5 Soft Delete/Restore

**Inputs**:
- Delete/restore requests (from Admin)
- Product ID

**Outputs**:
- Product deleted/restored
- Confirmation

**Data Flows**:
- **From Admin**: Delete/restore request → 3.5
- **From D2 (Products)**: Read product record
- **From D3 (Borrow Requests)**: Check for active borrows (prevent delete if active)
- **To D2 (Products)**: Set IsDeleted flag, Set DeletedAt, Set DeletedBy (or clear for restore)
- **To D7 (MySQL)**: Sync updated product
- **To D8 (Cache)**: Invalidate product cache
- **To 8.0 (Audit Logging)**: Log delete/restore event
- **To Admin**: Confirmation

**Process Steps**:
1. Retrieve product record
2. If delete: Check for active borrows
3. If delete: Set IsDeleted=true, DeletedAt, DeletedBy
4. If restore: Set IsDeleted=false, clear DeletedAt/DeletedBy
5. Sync to MySQL
6. Invalidate cache
7. Log audit event
8. Return confirmation

---

## 4.0 Borrowing/Return Management - Level 2 DFD

### Process Overview
Manages the complete borrow/return lifecycle: request creation, approval, rejection, return processing, and extensions.

### Sub-Processes

```
┌─────────────────────────────────────────────────────────────────┐
│                4.0 Borrowing/Return Management                   │
│                                                                  │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐     │
│  │  4.1 Create  │    │  4.2 Approve/│    │  4.3 Process  │     │
│  │  Borrow       │───▶│  Reject      │───▶│  Return       │     │
│  │  Request      │    │  Request     │    │              │     │
│  └──────────────┘    └──────────────┘    └──────────────┘     │
│         │                   │                      │            │
│         │                   │                      │            │
│  ┌──────▼───────────────────▼──────────────────────▼────────┐ │
│  │  4.4 Request Extension                                  │ │
│  └──────────────────────────────────────────────────────────┘ │
│         │                                                      │
│         │                                                      │
│  ┌──────▼──────────┐                                           │
│  │  4.5 Update     │                                           │
│  │  Product        │                                           │
│  │  Quantity       │                                           │
│  └─────────────────┘                                           │
└─────────────────────────────────────────────────────────────────┘
```

### 4.1 Create Borrow Request

**Inputs**:
- Borrow request data (from User)
- Product ID, reason, from date, to date

**Outputs**:
- Borrow request created
- Request confirmation

**Data Flows**:
- **From User**: Borrow request data → 4.1
- **From D2 (Products)**: Read product information
- **From D1 (Users)**: Read user information
- **To D3 (Borrow Requests)**: Create borrow request record (status: "pending")
- **To D7 (MySQL)**: Sync borrow request
- **To D8 (Cache)**: Invalidate borrow request cache
- **To 8.0 (Audit Logging)**: Log request creation
- **To 7.0 (Email Notification)**: Send notification to admin
- **To User**: Request confirmation

**Process Steps**:
1. Validate product exists and is available
2. Validate user is approved
3. Validate dates (from date < to date, not in past)
4. Check product quantity > 0
5. Create borrow request with "pending" status
6. Store product name and user email (cached)
7. Store FromDate and ToDate
8. Sync to MySQL
9. Invalidate cache
10. Log audit event
11. Send email notification to admin
12. Return request ID

---

### 4.2 Approve/Reject Request

**Inputs**:
- Approval/rejection decision (from Admin)
- Request ID
- Rejection reason (if rejecting)

**Outputs**:
- Request status updated
- Approval/rejection confirmation

**Data Flows**:
- **From Admin**: Approval/rejection decision → 4.2
- **From D3 (Borrow Requests)**: Read borrow request
- **From D2 (Products)**: Read product (check availability)
- **To D3 (Borrow Requests)**: Update status, Set ProcessedAt, Set ProcessedBy, Set BorrowDate, Set DueDate
- **To D2 (Products)**: Update quantity (decrement on approve)
- **To D7 (MySQL)**: Sync borrow request and product
- **To D8 (Cache)**: Invalidate caches
- **To 5.0 (QR Code Management)**: Request QR code generation (if approved)
- **To 8.0 (Audit Logging)**: Log approval/rejection
- **To 7.0 (Email Notification)**: Send approval/rejection email
- **To Admin**: Confirmation

**Process Steps (Approve)**:
1. Retrieve borrow request
2. Validate request is in "pending" status
3. Retrieve product
4. Validate product is available and quantity > 0
5. Validate FromDate and ToDate are set
6. Decrement product quantity by 1
7. Update product status if quantity becomes 0
8. Update borrow request: status="approved", ProcessedAt, ProcessedBy, BorrowDate, DueDate
9. Request QR code generation from 5.0
10. Sync to MySQL
11. Invalidate caches
12. Log audit event
13. Send approval email with QR code
14. Return confirmation

**Process Steps (Reject)**:
1. Retrieve borrow request
2. Validate request is in "pending" status
3. Update borrow request: status="rejected", ProcessedAt, ProcessedBy, RejectionReason
4. Sync to MySQL
5. Invalidate cache
6. Log audit event
7. Send rejection email
8. Return confirmation

---

### 4.3 Process Return

**Inputs**:
- Return processing request (from Admin)
- Request ID

**Outputs**:
- Return processed
- Return confirmation

**Data Flows**:
- **From Admin**: Return processing request → 4.3
- **From D3 (Borrow Requests)**: Read borrow request
- **From D2 (Products)**: Read product
- **To D3 (Borrow Requests)**: Update status="returned", Set ReturnDate, Set ProcessedBy
- **To D2 (Products)**: Increment quantity, Update status if needed
- **To D7 (MySQL)**: Sync borrow request and product
- **To D8 (Cache)**: Invalidate caches
- **To 8.0 (Audit Logging)**: Log return processing
- **To 7.0 (Email Notification)**: Send return confirmation email
- **To Admin**: Return confirmation

**Process Steps**:
1. Retrieve borrow request
2. Validate request is in "return_requested" or "approved" status
3. Retrieve product
4. Increment product quantity by 1
5. Update product status if quantity > 0 (set to "available")
6. Update borrow request: status="returned", ReturnDate, ProcessedBy
7. Sync to MySQL
8. Invalidate caches
9. Log audit event
10. Send return confirmation email
11. Return confirmation

---

### 4.4 Request Extension

**Inputs**:
- Extension request (from User)
- Request ID, new due date

**Outputs**:
- Extension requested/approved
- Extension confirmation

**Data Flows**:
- **From User**: Extension request → 4.4
- **From D3 (Borrow Requests)**: Read borrow request
- **To D3 (Borrow Requests)**: Set ExtensionRequestDate, Set ExtensionToDate, Set ExtensionStatus="pending"
- **To D7 (MySQL)**: Sync updated request
- **To D8 (Cache)**: Invalidate cache
- **To 8.0 (Audit Logging)**: Log extension request
- **To 7.0 (Email Notification)**: Notify admin of extension request
- **To User**: Extension request confirmation

**Process Steps (User Requests Extension)**:
1. Retrieve borrow request
2. Validate request is "approved" status
3. Validate new due date > current due date
4. Set ExtensionRequestDate, ExtensionToDate, ExtensionStatus="pending"
5. Sync to MySQL
6. Invalidate cache
7. Log audit event
8. Notify admin
9. Return confirmation

**Process Steps (Admin Approves Extension)**:
1. Retrieve borrow request
2. Validate ExtensionStatus="pending"
3. Update DueDate to ExtensionToDate
4. Set ExtensionStatus="approved", ExtensionApprovedDate, ExtensionApprovedBy
5. Sync to MySQL
6. Invalidate cache
7. Log audit event
8. Send approval email
9. Return confirmation

---

### 4.5 Update Product Quantity

**Inputs**:
- Quantity update trigger (from 4.2 or 4.3)
- Product ID, adjustment amount

**Outputs**:
- Product quantity updated
- Product status updated (if needed)

**Data Flows**:
- **From 4.2 (Approve)**: Decrement request → 4.5
- **From 4.3 (Process Return)**: Increment request → 4.5
- **From D2 (Products)**: Read current quantity
- **To D2 (Products)**: Update quantity, Update status
- **To D7 (MySQL)**: Sync updated product
- **To D8 (Cache)**: Invalidate product cache
- **To 8.0 (Audit Logging)**: Log quantity change

**Process Steps**:
1. Retrieve product record
2. Calculate new quantity (current ± adjustment)
3. Update quantity field
4. If quantity = 0: Set status="borrowed"
5. If quantity > 0 and status="borrowed": Set status="available"
6. Sync to MySQL
7. Invalidate cache
8. Log audit event

---

## 1.0 User Authentication & Authorization - Level 2 DFD

### Process Overview
Handles user authentication, session management, OTP verification, and authorization checks.

### Sub-Processes

```
┌─────────────────────────────────────────────────────────────────┐
│           1.0 User Authentication & Authorization                │
│                                                                  │
│  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐     │
│  │  1.1 Validate│    │  1.2 Create  │    │  1.3 Record  │     │
│  │  Credentials │───▶│  Session     │───▶│  Login       │     │
│  │              │    │              │    │  History     │     │
│  └──────────────┘    └──────────────┘    └──────────────┘     │
│         │                   │                      │            │
│         │                   │                      │            │
│  ┌──────▼───────────────────▼──────────────────────▼────────┐ │
│  │  1.4 OTP Generation & Verification                      │ │
│  └──────────────────────────────────────────────────────────┘ │
│         │                                                      │
│         │                                                      │
│  ┌──────▼──────────┐                                           │
│  │  1.5 Authorization│                                          │
│  │  Check           │                                           │
│  └──────────────────┘                                           │
└─────────────────────────────────────────────────────────────────┘
```

### 1.1 Validate Credentials

**Inputs**:
- Login credentials (email/username, password)
- From: Admin, Editor, User

**Outputs**:
- Authentication result (success/failure)
- User information

**Data Flows**:
- **From External Entities**: Login credentials → 1.1
- **From D1 (Users)**: Read user record
- **To 1.2 (Create Session)**: User data (if valid)
- **To External Entities**: Authentication result

**Process Steps**:
1. Receive email/username and password
2. Retrieve user from D1 by email
3. Verify user exists and status is "approved"
4. Verify password hash matches using BCrypt
5. If valid: Pass user data to 1.2
6. If invalid: Return authentication failure

---

### 1.2 Create Session

**Inputs**:
- User data (from 1.1)
- User role, user ID

**Outputs**:
- Session created
- Session token/cookie

**Data Flows**:
- **From 1.1 (Validate Credentials)**: User data → 1.2
- **To 1.3 (Record Login History)**: User ID, login timestamp
- **To 1.4 (OTP Generation)**: User email (if OTP required)
- **To D1 (Users)**: Update LastLoginAt
- **To External Entities**: Session cookie, User role

**Process Steps**:
1. Receive validated user data
2. Create authentication claims (user ID, email, role)
3. Create session cookie
4. Update LastLoginAt in D1
5. Trigger login history recording (1.3)
6. If OTP required: Trigger OTP generation (1.4)
7. Return session information

---

### 1.3 Record Login History

**Inputs**:
- User ID, email, IP address
- Login timestamp

**Outputs**:
- Login history record created

**Data Flows**:
- **From 1.2 (Create Session)**: User ID, email, IP → 1.3
- **To D4 (Login History)**: Create login history record
- **To D7 (MySQL)**: Sync login history
- **To 8.0 (Audit Logging)**: Log login event

**Process Steps**:
1. Receive user ID, email, IP address
2. Create login history record
3. Set Timestamp to current time
4. Store in D4
5. Sync to MySQL
6. Log audit event
7. Return confirmation

---

### 1.4 OTP Generation & Verification

**Inputs**:
- OTP generation request (from 1.2)
- OTP verification request (from User)
- User email, OTP code

**Outputs**:
- OTP generated and sent
- OTP verification result

**Data Flows**:
- **From 1.2 (Create Session)**: OTP generation request → 1.4
- **From User**: OTP code → 1.4
- **To D8 (Cache/OtpService)**: Store OTP (in-memory)
- **To 7.0 (Email Notification)**: Send OTP email
- **To External Entities**: OTP verification result

**Process Steps (Generate OTP)**:
1. Generate 6-digit numeric OTP
2. Set expiration (5 minutes)
3. Store OTP in memory cache (keyed by email)
4. Send OTP via email (7.0)
5. Return success

**Process Steps (Verify OTP)**:
1. Receive OTP code and email
2. Retrieve stored OTP from cache
3. Check if OTP exists and not expired
4. Compare provided OTP with stored OTP
5. If match: Clear OTP, allow access
6. If mismatch or expired: Return failure

---

### 1.5 Authorization Check

**Inputs**:
- Authorization request
- User role, requested resource/action

**Outputs**:
- Authorization result (allowed/denied)

**Data Flows**:
- **From All Processes**: Authorization request → 1.5
- **From D1 (Users)**: Read user role
- **To Requesting Process**: Authorization result

**Process Steps**:
1. Receive user role and requested action
2. Check role-based permissions:
   - Admin: Full access
   - Editor: Limited admin access
   - User: Read products, create borrow requests
3. Return authorization result
4. If denied: Log unauthorized access attempt

---

## Data Flow Summary Table

| Process | Inputs | Outputs | Data Stores Used | Other Processes |
|---------|--------|---------|------------------|-----------------|
| 2.1 User Registration | Registration data | User created | D1, D7 | 7.0, 8.0 |
| 2.2 User Approval/Rejection | Approval decision | Status updated | D1, D7, D8 | 7.0, 8.0 |
| 2.3 User Profile Management | Profile updates | Profile updated | D1, D7, D8 | 8.0 |
| 2.4 Role Assignment | Role/status change | Role updated | D1, D7, D8 | 8.0 |
| 2.5 User Deletion | Deletion request | User deleted | D1, D7, D8 | 7.0, 8.0 |
| 3.1 Product CRUD | Product data | Product created/updated | D2, D7, D8 | 5.0, 8.0 |
| 3.2 Category Management | Category update | Category updated | D2, D7, D8 | 8.0 |
| 3.3 Quantity Management | Quantity adjustment | Quantity updated | D2, D3, D7, D8 | 8.0 |
| 3.4 Product Status Updates | Status change | Status updated | D2, D7, D8 | 8.0 |
| 3.5 Soft Delete/Restore | Delete/restore request | Product deleted/restored | D2, D3, D7, D8 | 8.0 |
| 4.1 Create Borrow Request | Borrow request data | Request created | D1, D2, D3, D7, D8 | 7.0, 8.0 |
| 4.2 Approve/Reject Request | Approval decision | Request approved/rejected | D2, D3, D7, D8 | 4.5, 5.0, 7.0, 8.0 |
| 4.3 Process Return | Return request | Return processed | D2, D3, D7, D8 | 4.5, 7.0, 8.0 |
| 4.4 Request Extension | Extension request | Extension requested/approved | D3, D7, D8 | 7.0, 8.0 |
| 4.5 Update Product Quantity | Quantity adjustment | Quantity updated | D2, D7, D8 | 8.0 |
| 1.1 Validate Credentials | Login credentials | Auth result | D1 | 1.2 |
| 1.2 Create Session | User data | Session created | D1 | 1.3, 1.4 |
| 1.3 Record Login History | User ID, IP | Login recorded | D4, D7 | 8.0 |
| 1.4 OTP Generation/Verification | OTP request | OTP sent/verified | D8 | 7.0 |
| 1.5 Authorization Check | Auth request | Auth result | D1 | - |

---

## Notes

1. **Process Dependencies**: Many processes depend on others (e.g., 4.2 calls 4.5, 3.1 calls 5.0). This shows the interconnected nature of the system.

2. **Cache Invalidation**: Multiple processes invalidate cache (D8) to ensure data consistency after modifications.

3. **Dual Database Sync**: All write operations sync to both Firestore (primary) and MySQL (secondary) via DualDatabaseService.

4. **Audit Trail**: All significant actions flow to 8.0 (Audit Logging) for comprehensive tracking.

5. **Email Notifications**: User management and borrowing processes trigger email notifications via 7.0.

6. **Error Handling**: Each process includes validation and error handling (not shown in detail but implied).

7. **Transaction Safety**: Critical operations (like approve borrow request) ensure atomicity where possible.

---

*This Level 2 DFD provides detailed decomposition of the major processes. For even more granular detail, Level 3 DFDs can be created for specific sub-processes if needed.*

