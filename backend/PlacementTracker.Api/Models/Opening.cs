namespace PlacementTracker.Api.Models;

public class Opening
{
    public int Id { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string JobTitle { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    // ----- Eligibility rules (checked for every student) -----

    // For example "CSE". Use "Any" to allow every branch.
    public string EligibleBranch { get; set; } = string.Empty;

    public decimal MinCgpa { get; set; }

    public int MaxBacklogs { get; set; }

    public int GraduationYear { get; set; }

    // Students cannot apply after this date/time
    public DateTime Deadline { get; set; }

    // The admin can close an opening early, even before the deadline
    public bool IsClosed { get; set; }

    // Optional PDF from the company (role details, requirements, etc.).
    // Relative path like "uploads/openings/abc123.pdf". Null when not attached.
    public string? DocumentPath { get; set; }

    // The original file name, so students see a friendly name when downloading
    public string? DocumentFileName { get; set; }

    public DateTime PostedOn { get; set; } = DateTime.UtcNow;
}
