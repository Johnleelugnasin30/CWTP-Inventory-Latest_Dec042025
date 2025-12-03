using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace NoSQlICTinventory.Pages.QR;

public class ActionSelectorModel : PageModel
{
    public string? EntityId { get; set; }
    public string? QrType { get; set; }
    public List<string> AvailableActions { get; set; } = new();
    public bool IsAuthenticated { get; set; }
    public string? UserRole { get; set; }

    public IActionResult OnGetAsync(string? id, string? type = "product", string? actions = null)
    {
        EntityId = id;
        QrType = type;
        IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
        UserRole = User.FindFirstValue("role");

        if (string.IsNullOrEmpty(actions))
        {
            // Default actions based on type and role
            if (type == "product")
            {
                AvailableActions.Add("view");
                if (IsAuthenticated)
                {
                    AvailableActions.Add("borrow");
                }
                if (UserRole == "admin" || UserRole == "editor")
                {
                    AvailableActions.Add("manage");
                    AvailableActions.Add("checkin");
                    AvailableActions.Add("checkout");
                }
            }
            else if (type == "borrow")
            {
                AvailableActions.Add("view");
                if (IsAuthenticated)
                {
                    AvailableActions.Add("return");
                }
                if (UserRole == "admin" || UserRole == "editor")
                {
                    AvailableActions.Add("manage");
                }
            }
        }
        else
        {
            // Parse comma-separated actions
            AvailableActions = actions.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .ToList();
        }

        if (AvailableActions.Count == 0)
        {
            AvailableActions.Add("view");
        }

        return Page();
    }

    public IActionResult OnPostSelectActionAsync(string? id, string? type, string action)
    {
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(action))
        {
            return BadRequest();
        }

        // Redirect to appropriate page based on action
        return action.ToLower() switch
        {
            "view" => RedirectToPage(type == "borrow" ? "/QR/BorrowDetail" : "/QR/ProductDetail", new { id }),
            "borrow" => RedirectToPage("/User/ProductDetail", new { id }),
            "return" => RedirectToPage("/User/MyBorrows"),
            "manage" => RedirectToPage(type == "borrow" ? "/Admin/BorrowRequests" : "/Admin/Products/Edit", new { id }),
            "checkin" => RedirectToPage("/Admin/Products/Edit", new { id, action = "checkin" }),
            "checkout" => RedirectToPage("/Admin/Products/Edit", new { id, action = "checkout" }),
            _ => RedirectToPage("/QR/ProductDetail", new { id })
        };
    }
}



