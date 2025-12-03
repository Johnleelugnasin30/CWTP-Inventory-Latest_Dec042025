using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class MyBorrowsModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly UserService _userService;

    public MyBorrowsModel(BorrowingService borrowingService, UserService userService)
    {
        _borrowingService = borrowingService;
        _userService = userService;
    }

    public IReadOnlyList<BorrowRequest> MyBorrows { get; set; } = Array.Empty<BorrowRequest>();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrEmpty(userEmail))
        {
            var user = await _userService.GetByEmailAsync(userEmail);
            if (user != null)
            {
                var allRequests = await _borrowingService.GetByUserIdAsync(user.Id);
                MyBorrows = allRequests.Where(r => r.Status == "approved" || r.Status == "pending" || r.Status == "return_requested" || r.Status == "returned").OrderByDescending(r => r.RequestedAt.ToDateTime()).ToList();
            }
        }
    }

    public async Task<IActionResult> OnPostRequestReturnAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            ErrorMessage = "Request ID is required.";
            return RedirectToPage();
        }

        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            ErrorMessage = "User email not found. Please log in again.";
            return RedirectToPage();
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            ErrorMessage = "User account not found.";
            return RedirectToPage();
        }

        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            ErrorMessage = "Borrowing request not found.";
            return RedirectToPage();
        }

        if (request.UserId != user.Id)
        {
            ErrorMessage = "You can only return items that you borrowed.";
            return RedirectToPage();
        }

        if (request.Status != "approved")
        {
            ErrorMessage = "Only approved borrowing requests can be returned.";
            return RedirectToPage();
        }

        try
        {
            await _borrowingService.RequestReturnAsync(requestId);
            
            Message = "Return request submitted successfully! The administrator will process your return request.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error submitting return request: {ex.Message}";
        }

        return RedirectToPage();
    }
}

