namespace NoSQlICTinventory.Models;

public class AdjustQuantityResult
{
    public bool Success { get; set; }
    public int OldQuantity { get; set; }
    public int NewQuantity { get; set; }
    public int Delta { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}




