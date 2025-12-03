# Level 0 Data Flow Diagram (Context Diagram)
## CWTP Asset Inventory Management System

---

## Diagram Overview

A Level 0 DFD (Context Diagram) shows the system as a single process with all external entities and the data flows between them.

---

## Visual Representation

```
┌─────────────────────────────────────────────────────────────────────────┐
│                                                                         │
│              CWTP Asset Inventory Management System                    │
│                                                                         │
│  ┌─────────────────────────────────────────────────────────────────┐  │
│  │  • User Authentication & Authorization                          │  │
│  │  • Product Management                                           │  │
│  │  • Borrowing/Return Management                                  │  │
│  │  • QR Code Generation & Processing                              │  │
│  │  • User Management                                               │  │
│  │  • Analytics & Reporting                                         │  │
│  │  • Audit Logging                                                 │  │
│  │  • Email Notifications                                           │  │
│  └─────────────────────────────────────────────────────────────────┘  │
│                                                                         │
└─────────────────────────────────────────────────────────────────────────┘
         │                    │                    │                    │
         │                    │                    │                    │
    ┌────▼────┐         ┌─────▼─────┐        ┌─────▼─────┐       ┌─────▼─────┐
    │  Admin  │         │  Editor   │        │   User    │       │   QR      │
    │         │         │           │        │           │       │  Scanner  │
    └────┬────┘         └─────┬─────┘        └─────┬─────┘       └─────┬─────┘
         │                    │                    │                    │
         │                    │                    │                    │
    ┌────▼────────────────────▼────────────────────▼────────────────────▼────┐
    │                                                                        │
    │                    Firestore Database                                  │
    │                    (Primary Storage)                                   │
    │                                                                        │
    └────────────────────────────────────────────────────────────────────────┘
         │
         │
    ┌────▼────┐
    │  MySQL  │
    │Database │
    │(Sync)  │
    └─────────┘
         │
         │
    ┌────▼────┐
    │  Email  │
    │ Service │
    │ (SMTP)  │
    └─────────┘
```

---

## External Entities

### 1. **Admin**
- **Description**: System administrator with full access
- **Interactions**: 
  - Manages users, products, categories
  - Approves/rejects borrow requests
  - Views analytics and reports
  - Manages system settings

### 2. **Editor**
- **Description**: Limited administrator role
- **Interactions**:
  - Views borrowed items
  - Limited product management
  - Views dashboard statistics

### 3. **User**
- **Description**: Regular system user
- **Interactions**:
  - Browses products
  - Creates borrow requests
  - Views own borrow history
  - Manages profile

### 4. **QR Scanner**
- **Description**: External device/application that scans QR codes
- **Interactions**:
  - Scans product QR codes
  - Scans borrow request QR codes
  - Accesses public QR pages

### 5. **Firestore Database**
- **Description**: Google Cloud Firestore (NoSQL) - Primary database
- **Interactions**:
  - Stores all system data (users, products, borrow requests, logs)
  - Real-time data retrieval
  - Primary write operations

### 6. **MySQL Database**
- **Description**: Relational database - Secondary storage for synchronization
- **Interactions**:
  - Receives synchronized data from Firestore
  - Used for complex queries and reporting
  - Maintains referential integrity

### 7. **Email Service (SMTP)**
- **Description**: External email service provider
- **Interactions**:
  - Sends approval/rejection emails
  - Sends borrow notifications
  - Sends return reminders
  - Sends account status emails

---

## Data Flows

### From Admin to System:
1. **Login Credentials** → System
2. **User Management Requests** → System (create, approve, reject, edit, delete users)
3. **Product Management Requests** → System (create, update, delete products)
4. **Borrow Request Decisions** → System (approve, reject, process return)
5. **Category Management** → System (create, update categories)
6. **Analytics Queries** → System (dashboard stats, reports)
7. **System Configuration** → System

### From System to Admin:
1. **User List** → Admin
2. **Product Inventory** → Admin
3. **Borrow Requests** → Admin
4. **Dashboard Statistics** → Admin
5. **Analytics & Charts** → Admin
6. **Login History** → Admin
7. **Audit Logs** → Admin
8. **System Notifications** → Admin

### From Editor to System:
1. **Login Credentials** → System
2. **View Requests** → System (borrowed items, dashboard)

### From System to Editor:
1. **Borrowed Items List** → Editor
2. **Dashboard Statistics** → Editor
3. **Limited Product Views** → Editor

### From User to System:
1. **Registration Data** → System (email, password, first name, last name)
2. **Login Credentials** → System
3. **Borrow Requests** → System (product ID, reason, dates)
4. **Return Requests** → System
5. **Profile Updates** → System
6. **QR Code Scans** → System (via QR Scanner)

### From System to User:
1. **Product Catalog** → User
2. **Product Details** → User
3. **Borrow Request Status** → User
4. **My Borrows List** → User
5. **Email Notifications** → User (via Email Service)
6. **QR Code Images** → User
7. **Profile Information** → User

### From QR Scanner to System:
1. **QR Code Data** → System (product ID, borrow ID, token)
2. **Scan Requests** → System

### From System to QR Scanner:
1. **QR Code URLs** → QR Scanner
2. **Product Information** → QR Scanner (public view)
3. **Borrow Request Details** → QR Scanner (if authenticated)

### From System to Firestore Database:
1. **User Data** → Firestore (create, update, delete)
2. **Product Data** → Firestore (create, update, delete)
3. **Borrow Request Data** → Firestore (create, update, delete)
4. **Login History** → Firestore
5. **Audit Logs** → Firestore
6. **QR Scan Logs** → Firestore
7. **Category Data** → Firestore

### From Firestore Database to System:
1. **User Records** → System
2. **Product Records** → System
3. **Borrow Request Records** → System
4. **Login History Records** → System
5. **Audit Log Records** → System
6. **QR Scan Log Records** → System
7. **Category Records** → System

### From System to MySQL Database:
1. **Synchronized User Data** → MySQL
2. **Synchronized Product Data** → MySQL
3. **Synchronized Borrow Request Data** → MySQL
4. **Synchronized Login History** → MySQL
5. **Synchronized Audit Logs** → MySQL

### From MySQL Database to System:
1. **Query Results** → System (for reporting)
2. **Synchronized Data** → System (read operations)

### From System to Email Service:
1. **Email Requests** → Email Service (approval, rejection, notifications)
2. **Email Content** → Email Service (HTML emails with QR codes)

### From Email Service to System:
1. **Email Delivery Status** → System (success/failure)
2. **Email Logs** → System

---

## Data Flow Descriptions

### Authentication Flows:
- **Login Request**: User credentials → System → Firestore (verify) → System → User (session)
- **Registration**: User data → System → Firestore (create) → MySQL (sync) → Email Service (notification)

### Product Management Flows:
- **Create Product**: Admin → Product data → System → Firestore (store) → MySQL (sync) → QR Code generation → System → Admin (confirmation)
- **Update Product**: Admin → Product updates → System → Firestore (update) → MySQL (sync) → System → Admin (confirmation)

### Borrowing Flows:
- **Create Borrow Request**: User → Request data → System → Firestore (store) → MySQL (sync) → Email Service (notification to admin) → System → User (confirmation)
- **Approve Request**: Admin → Approval decision → System → Firestore (update) → MySQL (sync) → Product quantity update → QR Code generation → Email Service (notification) → System → Admin (confirmation)
- **Process Return**: Admin → Return action → System → Firestore (update) → MySQL (sync) → Product quantity update → Email Service (notification) → System → Admin (confirmation)

### QR Code Flows:
- **Generate QR**: System → Product/Borrow data → QR Code Service → QR Image → Firestore (store URL) → System
- **Scan QR**: QR Scanner → QR data → System → Firestore (verify, retrieve) → System → QR Scanner (product/borrow info)

### Reporting Flows:
- **Dashboard Stats**: Admin → Query request → System → Firestore (read) → MySQL (read) → System → Admin (charts, KPIs)
- **Analytics**: Admin → Analytics request → System → Firestore (aggregate) → MySQL (complex queries) → System → Admin (reports)

---

## Notes

1. **Dual Database Architecture**: All writes go to Firestore first, then sync to MySQL. Reads primarily from Firestore, with MySQL used for complex reporting queries.

2. **Cache Layer**: System uses in-memory caching (IMemoryCache) for frequently accessed data (products, pending requests, dashboard stats) to reduce database reads.

3. **Email Notifications**: System sends emails asynchronously for user approvals, borrow approvals/rejections, return reminders, and account status changes.

4. **QR Code Security**: QR codes use HMAC-signed tokens with expiration for security. Public QR pages show limited information; full access requires authentication.

5. **Audit Trail**: All significant actions (create, update, delete) are logged to Firestore and MySQL for audit purposes.

6. **Role-Based Access**: Different data flows based on user role (Admin, Editor, User) with appropriate access controls.

---

## Legend

- **→**: Data flow direction
- **External Entity**: Rectangle with rounded corners
- **System Process**: Large rectangle (the system)
- **Data Store**: Open rectangle (databases)
- **Data Flow**: Arrow with label describing the data

---

*This Level 0 DFD provides a high-level overview of the system's interactions with external entities. For detailed process flows, refer to Level 1 DFD (if created).*

