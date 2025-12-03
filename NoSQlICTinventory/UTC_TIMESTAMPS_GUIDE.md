# UTC Timestamps and Timezone Conversion Guide

## Overview

All timestamps in the system are stored in **UTC** (Coordinated Universal Time) to ensure consistency across different timezones. For display purposes, timestamps are converted to **Asia/Manila** (Philippines) timezone.

## Storage

All timestamps are stored in UTC:
- Firestore `Timestamp` objects use UTC internally
- `DateTime.UtcNow` is used when creating timestamps
- `Timestamp.FromDateTime(dateTime.ToUniversalTime())` ensures UTC storage

## Display Conversion

### Current Implementation

The codebase currently uses `.ToLocalTime()` which converts to the server's local timezone. This works if the server is in the Philippines timezone, but is not ideal for distributed systems.

### Recommended Approach

Use the `TimezoneHelper` service for consistent timezone conversion:

```csharp
@using NoSQlICTinventory.Services

// In Razor pages:
@TimezoneHelper.ToPhilippinesTime(login.Timestamp.ToDateTime()).ToString("HH:mm:ss")
```

### Example Usage

```csharp
// Convert UTC timestamp to Philippines time
var phTime = TimezoneHelper.ToPhilippinesTime(utcDateTime);

// Format as string
var formatted = TimezoneHelper.ToPhilippinesTimeString(utcDateTime, "yyyy-MM-dd HH:mm");
```

## Timezone Helper Service

The `TimezoneHelper` class provides:
- `ToPhilippinesTime(DateTime utcDateTime)` - Converts UTC to Asia/Manila
- `ToPhilippinesTimeString(DateTime utcDateTime, string format)` - Converts and formats
- `UtcNow` - Gets current UTC time

## Verification

To verify UTC storage:
1. Check Firestore documents - timestamps should be in UTC
2. Check database logs - all `DateTime.UtcNow` calls
3. Check service methods - should use `Timestamp.GetCurrentTimestamp()` or `DateTime.UtcNow`

## Migration Notes

Existing code using `.ToLocalTime()` will continue to work if the server is in Philippines timezone. For production, consider:
1. Gradually migrating to `TimezoneHelper`
2. Setting server timezone to UTC
3. Using `TimezoneHelper` for all display conversions

## Best Practices

1. **Always store in UTC**: Use `DateTime.UtcNow` or `Timestamp.GetCurrentTimestamp()`
2. **Convert for display**: Use `TimezoneHelper.ToPhilippinesTime()` in views
3. **Never mix timezones**: Don't store local time in database
4. **Document timezone assumptions**: Note when timezone conversion happens

---

**Last Updated**: 2025-01-02




