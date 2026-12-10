namespace PlacementTracker.Api.Models;

// One row = the offer made to one selected application.
// A student accepts or declines it from the Offers page.
public class Offer
{
    public int Id { get; set; }

    // One offer per application (configured in AppDbContext)
    public int JobApplicationId { get; set; }

    public JobApplication? JobApplication { get; set; }

    // Annual package in LPA, for example 12.5
    public decimal Package { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public DateTime JoiningDate { get; set; }

    // Relative path like "uploads/offers/abc123.pdf". Null when not attached.
    public string? OfferLetterPath { get; set; }

    // The original file name, shown on the download button
    public string? OfferLetterFileName { get; set; }

    // The student must accept or decline before this date/time
    public DateTime ResponseDeadline { get; set; }

    public OfferStatus Status { get; set; } = OfferStatus.Pending;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    // Set when the student accepts or declines
    public DateTime? RespondedOn { get; set; }
}
