namespace PlacementTracker.Api.Models;

// One row = one notice on the placement notice board.
public class Announcement
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Normal;

    // Null or "Any" means every branch can see it
    public string? TargetBranch { get; set; }

    // Null means every graduation year can see it
    public int? TargetBatch { get; set; }

    // Null means the announcement never expires
    public DateTime? ExpiresOn { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
