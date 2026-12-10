namespace PlacementTracker.Api.Models;

// One row = one status change.
// Together, the rows form the timeline a student sees on "My applications".
public class ApplicationStatusHistory
{
    public int Id { get; set; }

    public int JobApplicationId { get; set; }

    public JobApplication? JobApplication { get; set; }

    public ApplicationStatus Status { get; set; }

    public DateTime ChangedOn { get; set; } = DateTime.UtcNow;
}
