# System Documentation
## CWTP Asset Inventory System

This folder contains comprehensive documentation for the CWTP Asset Inventory System, including Data Flow Diagrams (DFD), Entity Relationship Diagrams (ERD), and Data Dictionary.

---

## 📚 Documentation Files

### 1. [DFD_GUIDELINES.md](./DFD_GUIDELINES.md)
**Data Flow Diagram Guidelines**

Complete guide for creating Data Flow Diagrams including:
- Level 0: Context Diagram
- Level 1: System Decomposition
- Level 2: Detailed Process Flows
- Data stores and data flows
- DFD symbols reference
- Step-by-step drawing instructions

### 2. [ERD_GUIDELINES.md](./ERD_GUIDELINES.md)
**Entity Relationship Diagram Guidelines**

Complete guide for creating Entity Relationship Diagrams including:
- All 6 entities with detailed attributes
- Relationships and cardinality
- ERD symbols reference
- Complete ERD structure
- Step-by-step drawing instructions

### 3. [DATA_DICTIONARY.md](./DATA_DICTIONARY.md)
**Data Dictionary**

Comprehensive data dictionary including:
- Complete field documentation for all entities
- Data types and constraints
- Field descriptions and examples
- Index strategies
- Naming conventions
- Validation rules

---

## 🎯 Quick Start

1. **For DFD Creation:**
   - Start with `DFD_GUIDELINES.md`
   - Follow Level 0 → Level 1 → Level 2
   - Use the symbols reference section

2. **For ERD Creation:**
   - Start with `ERD_GUIDELINES.md`
   - Review all entities and attributes
   - Follow the relationship mapping
   - Use the drawing instructions

3. **For Database Implementation:**
   - Start with `DATA_DICTIONARY.md`
   - Review field definitions
   - Follow naming conventions
   - Implement indexes as specified

---

## 📊 System Overview

### Entities:
1. **AppUser** - User accounts and authentication
2. **Product** - Inventory items
3. **BorrowRequest** - Borrowing requests
4. **LoginHistory** - Login activity logs
5. **AdminMessage** - User-to-admin messages
6. **AuditLog** - System activity audit trail

### Main Processes:
1. **User Management** - Registration, authentication, approval
2. **Product Management** - CRUD operations for inventory
3. **Borrowing Management** - Request creation and processing
4. **Authentication & Authorization** - Login, OTP, sessions
5. **Audit & Logging** - Activity tracking
6. **Notification Management** - Email and messages

---

## 🔗 Related Files

- Database Schema: `../database_schema.sql`
- System Models: `../Models/`
- Services: `../Services/`

---

## 📝 Notes

- All documentation follows standard notation conventions
- Timestamps are stored in UTC
- GUIDs are used for all primary keys
- Email addresses are normalized to lowercase
- Status fields use string enums

---

**Last Updated:** 2024-01-20

















