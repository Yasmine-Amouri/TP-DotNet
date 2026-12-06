namespace tp4.ViewModels;

public class RentalHistoryItemVm
{
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public DateTime RentedAt { get; set; }
}
