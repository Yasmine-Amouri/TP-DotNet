namespace tp4.ViewModels;

public class RentalOperationResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }

    public static RentalOperationResult Succeeded() => new() { Success = true };

    public static RentalOperationResult Failed(string message) =>
        new() { Success = false, ErrorMessage = message };
}
