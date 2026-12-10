using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : BaseApiController
{
    public DashboardController(AppDbContext db) : base(db)
    {
    }

    // GET /api/dashboard -> counts for the admin overview cards
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> GetDashboard()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can see the dashboard." });
        }

        var applications = await Db.JobApplications
            .Include(a => a.Student)
            .ToListAsync();

        var response = new DashboardResponse
        {
            Openings = await Db.Openings.CountAsync(),
            Students = await Db.Users.CountAsync(u => u.Role == UserRole.Student),
            Applications = applications.Count,
            Applied = applications.Count(a => a.Status == ApplicationStatus.Applied),
            Shortlisted = applications.Count(a => a.Status == ApplicationStatus.Shortlisted),
            Interview = applications.Count(a => a.Status == ApplicationStatus.Interview),
            Selected = applications.Count(a => a.Status == ApplicationStatus.Selected),
            Rejected = applications.Count(a => a.Status == ApplicationStatus.Rejected),
            OffersByBranch = applications
                .Where(a => a.Status == ApplicationStatus.Selected)
                .GroupBy(a => a.Student?.Branch ?? "Unknown")
                .Select(group => new BranchOfferStat
                {
                    Branch = group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(stat => stat.Count)
                .ThenBy(stat => stat.Branch)
                .ToList()
        };

        return Ok(response);
    }
}
