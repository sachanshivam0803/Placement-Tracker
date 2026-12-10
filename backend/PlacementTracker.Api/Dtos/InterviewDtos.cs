using System.ComponentModel.DataAnnotations;

namespace PlacementTracker.Api.Dtos;

// One interview round sent to the Angular app
public class InterviewResponse
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string RoundName { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string? VenueOrLink { get; set; }
    public string? Notes { get; set; }
}

// Admin fills this form to schedule a round
public class CreateInterviewRequest
{
    [Required]
    public string RoundName { get; set; } = string.Empty;

    [Required]
    public DateTime ScheduledAt { get; set; }

    // "Online" or "On-campus"
    [Required]
    public string Mode { get; set; } = "Online";

    public string? VenueOrLink { get; set; }

    public string? Notes { get; set; }
}
