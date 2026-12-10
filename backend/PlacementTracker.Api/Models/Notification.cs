namespace PlacementTracker.Api.Models;

// One row = one message shown in a user's notification bell.
public class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Message { get; set; } = string.Empty;

    // Angular route that opens when the user clicks the notification,
    // for example "/student/applications". Null when there is nothing to open.
    public string? Link { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
