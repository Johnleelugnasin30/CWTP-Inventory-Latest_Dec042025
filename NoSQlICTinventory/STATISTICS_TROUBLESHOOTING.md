# Statistics Charts Troubleshooting Guide

## Why Statistics Charts Might Be Empty

### Possible Reasons:

1. **No Borrow Requests in Selected Time Period**
   - The charts filter data by the selected days (7, 30, or 90 days)
   - If there are no borrow requests in the last 7 days, the "Most Borrowed Products" chart will be empty
   - **Solution**: Try selecting "30 Days" or "90 Days" to see more historical data

2. **Empty or Null Product Names**
   - If borrow requests exist but don't have `ProductName` set, they won't appear in the chart
   - **Solution**: Ensure all borrow requests have valid product names

3. **No Products in Database**
   - The "Status Breakdown" chart requires products to exist
   - If there are no products, or all products have null/empty status, the chart will be empty
   - **Solution**: Add products to the inventory with valid status values

4. **Database Connection Issues**
   - Firestore quota exceeded or connection problems
   - **Solution**: Check application logs for errors

5. **Cache Issues**
   - Old cached data might be showing empty results
   - **Solution**: Clear browser cache or wait for cache expiration (5 minutes)

## Solutions Implemented

### 1. Fallback to All-Time Data
- If no data found in the selected period (7-30 days), the system now automatically tries to fetch all-time data (up to 365 days)
- This ensures charts show data even if recent activity is low

### 2. Better Data Filtering
- Added null/empty checks for `ProductName` and `Status` fields
- Prevents errors from invalid data

### 3. Improved Chart Rendering
- Charts always attempt to render
- Empty states show helpful messages when no data is available

## How to Verify Data Exists

1. **Check Borrow Requests**:
   - Go to "Borrow & Return Requests" page
   - Verify that requests exist and have product names

2. **Check Products**:
   - Go to "Inventory" page
   - Verify products exist and have status values (available, borrowed, broken, etc.)

3. **Check Time Period**:
   - On Statistics page, try different time periods (7, 30, 90 days)
   - The system will now show all-time data if recent data is empty

## Manual Data Verification

If charts are still empty after trying the above:

1. **Check Firestore Console**:
   - Verify `borrowRequests` collection has documents
   - Verify `products` collection has documents
   - Check that documents have required fields (`ProductName`, `Status`)

2. **Check Application Logs**:
   - Look for Firestore quota errors
   - Look for data fetching errors

3. **Test with Sample Data**:
   - Create a test borrow request with a valid product name
   - Wait a few minutes for cache to refresh
   - Check Statistics page again

## Expected Behavior

- **With Data**: Charts display with maroon theme, Inter font, white text
- **Without Data**: Empty state messages appear explaining why no data is shown
- **Fallback**: If recent data is empty, all-time data (up to 365 days) is shown automatically



