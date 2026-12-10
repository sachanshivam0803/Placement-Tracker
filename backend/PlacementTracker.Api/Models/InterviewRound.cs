namespace PlacementTracker.Api.Models;

// One row = one interview round scheduled for an application.
public class InterviewRound
{
    public int Id { get; set; }

    public int JobApplicationId { get; set; }

    public JobApplication? JobApplication { get; set; }

    // For example "Aptitude", "Technical" or "HR"
    public string RoundName { get; set; } = string.Empty;

    public DateTime ScheduledAt { get; set; }

    // "Online" or "On-campus"
    public string Mode { get; set; } = "Online";

    // Meeting link for online rounds, or the room/venue for on-campus rounds
    public string? VenueOrLink { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
