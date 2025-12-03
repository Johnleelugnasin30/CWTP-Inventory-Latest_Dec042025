# System Upgrade Plan - Smart QR Code & AI Integration

## Overview
This document outlines the step-by-step procedure for upgrading the ICT Inventory System with smart QR code features and AI bot integration.

---

## Phase 1: Smart QR Code Enhancements (Priority: HIGH)

### Step 1.1: QR Scan Logging & Analytics Service
**Purpose**: Track QR code usage patterns and user behavior

**Implementation**:
- Create `QrScanLog` model
- Create `QrScanAnalyticsService` 
- Log every QR scan with: timestamp, user info, location (IP), action type, product/request ID
- Store in Firestore and MySQL (dual database)

**Files to Create**:
- `Models/QrScanLog.cs`
- `Services/QrScanAnalyticsService.cs`

### Step 1.2: Enhanced QR Code Generation
**Purpose**: Add action parameters and metadata to QR codes

**Implementation**:
- Update `QrCodeService` to support action parameters
- QR codes can include: `?action=borrow`, `?action=return`, `?action=checkin`
- Add metadata encoding (version, timestamp, permissions)
- Support for different QR types: product, borrow, maintenance

**Files to Modify**:
- `Services/QrCodeService.cs`

### Step 1.3: Interactive QR Detail Page
**Purpose**: Add action buttons based on context

**Implementation**:
- Add "Borrow Now" button if user is logged in and item is available
- Add "Return Item" button for borrow request QR codes
- Add "Check In/Out" buttons for admin/editor roles
- Real-time availability checking

**Files to Modify**:
- `Pages/QR/ProductDetail.cshtml`
- `Pages/QR/ProductDetail.cshtml.cs`

### Step 1.4: Context-Aware QR Codes
**Purpose**: Different views/actions based on user role

**Implementation**:
- Admin/Editor: See full details + management actions
- Regular User: See public info + borrow button
- Guest/Unauthenticated: See basic info only
- Role-based action filtering

**Files to Modify**:
- `Pages/QR/ProductDetail.cshtml.cs`

---

## Phase 2: Advanced QR Code Features (Priority: MEDIUM)

### Step 2.1: QR Code Security & Signatures
**Purpose**: Prevent QR code tampering and ensure authenticity

**Implementation**:
- Add HMAC signature to QR data
- Include expiration timestamps
- Verify signatures on scan
- Support for signed QR codes

**Files to Create/Modify**:
- `Services/QrCodeSecurityService.cs`
- `Services/QrCodeService.cs`

### Step 2.2: Offline-Capable QR Codes
**Purpose**: Work without internet connection

**Implementation**:
- Embed essential product data in QR code (JSON format)
- Progressive enhancement: basic info offline, full features online
- Cache product data in QR payload

**Files to Modify**:
- `Services/QrCodeService.cs`
- `Pages/QR/ProductDetail.cshtml`

### Step 2.3: Multi-Purpose QR Codes
**Purpose**: Single QR code for multiple actions

**Implementation**:
- QR codes that support multiple actions
- Action selection menu on scan
- Batch operations support

**Files to Create**:
- `Pages/QR/ActionSelector.cshtml`

---

## Phase 3: AI Bot Integration (Priority: MEDIUM-HIGH)

### Step 3.1: AI Chatbot Service
**Purpose**: Natural language interaction with inventory system

**Implementation**:
- Create `AIChatbotService` using OpenAI API or Azure Cognitive Services
- Support for Tagalog and English
- Handle queries like:
  - "Ano ang available na laptops?"
  - "Kailan ko dapat ibalik ang item?"
  - "Magkano ang available na monitors?"

**Files to Create**:
- `Models/ChatMessage.cs`
- `Services/AIChatbotService.cs`
- `Pages/AI/Chatbot.cshtml`
- `Pages/AI/Chatbot.cshtml.cs`

### Step 3.2: AI Integration with Inventory
**Purpose**: Connect AI to actual inventory data

**Implementation**:
- AI can query products, borrow requests, user data
- Smart recommendations based on usage patterns
- Automated responses for common questions
- Integration with existing services (ProductService, BorrowingService)

**Files to Modify**:
- `Services/AIChatbotService.cs`

### Step 3.3: AI-Powered Features
**Purpose**: Advanced AI capabilities

**Implementation**:
- Predictive analytics (demand forecasting)
- Maintenance scheduling suggestions
- Usage pattern analysis
- Smart inventory recommendations

**Files to Create**:
- `Services/AIAnalyticsService.cs`

---

## Phase 4: Database & Model Updates

### Step 4.1: Update Models
**Purpose**: Add new fields for enhanced features

**Models to Update**:
- `Product.cs`: Add QR metadata fields
- `BorrowRequest.cs`: Add QR scan tracking
- Create `QrScanLog.cs`: New model for analytics

### Step 4.2: Update Database Schema
**Purpose**: Support new features in MySQL

**Files to Modify**:
- `Data/ApplicationDbContext.cs`
- `Models/MySql/MySqlProduct.cs`
- Create migration scripts

---

## Implementation Order

1. ✅ **Phase 1.1**: QR Scan Logging Service
2. ✅ **Phase 1.2**: Enhanced QR Code Generation
3. ✅ **Phase 1.3**: Interactive QR Detail Page
4. ✅ **Phase 1.4**: Context-Aware QR Codes
5. ✅ **Phase 4.1**: Update Models
6. ✅ **Phase 4.2**: Update Database Schema
7. ⏳ **Phase 2.1**: QR Code Security
8. ⏳ **Phase 2.2**: Offline QR Codes
9. ⏳ **Phase 3.1**: AI Chatbot Service
10. ⏳ **Phase 3.2**: AI Integration
11. ⏳ **Phase 3.3**: AI-Powered Features

---

## Configuration Requirements

### For AI Bot:
- OpenAI API Key OR Azure Cognitive Services Key
- Add to `appsettings.json`:
```json
{
  "AI": {
    "Provider": "OpenAI", // or "Azure"
    "ApiKey": "your-api-key",
    "Model": "gpt-4" // or "gpt-3.5-turbo"
  }
}
```

### For QR Security:
- HMAC signing key (already exists in system)
- QR expiration settings

---

## Testing Checklist

- [ ] QR codes generate with action parameters
- [ ] QR scan logging works correctly
- [ ] Interactive buttons appear based on context
- [ ] Role-based access works on QR pages
- [ ] AI chatbot responds to queries
- [ ] AI can access inventory data
- [ ] Database sync works for new models
- [ ] Security features prevent tampering

---

## Notes

- All changes maintain backward compatibility
- Existing QR codes will continue to work
- New features are opt-in (can be enabled/disabled)
- AI features require API keys (can be disabled if not configured)



