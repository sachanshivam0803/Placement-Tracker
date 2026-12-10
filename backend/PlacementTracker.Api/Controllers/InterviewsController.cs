using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api")]
public class InterviewsController : BaseApiController
{
    public InterviewsController(AppDbContext db) : base(db)
    {
    }

    // POST /api/applications/{applicationId}/interviews -> admin schedules a round
    [HttpPost("applications/{applicationId}/interviews")]
    public async Task<ActionResult<InterviewResponse>> Schedule(int applicationId, CreateInterviewRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can schedule interviews." });
        }

        var application = await Db.JobApplications
            .Include(a => a.Opening)
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application is null)
        {
            return NotFound(new { message = "Application not found." });
        }

        if (string.IsNullOrWhiteSpace(request.RoundName))
        {
            return BadRequest(new { message = "Please enter the interview round." });
        }

        if (string.IsNullOrWhiteSpace(request.Mode))
        {
            return BadRequest(new { message = "Please choose Online or On-campus." });
        }

        var interview = new InterviewRound
        {
            JobApplicationId = application.Id,
            RoundName = request.RoundName.Trim(),
            ScheduledAt = request.ScheduledAt.ToUniversalTime(),
            Mode = request.Mode.Trim(),
            VenueOrLink = request.VenueOrLink?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedOn = DateTime.UtcNow
        };

        Db.InterviewRounds.Add(interview);

        // Scheduling the first round naturally moves the student into the Interview stage.
        if (application.Status is ApplicationStatus.Applied or ApplicationStatus.Shortlisted)
        {
            application.Status = ApplicationStatus.Interview;

            Db.ApplicationStatusHistory.Add(new ApplicationStatusHistory
            {
                JobApplicationId = application.Id,
                Status = ApplicationStatus.Interview,
                ChangedOn = DateTime.UtcNow
            });
        }

        // Tell the student where to find the details
        NotificationWriter.Add(
            Db,
            application.StudentId,
            $"Interview scheduled for {application.Opening!.CompanyName} - {application.Opening.JobTitle}: {interview.RoundName} round.",
            "/student/applications");

        await Db.SaveChangesAsync();

        return Ok(ToResponse(interview));
    }

    // DELETE /api/interviews/{id} -> admin removes a scheduled round
    [HttpDelete("interviews/{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can remove interviews." });
        }

        var interview = await Db.InterviewRounds.FindAsync(id);
        if (interview is null)
        {
            return NotFound(new { message = "Interview not found." });
        }

        Db.InterviewRounds.Remove(interview);
        await Db.SaveChangesAsync();

        return NoContent();
    }

    private static InterviewResponse ToResponse(InterviewRound interview) => new()
    {
        Id = interview.Id,
        ApplicationId = interview.JobApplicationId,
        RoundName = interview.RoundName,
        // SQL Server does not keep DateTimeKind, so mark it UTC for the browser
        ScheduledAt = DateTime.SpecifyKind(interview.ScheduledAt, DateTimeKind.Utc),
        Mode = interview.Mode,
        VenueOrLink = interview.VenueOrLink,
        Notes = interview.Notes
    };
}
