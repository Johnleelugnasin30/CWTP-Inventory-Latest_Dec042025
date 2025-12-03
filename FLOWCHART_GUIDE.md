# System Flowchart Documentation
## CWTP Asset Inventory Management System

## Overview
This document provides a comprehensive flowchart guide showing the real-time flow of the system from start to end. The flowchart is designed to be prompt-type and easily understandable, showing all major processes and decision points.

---

## 1. SYSTEM STARTUP FLOW

```
START
  │
  ├─→ System Initialization
  │     │
  │     ├─→ Load Configuration
  │     ├─→ Connect to Firestore Database
  │     ├─→ Initialize Services (User, Product, Borrowing, etc.)
  │     └─→ Initialize Admin Accounts
  │
  └─→ Display Landing Page (/)
        │
        └─→ User Options:
              ├─→ Login
              ├─→ Register (New User)
              └─→ View System Information
```

---

## 2. USER REGISTRATION FLOW

```
User Clicks "Register"
  │
  ├─→ Display Registration Form
  │     │
  │     ├─→ Input: Email
  │     ├─→ Input: Password
  │     └─→ Submit
  │
  ├─→ Validate Input
  │     │
  │     ├─→ Email Format Valid? ──NO──→ Display Error → END
  │     └─→ Password Meets Requirements? ──NO──→ Display Error → END
  │
  ├─→ Check if Email Already Exists
  │     │
  │     └─→ YES ──→ Display "Email Already Registered" → END
  │
  ├─→ Hash Password (BCrypt)
  │
  ├─→ Create User Account
  │     │
  │     ├─→ Set Status = "pending"
  │     ├─→ Set Role = "user"
  │     ├─→ Set CreatedAt = Current Timestamp
  │     └─→ Store in Firestore Database
  │
  └─→ Display Success Message
        │
        └─→ Redirect to Login Page
```

---

## 3. USER LOGIN FLOW

```
User Accesses Login Page (/Account/Login)
  │
  ├─→ Display Login Form
  │     │
  │     ├─→ Input: Email/Username
  │     ├─→ Input: Password
  │     └─→ Submit
  │
  ├─→ Validate Input Fields
  │     │
  │     └─→ Empty Fields? ──YES──→ Display Error → END
  │
  ├─→ Check User Type
  │     │
  │     ├─→ Is Admin/Editor/UserAdmin?
  │     │     │
  │     │     ├─→ YES ──→ Admin Login Flow (See Section 4)
  │     │     └─→ NO ──→ Regular User Login Flow (Continue)
  │     │
  │     └─→ Regular User Login Flow:
  │           │
  │           ├─→ Validate Email Format
  │           │     │
  │           │     └─→ Invalid? ──→ Display Error → END
  │           │
  │           ├─→ Retrieve User from Database
  │           │     │
  │           │     └─→ User Not Found? ──→ Display "Invalid Credentials" → END
  │           │
  │           ├─→ Verify Password (BCrypt)
  │           │     │
  │           │     └─→ Password Incorrect? ──→ Display "Invalid Credentials" → END
  │           │
  │           ├─→ Check User Status
  │           │     │
  │           │     ├─→ Status = "pending"? ──→ Display "Account Pending Approval" → END
  │           │     └─→ Status = "approved"? ──→ Continue
  │           │
  │           ├─→ Check "Remember Me" Status
  │           │     │
  │           │     ├─→ Has Valid Remembered OTP (3 days)?
  │           │     │     │
  │           │     │     ├─→ YES ──→ Skip OTP Verification → Continue to Authentication
  │           │     │     └─→ NO ──→ OTP Verification Required
  │           │     │
  │           │     └─→ OTP Verification:
  │           │           │
  │           │           ├─→ Generate OTP Code
  │           │           ├─→ Send OTP via Email
  │           │           ├─→ Display OTP Input Modal
  │           │           ├─→ User Enters OTP
  │           │           ├─→ Validate OTP
  │           │           │     │
  │           │           │     ├─→ Invalid/Expired? ──→ Display Error → END
  │           │           │     └─→ Valid? ──→ Continue
  │           │           │
  │           │           └─→ "Remember Me" Checked?
  │           │                 │
  │           │                 ├─→ YES ──→ Store OTP with 3-day expiration
  │           │                 └─→ NO ──→ Clear OTP after validation
  │           │
  │           ├─→ Create Authentication Claims
  │           │     │
  │           │     ├─→ User ID
  │           │     ├─→ Email
  │           │     ├─→ Role
  │           │     └─→ Status
  │           │
  │           ├─→ Sign In User (Cookie Authentication)
  │           │
  │           ├─→ Record Login History
  │           │     │
  │           │     ├─→ User ID
  │           │     ├─→ Email
  │           │     ├─→ Timestamp
  │           │     └─→ IP Address
  │           │
  │           ├─→ Update Last Login Timestamp
  │           │
  │           └─→ Redirect Based on Role:
  │                 │
  │                 ├─→ Role = "user" ──→ /User/Dashboard
  │                 ├─→ Role = "admin" ──→ /Admin/Dashboard
  │                 ├─→ Role = "editor" ──→ /Editor/Dashboard
  │                 └─→ Role = "useradmin" ──→ /User/Dashboard
```

---

## 4. ADMIN/EDITOR LOGIN FLOW

```
Admin/Editor Login Detected
  │
  ├─→ Verify Password
  │     │
  │     └─→ Incorrect? ──→ Display "Invalid Credentials" → END
  │
  ├─→ Check Admin Key Requirement
  │     │
  │     └─→ Admin Key Not Provided? ──→ Display Admin Key Modal → END
  │
  ├─→ Verify Admin Key
  │     │
  │     └─→ Invalid Admin Key? ──→ Display "Invalid Admin Key" → END
  │
  ├─→ Check Account Status
  │     │
  │     └─→ Status = "approved"? ──NO──→ Display "Account Not Approved" → END
  │
  ├─→ Create Authentication Claims
  ├─→ Sign In User
  ├─→ Record Login History
  ├─→ Update Last Login
  │
  └─→ Redirect Based on Role:
        │
        ├─→ Role = "admin" ──→ /Admin/Dashboard
        ├─→ Role = "editor" ──→ /Editor/Dashboard
        └─→ Role = "useradmin" ──→ /User/Dashboard
```

---

## 5. PRODUCT BORROWING FLOW (USER)

```
User Views Products (/User/Products)
  │
  ├─→ Display Categories
  │     │
  │     └─→ User Clicks Category
  │           │
  │           └─→ Display Products Modal
  │                 │
  │                 └─→ User Clicks "Borrow This Item"
  │
  ├─→ Display Borrow Request Form
  │     │
  │     ├─→ Input: Reason (Optional)
  │     ├─→ Input: From Date
  │     ├─→ Input: To Date
  │     └─→ Submit Request
  │
  ├─→ Validate Input
  │     │
  │     ├─→ Product Available? ──NO──→ Display Error → END
  │     ├─→ Quantity > 0? ──NO──→ Display Error → END
  │     ├─→ Dates Valid? ──NO──→ Display Error → END
  │     └─→ User Has Pending Request? ──YES──→ Display "Request Already Pending" → END
  │
  ├─→ Create Borrow Request
  │     │
  │     ├─→ Set Status = "pending"
  │     ├─→ Set Product ID
  │     ├─→ Set User ID
  │     ├─→ Set From Date
  │     ├─→ Set To Date
  │     ├─→ Set Reason
  │     └─→ Set RequestedAt = Current Timestamp
  │
  ├─→ Store Request in Firestore
  │
  └─→ Display Success Message
        │
        └─→ "Request submitted. Awaiting admin approval."
```

---

## 6. BORROW REQUEST APPROVAL FLOW (ADMIN/EDITOR)

```
Admin Views Borrow Requests (/Admin/BorrowRequests)
  │
  ├─→ Display Pending Requests
  │
  ├─→ Admin Clicks "Approve"
  │     │
  │     ├─→ Validate Request
  │     │     │
  │     │     ├─→ Request Exists? ──NO──→ Display Error → END
  │     │     ├─→ Product Exists? ──NO──→ Display Error → END
  │     │     ├─→ Product Available? ──NO──→ Display Error → END
  │     │     └─→ Quantity > 0? ──NO──→ Display Error → END
  │     │
  │     ├─→ Update Borrow Request
  │     │     │
  │     │     ├─→ Set Status = "approved"
  │     │     ├─→ Set ProcessedAt = Current Timestamp
  │     │     ├─→ Set ProcessedBy = Admin Email
  │     │     ├─→ Set BorrowDate = FromDate
  │     │     └─→ Set DueDate = ToDate
  │     │
  │     ├─→ Generate QR Code for Borrow Request
  │     │
  │     ├─→ Update Product
  │     │     │
  │     │     ├─→ Decrement Quantity by 1
  │     │     ├─→ Update Status (if quantity = 0, set to "borrowed")
  │     │     └─→ Update LastUpdatedAt
  │     │
  │     ├─→ Send Approval Email to User
  │     │     │
  │     │     ├─→ Email Subject: "Borrow Request Approved"
  │     │     ├─→ Email Body: Product details, dates, QR code
  │     │     └─→ Send via EmailService
  │     │
  │     └─→ Display Success Message
  │
  └─→ Admin Clicks "Reject"
        │
        ├─→ Input: Rejection Reason (Optional)
        ├─→ Update Request Status = "rejected"
        ├─→ Set ProcessedAt = Current Timestamp
        ├─→ Set RejectionReason
        └─→ Display Success Message
```

---

## 7. ITEM RETURN FLOW

```
User Views My Borrows (/User/MyBorrows)
  │
  ├─→ Display Approved Borrow Requests
  │
  ├─→ User Clicks "Request Return"
  │     │
  │     ├─→ Update Request Status = "return_requested"
  │     └─→ Display "Return Request Submitted"
  │
  └─→ Admin Processes Return (/Admin/BorrowRequests)
        │
        ├─→ Admin Clicks "Process Return"
        │     │
        │     ├─→ Validate Request
        │     │     │
        │     │     └─→ Status = "return_requested"? ──NO──→ Display Error → END
        │     │
        │     ├─→ Update Borrow Request
        │     │     │
        │     │     ├─→ Set Status = "returned"
        │     │     ├─→ Set ReturnDate = Current Timestamp
        │     │     └─→ Set ProcessedBy = Admin Email
        │     │
        │     ├─→ Update Product
        │     │     │
        │     │     ├─→ Increment Quantity by 1
        │     │     ├─→ Update Status (if quantity > 0, set to "available")
        │     │     └─→ Update LastUpdatedAt
        │     │
        │     └─→ Display Success Message
        │
        └─→ END
```

---

## 8. PRODUCT MANAGEMENT FLOW (ADMIN/SUPER ADMIN)

```
Admin Accesses Product Management
  │
  ├─→ View Products (/Admin/Inventory)
  │     │
  │     ├─→ Display All Products
  │     ├─→ Filter by Category
  │     └─→ Search Products
  │
  ├─→ Add Product (/Admin/Products/Create)
  │     │
  │     ├─→ Display Add Product Form
  │     │     │
  │     │     ├─→ Input: Name
  │     │     ├─→ Input: Description
  │     │     ├─→ Input: Category
  │     │     ├─→ Input: Quantity
  │     │     └─→ Submit
  │     │
  │     ├─→ Validate Input
  │     │
  │     ├─→ Create Product
  │     │     │
  │     │     ├─→ Generate Product ID
  │     │     ├─→ Set Status (based on quantity)
  │     │     ├─→ Set Category Image URL
  │     │     ├─→ Generate QR Code
  │     │     └─→ Set LastUpdatedBy = Admin Email
  │     │
  │     └─→ Store in Firestore
  │
  ├─→ Edit Product (/Admin/Products/Edit)
  │     │
  │     ├─→ Load Product Data
  │     ├─→ Display Edit Form
  │     ├─→ Update Product Fields
  │     ├─→ Regenerate QR Code (if category changed)
  │     └─→ Save to Firestore
  │
  └─→ Delete Product
        │
        ├─→ Soft Delete (Move to Recycle Bin)
        │     │
        │     ├─→ Set IsDeleted = true
        │     ├─→ Set DeletedAt = Current Timestamp
        │     └─→ Set DeletedBy = Admin Email
        │
        └─→ Permanent Delete (from Recycle Bin)
              │
              └─→ Remove from Firestore
```

---

## 9. USER MANAGEMENT FLOW (ADMIN)

```
Admin Accesses User Management (/Admin/Dashboard)
  │
  ├─→ View All Users
  │
  ├─→ Approve User
  │     │
  │     ├─→ Update User Status = "approved"
  │     ├─→ Set ApprovedAt = Current Timestamp
  │     ├─→ Send Approval Email
  │     └─→ Display Success Message
  │
  ├─→ Reject User
  │     │
  │     ├─→ Update User Status = "rejected"
  │     ├─→ Clear OTP Data
  │     └─→ Remove User from System
  │
  ├─→ Edit User
  │     │
  │     ├─→ Update Email
  │     ├─→ Update Role
  │     ├─→ Update Status
  │     └─→ If Status Changed to "approved" → Send Approval Email
  │
  └─→ Delete User
        │
        ├─→ Check: Cannot Delete Own Account
        ├─→ Clear OTP Data
        └─→ Remove User from Firestore
```

---

## 10. LOGOUT FLOW

```
User Clicks Logout
  │
  ├─→ Record Logout Timestamp
  │     │
  │     ├─→ Find Latest Login History Record
  │     ├─→ Set LogoutTimestamp = Current Timestamp
  │     └─→ Update in Firestore
  │
  ├─→ Sign Out User (Clear Cookie)
  │
  └─→ Redirect to Login Page
```

---

## 11. SYSTEM END FLOW

```
User Logs Out OR Session Expires
  │
  ├─→ Clear Authentication Cookie
  ├─→ Record Logout Time
  └─→ END
```

---

## Flowchart Symbols Legend

- **Rectangle (Process)**: Represents a process or action
- **Diamond (Decision)**: Represents a decision point (YES/NO question)
- **Parallelogram (Input/Output)**: Represents data input or output
- **Arrow**: Shows flow direction
- **Terminal (Oval)**: START or END of a process

---

## Key Decision Points

1. **User Type Check**: Determines if user is Admin/Editor or Regular User
2. **Account Status Check**: Verifies if account is approved
3. **OTP Validation**: Checks if OTP is valid and not expired
4. **Product Availability**: Checks if product can be borrowed
5. **Request Status**: Determines current state of borrow request
6. **Quantity Check**: Verifies if product has available quantity

---

## Error Handling Points

- Invalid credentials → Display error message
- Account not approved → Display pending approval message
- Product unavailable → Display unavailable message
- Request already exists → Display duplicate request message
- Quota exceeded → Use cached data or display error
- Database connection failure → Display system error

---

## Notes

- All timestamps are stored in UTC
- All passwords are hashed using BCrypt
- OTP codes expire after 5 minutes (or 3 days if "Remember Me" is checked)
- Session cookies expire after 24 hours
- Cache is used to reduce Firestore reads (Products: 3 min, Borrow Requests: 2 min, Pending: 30 sec)
- Soft delete is used for products (moved to recycle bin)
- QR codes are generated for both products and borrow requests

---

**Document Version**: 1.0  
**Last Updated**: 2024  
**System**: CWTP Asset Inventory Management System










