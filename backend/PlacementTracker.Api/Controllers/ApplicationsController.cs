using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;
using System.Text;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api")]
public class ApplicationsController : BaseApiController
{
    public ApplicationsController(AppDbContext db) : base(db)
    {
    }

    // POST /api/openings/{openingId}/apply -> student applies
    [HttpPost("openings/{openingId}/apply")]
    public async Task<ActionResult<ApplicationResponse>> Apply(int openingId)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can apply." });
        }

        var opening = await Db.Openings.FindAsync(openingId);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        var alreadyApplied = await Db.JobApplications
            .AnyAsync(a => a.StudentId == currentUser.Id && a.OpeningId == openingId);

        if (alreadyApplied)
        {
            return BadRequest(new { message = "You have already applied to this opening." });
        }

        // The standout feature: never let an ineligible student apply.
        var eligibility = EligibilityChecker.Check(opening, currentUser);
        if (!eligibility.Eligible)
        {
            return BadRequest(new
            {
                message = "You are not eligible for this opening.",
                reasons = eligibility.Reasons
            });
        }

        var application = new JobApplication
        {
            StudentId = currentUser.Id,
            OpeningId = openingId,
            Status = ApplicationStatus.Applied,
            AppliedOn = DateTime.UtcNow
        };

        // The timeline starts with "Applied"
        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            Status = ApplicationStatus.Applied,
            ChangedOn = application.AppliedOn
        });

        Db.JobApplications.Add(application);
        await Db.SaveChangesAsync();

        return Ok(new ApplicationResponse
        {
            Id = application.Id,
            OpeningId = opening.Id,
            CompanyName = opening.CompanyName,
            JobTitle = opening.JobTitle,
            Status = application.Status,
            AppliedOn = application.AppliedOn
        });
    }

    // GET /api/applications/mine -> the logged-in student's applications
    [HttpGet("applications/mine")]
    public async Task<ActionResult<List<ApplicationResponse>>> MyApplications()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var applications = await Db.JobApplications
            .Include(a => a.Opening)
            .Include(a => a.StatusHistory)
            .Include(a => a.Interviews)
            .Include(a => a.Offer)
            .Where(a => a.StudentId == currentUser.Id)
            .OrderByDescending(a => a.AppliedOn)
            .ToListAsync();

        return Ok(applications.Select(a => new ApplicationResponse
        {
            Id = a.Id,
            OpeningId = a.OpeningId,
            CompanyName = a.Opening!.CompanyName,
            JobTitle = a.Opening!.JobTitle,
            Status = a.Status,
            AppliedOn = a.AppliedOn,
            Timeline = a.StatusHistory
                .OrderBy(h => h.ChangedOn)
                .ThenBy(h => h.Id)
                .Select(h => new StatusHistoryStep
                {
                    Status = h.Status,
                    ChangedOn = DateTime.SpecifyKind(h.ChangedOn, DateTimeKind.Utc)
                })
                .ToList(),
            Interviews = a.Interviews
                .OrderBy(i => i.ScheduledAt)
                .Select(i => new InterviewResponse
                {
                    Id = i.Id,
                    ApplicationId = i.JobApplicationId,
                    RoundName = i.RoundName,
                    ScheduledAt = DateTime.SpecifyKind(i.ScheduledAt, DateTimeKind.Utc),
                    Mode = i.Mode,
                    VenueOrLink = i.VenueOrLink,
                    Notes = i.Notes
                })
                .ToList(),
            Offer = a.Offer is null ? null : OfferMapper.ToResponse(a.Offer, a)
        }));
    }

    // GET /api/openings/{openingId}/applications -> admin sees who applied
    [HttpGet("openings/{openingId}/applications")]
    public async Task<ActionResult<List<ApplicantResponse>>> Applicants(int openingId)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can see applicants." });
        }

        var applicants = await Db.JobApplications
            .Include(a => a.Student)
            .Include(a => a.Opening)
            .Include(a => a.Interviews)
            .Include(a => a.Offer)
            .Where(a => a.OpeningId == openingId)
            .OrderBy(a => a.Student!.FullName)
            .ToListAsync();

        return Ok(applicants.Select(a => new ApplicantResponse
        {
            ApplicationId = a.Id,
            StudentId = a.StudentId,
            StudentName = a.Student!.FullName,
            Email = a.Student!.Email,
            Branch = a.Student!.Branch,
            Cgpa = a.Student!.Cgpa,
            BacklogCount = a.Student!.BacklogCount,
            GraduationYear = a.Student!.GraduationYear,
            HasResume = a.Student!.ResumePath != null,
            Status = a.Status,
            AppliedOn = a.AppliedOn,
            Interviews = a.Interviews
                .OrderBy(i => i.ScheduledAt)
                .Select(i => new InterviewResponse
                {
                    Id = i.Id,
                    ApplicationId = i.JobApplicationId,
                    RoundName = i.RoundName,
                    ScheduledAt = DateTime.SpecifyKind(i.ScheduledAt, DateTimeKind.Utc),
                    Mode = i.Mode,
                    VenueOrLink = i.VenueOrLink,
                    Notes = i.Notes
                })
                .ToList(),
            Offer = a.Offer is null ? null : OfferMapper.ToResponse(a.Offer, a)
        }));
    }

    // PUT /api/applications/{id}/status -> admin moves Applied -> Shortlisted -> Selected/Rejected
    [HttpPut("applications/{id}/status")]
    public async Task<ActionResult> UpdateStatus(int id, UpdateStatusRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can change a status." });
        }

        var application = await Db.JobApplications
            .Include(a => a.Opening)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application is null)
        {
            return NotFound(new { message = "Application not found." });
        }

        if (application.Status != request.Status)
        {
            if (!IsAllowedTransition(application.Status, request.Status))
            {
                return BadRequest(new
                {
                    message = $"Cannot change status from {application.Status} to {request.Status}."
                });
            }

            application.Status = request.Status;

            // Record every change so the student sees a timeline
            Db.ApplicationStatusHistory.Add(new ApplicationStatusHistory
            {
                JobApplicationId = application.Id,
                Status = request.Status,
                ChangedOn = DateTime.UtcNow
            });

            // Tell the student their application moved to a new stage
            NotificationWriter.Add(
                Db,
                application.StudentId,
                $"Your application for {application.Opening!.JobTitle} at {application.Opening.CompanyName} is now {request.Status}.",
                "/student/applications");

            await Db.SaveChangesAsync();
        }

        return Ok(new { application.Id, Status = application.Status.ToString() });
    }

    // PUT /api/applications/bulk-status -> admin moves several applications at once.
    // The whole request is rejected if any selected application cannot make the move.
    [HttpPut("applications/bulk-status")]
    public async Task<ActionResult> BulkUpdateStatus(BulkStatusRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can change a status." });
        }

        var ids = request.ApplicationIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return BadRequest(new { message = "Select at least one applicant." });
        }

        var applications = await Db.JobApplications
            .Include(a => a.Opening)
            .Where(a => ids.Contains(a.Id))
            .ToListAsync();

        if (applications.Count != ids.Count)
        {
            return NotFound(new { message = "One or more applications were not found." });
        }

        // Check every row first so we never apply half of the batch.
        var problems = new List<string>();
        foreach (var application in applications)
        {
            if (application.Status == request.Status)
            {
                continue;
            }

            if (!IsAllowedTransition(application.Status, request.Status))
            {
                problems.Add($"{application.Id}: cannot move from {application.Status} to {request.Status}.");
            }
        }

        if (problems.Count > 0)
        {
            return BadRequest(new
            {
                message = $"Bulk update cancelled. {string.Join(" ", problems)}"
            });
        }

        var changed = 0;
        foreach (var application in applications)
        {
            if (application.Status == request.Status)
            {
                continue;
            }

            application.Status = request.Status;

            Db.ApplicationStatusHistory.Add(new ApplicationStatusHistory
            {
                JobApplicationId = application.Id,
                Status = request.Status,
                ChangedOn = DateTime.UtcNow
            });

            NotificationWriter.Add(
                Db,
                application.StudentId,
                $"Your application for {application.Opening!.JobTitle} at {application.Opening.CompanyName} is now {request.Status}.",
                "/student/applications");

            changed++;
        }

        await Db.SaveChangesAsync();

        return Ok(new { updated = changed });
    }

    // DELETE /api/applications/{id} -> student withdraws an application still in "Applied"
    [HttpDelete("applications/{id}")]
    public async Task<ActionResult> Withdraw(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can withdraw applications." });
        }

        var application = await Db.JobApplications.FindAsync(id);

        if (application is null || application.StudentId != currentUser.Id)
        {
            return NotFound(new { message = "Application not found." });
        }

        if (application.Status != ApplicationStatus.Applied)
        {
            return BadRequest(new { message = "You can only withdraw an application that is still Applied." });
        }

        Db.JobApplications.Remove(application);
        await Db.SaveChangesAsync();

        return NoContent();
    }

    // GET /api/openings/{openingId}/applications/export -> CSV download for the admin
    [HttpGet("openings/{openingId}/applications/export")]
    public async Task<IActionResult> ExportApplicants(int openingId)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can export applicants." });
        }

        var opening = await Db.Openings.FindAsync(openingId);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        var applicants = await Db.JobApplications
            .Where(a => a.OpeningId == openingId)
            .OrderBy(a => a.Student!.FullName)
            .Select(a => new
            {
                a.Student!.FullName,
                a.Student!.Email,
                a.Student!.Branch,
                a.Student!.Cgpa,
                a.Student!.BacklogCount,
                a.Student!.GraduationYear,
                a.Status,
                a.AppliedOn
            })
            .ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Student,Email,Branch,CGPA,Backlogs,Graduation year,Status,Applied on");

        foreach (var applicant in applicants)
        {
            csv.AppendLine(string.Join(",", new[]
            {
                CsvEscape(applicant.FullName),
                CsvEscape(applicant.Email),
                CsvEscape(applicant.Branch ?? string.Empty),
                applicant.Cgpa?.ToString("0.00") ?? string.Empty,
                applicant.BacklogCount?.ToString() ?? string.Empty,
                applicant.GraduationYear?.ToString() ?? string.Empty,
                CsvEscape(applicant.Status.ToString()),
                applicant.AppliedOn.ToString("yyyy-MM-dd HH:mm")
            }));
        }

        // A UTF-8 BOM helps Excel open the file with the right encoding
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv.ToString());

        return File(bytes, "text/csv", $"applicants-opening-{openingId}.csv");
    }

    // Allowed moves:
    //   Applied -> Shortlisted / Interview / Selected / Rejected
    //   Shortlisted -> Interview / Selected / Rejected
    //   Interview -> Selected / Rejected
    // Final states (Selected/Rejected) cannot be changed.
    private static bool IsAllowedTransition(ApplicationStatus current, ApplicationStatus next)
    {
        return current switch
        {
            ApplicationStatus.Applied => next is ApplicationStatus.Shortlisted
                or ApplicationStatus.Interview
                or ApplicationStatus.Selected
                or ApplicationStatus.Rejected,
            ApplicationStatus.Shortlisted => next is ApplicationStatus.Interview
                or ApplicationStatus.Selected
                or ApplicationStatus.Rejected,
            ApplicationStatus.Interview => next is ApplicationStatus.Selected
                or ApplicationStatus.Rejected,
            _ => false
        };
    }

    private static string CsvEscape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
