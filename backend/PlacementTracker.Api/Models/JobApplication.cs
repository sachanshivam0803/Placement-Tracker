namespace PlacementTracker.Api.Models;

// One row = one student applying to one opening.
// Named JobApplication so it does not clash with other "Application" types.
public class JobApplication
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public User? Student { get; set; }

    public int OpeningId { get; set; }

    public Opening? Opening { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;

    public DateTime AppliedOn { get; set; } = DateTime.UtcNow;

    // Every status change, oldest first when read from the API
    public List<ApplicationStatusHistory> StatusHistory { get; set; } = new();

    // Interview rounds scheduled by the admin for this application
    public List<InterviewRound> Interviews { get; set; } = new();

    // The offer made to the student once the application is Selected
    public Offer? Offer { get; set; }
}
