namespace PlacementTracker.Api.Dtos;

// Returned by GET /api/openings/{id}/eligibility.
// If Eligible is false, Reasons explains every rule that failed.
public class EligibilityResponse
{
    public bool Eligible { get; set; }
    public List<string> Reasons { get; set; } = new();
}
