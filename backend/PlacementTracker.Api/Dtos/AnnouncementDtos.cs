using System.ComponentModel.DataAnnotations;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Dtos;

// One notice on the notice board
public class AnnouncementResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public AnnouncementPriority Priority { get; set; }
    public string? TargetBranch { get; set; }
    public int? TargetBatch { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public DateTime CreatedOn { get; set; }
    public bool IsExpired { get; set; }
}

// Admin fills this form to create or edit an announcement
public class SaveAnnouncementRequest
{
    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Normal;

    // Leave blank or use "Any" to target every branch
    public string? TargetBranch { get; set; }

    // Leave empty to target every graduation year
    public int? TargetBatch { get; set; }

    // Leave empty to keep the announcement forever
    public DateTime? ExpiresOn { get; set; }
}
