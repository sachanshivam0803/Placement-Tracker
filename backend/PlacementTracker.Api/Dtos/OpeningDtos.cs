using System.ComponentModel.DataAnnotations;

namespace PlacementTracker.Api.Dtos;

// Admin fills this form to post an opening
public class CreateOpeningRequest
{
    [Required]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    public string JobTitle { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    // "Any" means every branch is allowed
    [Required]
    public string EligibleBranch { get; set; } = string.Empty;

    [Required]
    public decimal MinCgpa { get; set; }

    [Required]
    public int MaxBacklogs { get; set; }

    [Required]
    public int GraduationYear { get; set; }

    [Required]
    public DateTime Deadline { get; set; }
}

// Admin edits an existing opening. Same fields as posting, plus the closed flag.
public class UpdateOpeningRequest : CreateOpeningRequest
{
    public bool IsClosed { get; set; }
}

// What the API sends back for an opening
public class OpeningResponse
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string EligibleBranch { get; set; } = string.Empty;
    public decimal MinCgpa { get; set; }
    public int MaxBacklogs { get; set; }
    public int GraduationYear { get; set; }
    public DateTime Deadline { get; set; }
    public bool IsClosed { get; set; }
    public DateTime PostedOn { get; set; }
    public int ApplicantCount { get; set; }

    // True when the admin attached a company document (PDF)
    public bool HasDocument { get; set; }

    // Original file name of the attached document, null when there is none
    public string? DocumentFileName { get; set; }
}
