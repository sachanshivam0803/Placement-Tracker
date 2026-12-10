using System.ComponentModel.DataAnnotations;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Dtos;

// A student's own application (used on the "My Applications" page)
public class ApplicationResponse
{
    public int Id { get; set; }
    public int OpeningId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; }
    public DateTime AppliedOn { get; set; }
    public List<StatusHistoryStep> Timeline { get; set; } = new();
    public List<InterviewResponse> Interviews { get; set; } = new();
    public OfferResponse? Offer { get; set; }
}

// One step of an application's history ("Applied", "Shortlisted", ...)
public class StatusHistoryStep
{
    public ApplicationStatus Status { get; set; }
    public DateTime ChangedOn { get; set; }
}

// An applicant seen by the admin on one opening's page
public class ApplicantResponse
{
    public int ApplicationId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public decimal? Cgpa { get; set; }
    public int? BacklogCount { get; set; }
    public int? GraduationYear { get; set; }
    public bool HasResume { get; set; }
    public ApplicationStatus Status { get; set; }
    public DateTime AppliedOn { get; set; }
    public List<InterviewResponse> Interviews { get; set; } = new();
    public OfferResponse? Offer { get; set; }
}

// Admin sends { "status": "Shortlisted" } to move an application forward
public class UpdateStatusRequest
{
    public ApplicationStatus Status { get; set; }
}

// Admin sends { "applicationIds": [1, 2], "status": "Shortlisted" }
// to move several applications at once.
public class BulkStatusRequest
{
    public List<int> ApplicationIds { get; set; } = new();
    public ApplicationStatus Status { get; set; }
}
