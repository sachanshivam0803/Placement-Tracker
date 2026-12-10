using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/announcements")]
public class AnnouncementsController : BaseApiController
{
    public AnnouncementsController(AppDbContext db) : base(db)
    {
    }

    // GET /api/announcements
    // Admin: every announcement (including expired ones)
    // Student: only active announcements that target their branch and batch
    [HttpGet]
    public async Task<ActionResult<List<AnnouncementResponse>>> GetAnnouncements()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role == UserRole.Admin)
        {
            var all = await Db.Announcements
                .OrderByDescending(a => a.CreatedOn)
                .ToListAsync();

            return Ok(all.Select(ToResponse).ToList());
        }

        var active = await Db.Announcements
            .Where(a => a.ExpiresOn == null || a.ExpiresOn >= DateTime.UtcNow)
            .OrderByDescending(a => a.CreatedOn)
            .ToListAsync();

        return Ok(active
            .Where(a => IsTargeted(a, currentUser))
            .Select(ToResponse)
            .ToList());
    }

    // POST /api/announcements -> admin posts a notice
    [HttpPost]
    public async Task<ActionResult<AnnouncementResponse>> CreateAnnouncement(SaveAnnouncementRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can post announcements." });
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var body = request.Body?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest(new { message = "Please enter a title." });
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return BadRequest(new { message = "Please enter the announcement text." });
        }

        var announcement = new Announcement
        {
            Title = title,
            Body = body,
            Priority = request.Priority,
            TargetBranch = NormalizeBranch(request.TargetBranch),
            TargetBatch = request.TargetBatch is > 0 ? request.TargetBatch : null,
            ExpiresOn = request.ExpiresOn?.ToUniversalTime(),
            CreatedOn = DateTime.UtcNow
        };

        Db.Announcements.Add(announcement);
        await Db.SaveChangesAsync();

        // Tell every student who can see this announcement
        if (!IsExpired(announcement))
        {
            var students = await Db.Users
                .Where(u => u.Role == UserRole.Student)
                .ToListAsync();

            foreach (var student in students)
            {
                if (!IsTargeted(announcement, student))
                {
                    continue;
                }

                NotificationWriter.Add(
                    Db,
                    student.Id,
                    announcement.Priority == AnnouncementPriority.High
                        ? $"Important announcement: {announcement.Title}"
                        : $"New announcement: {announcement.Title}",
                    "/student/announcements");
            }

            await Db.SaveChangesAsync();
        }

        return Ok(ToResponse(announcement));
    }

    // PUT /api/announcements/{id} -> admin edits a notice
    [HttpPut("{id}")]
    public async Task<ActionResult<AnnouncementResponse>> UpdateAnnouncement(int id, SaveAnnouncementRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can edit announcements." });
        }

        var announcement = await Db.Announcements.FindAsync(id);

        if (announcement is null)
        {
            return NotFound(new { message = "Announcement not found." });
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var body = request.Body?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest(new { message = "Please enter a title." });
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return BadRequest(new { message = "Please enter the announcement text." });
        }

        announcement.Title = title;
        announcement.Body = body;
        announcement.Priority = request.Priority;
        announcement.TargetBranch = NormalizeBranch(request.TargetBranch);
        announcement.TargetBatch = request.TargetBatch is > 0 ? request.TargetBatch : null;
        announcement.ExpiresOn = request.ExpiresOn?.ToUniversalTime();

        await Db.SaveChangesAsync();

        return Ok(ToResponse(announcement));
    }

    // DELETE /api/announcements/{id} -> admin removes a notice
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteAnnouncement(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can delete announcements." });
        }

        var announcement = await Db.Announcements.FindAsync(id);

        if (announcement is null)
        {
            return NotFound(new { message = "Announcement not found." });
        }

        Db.Announcements.Remove(announcement);
        await Db.SaveChangesAsync();

        return NoContent();
    }

    private static string? NormalizeBranch(string? branch)
    {
        if (string.IsNullOrWhiteSpace(branch) ||
            string.Equals(branch.Trim(), "Any", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return branch.Trim();
    }

    private static bool IsTargeted(Announcement announcement, User student)
    {
        if (!string.IsNullOrWhiteSpace(announcement.TargetBranch) &&
            !string.Equals(announcement.TargetBranch, student.Branch, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (announcement.TargetBatch.HasValue &&
            announcement.TargetBatch.Value != student.GraduationYear)
        {
            return false;
        }

        return true;
    }

    private static bool IsExpired(Announcement announcement)
    {
        return announcement.ExpiresOn.HasValue && announcement.ExpiresOn.Value < DateTime.UtcNow;
    }

    private static AnnouncementResponse ToResponse(Announcement announcement)
    {
        return new AnnouncementResponse
        {
            Id = announcement.Id,
            Title = announcement.Title,
            Body = announcement.Body,
            Priority = announcement.Priority,
            TargetBranch = announcement.TargetBranch,
            TargetBatch = announcement.TargetBatch,
            ExpiresOn = announcement.ExpiresOn is null
                ? null
                : DateTime.SpecifyKind(announcement.ExpiresOn.Value, DateTimeKind.Utc),
            CreatedOn = DateTime.SpecifyKind(announcement.CreatedOn, DateTimeKind.Utc),
            IsExpired = IsExpired(announcement)
        };
    }
}
