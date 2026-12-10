namespace PlacementTracker.Api.Dtos;

// One message in the notification bell
public class NotificationResponse
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedOn { get; set; }
}
