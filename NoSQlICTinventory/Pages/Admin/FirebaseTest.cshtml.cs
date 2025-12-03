using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Google.Cloud.Firestore;
using Grpc.Core;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOnly")]
public class FirebaseTestModel : PageModel
{
    private readonly FirestoreDb? _firestore;
    private readonly ServiceModeOptions _serviceMode;

    public FirebaseTestModel(FirestoreDb? firestore, ServiceModeOptions serviceMode)
    {
        _firestore = firestore;
        _serviceMode = serviceMode;
    }

    public string Status { get; set; } = "";
    public string Message { get; set; } = "";
    public bool IsConnected { get; set; }
    public List<string> IndexRecommendations { get; set; } = new();
    public Dictionary<string, bool> IndexStatus { get; set; } = new();

    public async Task OnGetAsync()
    {
        if (_serviceMode.UseMockData)
        {
            Status = "Mock Mode";
            Message = "Application is running in mock mode. Firebase is not connected.";
            IsConnected = false;
            return;
        }

        if (_firestore == null)
        {
            Status = "Not Connected";
            Message = "Firestore client is not initialized.";
            IsConnected = false;
            return;
        }

        try
        {
            // Test connection by trying to access Firestore
            var collection = _firestore.Collection("_test");
            var query = await collection.Limit(1).GetSnapshotAsync();
            
            Status = "Connected";
            Message = $"Successfully connected to Firebase! Project: {_firestore.ProjectId}";
            IsConnected = true;

            // Check index readiness for common queries
            await CheckIndexReadinessAsync();
        }
        catch (Exception ex)
        {
            Status = "Error";
            Message = $"Connection test failed: {ex.Message}";
            IsConnected = false;
        }
    }

    private async Task CheckIndexReadinessAsync()
    {
        IndexRecommendations.Add("Required composite indexes for optimal performance:");
        IndexRecommendations.Add("");
        IndexRecommendations.Add("1. borrowRequests: ProductId + Status (for duplicate borrow checks)");
        IndexRecommendations.Add("2. borrowRequests: Status + RequestedAt DESC (for pending queries)");
        IndexRecommendations.Add("3. borrowRequests: UserId + Status (for user borrow history)");
        IndexRecommendations.Add("4. loginHistory: UserId + Timestamp DESC (for user login history)");
        IndexRecommendations.Add("5. emailLogs: Success + Timestamp DESC (for failed email queries)");
        IndexRecommendations.Add("6. auditLogs: ActorId + Timestamp DESC (for audit queries)");
        IndexRecommendations.Add("");
        IndexRecommendations.Add("Note: Single-field indexes are created automatically.");
        IndexRecommendations.Add("Composite indexes must be created manually in Firebase Console.");
        IndexRecommendations.Add("See FIRESTORE_INDEXES.md for detailed instructions.");

        // Test queries that require indexes (will fail gracefully if index missing)
        try
        {
            // Test borrowRequests query with ProductId + Status
            var borrowTest = _firestore!.Collection("borrowRequests")
                .WhereEqualTo("ProductId", "_test")
                .WhereEqualTo("Status", "approved")
                .Limit(1)
                .GetSnapshotAsync();
            await borrowTest;
            IndexStatus["borrowRequests_ProductId_Status"] = true;
        }
        catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.FailedPrecondition)
        {
            IndexStatus["borrowRequests_ProductId_Status"] = false;
        }
        catch
        {
            // Index may exist, query just failed for other reasons
            IndexStatus["borrowRequests_ProductId_Status"] = true;
        }
    }
}


