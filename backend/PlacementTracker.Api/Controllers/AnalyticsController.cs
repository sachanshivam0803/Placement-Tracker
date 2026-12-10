using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/admin/analytics")]
public class AnalyticsController : BaseApiController
{
    public AnalyticsController(AppDbContext db) : base(db)
    {
    }

    // GET /api/admin/analytics -> every number the analytics page needs, in one call
    [HttpGet]
    public async Task<ActionResult<AnalyticsResponse>> GetAnalytics()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can see analytics." });
        }

        var totalStudents = await Db.Users.CountAsync(u => u.Role == UserRole.Student);
        var totalOpenings = await Db.Openings.CountAsync();

        // Load applications once with the student and opening names we group by
        var applications = await Db.JobApplications
            .Include(a => a.Student)
            .Include(a => a.Opening)
            .Include(a => a.StatusHistory)
            .ToListAsync();

        // Placement numbers come from offers the students actually accepted
        var offers = await Db.Offers
            .Include(o => o.JobApplication)
                .ThenInclude(a => a!.Student)
            .Include(o => o.JobApplication)
                .ThenInclude(a => a!.Opening)
            .ToListAsync();

        var accepted = offers
            .Where(o => o.Status == OfferStatus.Accepted)
            .ToList();

        // A student counts once even if they accepted offers from two companies
        var acceptedStudentIds = accepted
            .Where(o => o.JobApplication is not null)
            .Select(o => o.JobApplication!.StudentId)
            .Distinct()
            .ToList();

        var response = new AnalyticsResponse
        {
            TotalStudents = totalStudents,
            TotalOpenings = totalOpenings,
            TotalApplications = applications.Count,
            SelectedStudents = acceptedStudentIds.Count,
            PlacementRate = totalStudents == 0
                ? 0
                : Math.Round(acceptedStudentIds.Count * 100.0 / totalStudents, 1),
            PendingOffers = offers.Count(o => o.Status == OfferStatus.Pending),
            AcceptedOffers = accepted.Count,
            DeclinedOffers = offers.Count(o => o.Status == OfferStatus.Declined),

            // How many applications ever reached each stage.
            // Every application starts at Applied, so that is simply the total.
            Funnel = new List<FunnelStage>
            {
                new() { Stage = "Applied", Count = applications.Count },
                new()
                {
                    Stage = "Shortlisted",
                    Count = applications.Count(a => a.StatusHistory.Any(h => h.Status == ApplicationStatus.Shortlisted))
                },
                new()
                {
                    Stage = "Interview",
                    Count = applications.Count(a => a.StatusHistory.Any(h => h.Status == ApplicationStatus.Interview))
                },
                new()
                {
                    Stage = "Selected",
                    Count = applications.Count(a => a.StatusHistory.Any(h => h.Status == ApplicationStatus.Selected))
                }
            },

            OffersByBranch = offers
                .Where(o => o.JobApplication is not null)
                .GroupBy(o => o.JobApplication!.Student?.Branch ?? "Unknown")
                .Select(group => new BranchOfferStat
                {
                    Branch = group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(stat => stat.Count)
                .ThenBy(stat => stat.Branch)
                .ToList(),

            OffersByCompany = offers
                .Where(o => o.JobApplication is not null)
                .GroupBy(o => o.JobApplication!.Opening?.CompanyName ?? "Unknown")
                .Select(group => new CompanyOfferStat
                {
                    Company = group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(stat => stat.Count)
                .ThenBy(stat => stat.Company)
                .ToList(),

            ApplicationsPerWeek = BuildWeeklySeries(applications)
        };

        return Ok(response);
    }

    // Last 8 weeks (including this one), oldest first.
    // Weeks start on Monday so the chart is easy to read.
    private static List<WeekApplicationStat> BuildWeeklySeries(List<JobApplication> applications)
    {
        var today = DateTime.UtcNow.Date;
        var thisMonday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        var weeks = new List<WeekApplicationStat>();

        for (var offset = 7; offset >= 0; offset--)
        {
            var weekStart = thisMonday.AddDays(-7 * offset);
            var weekEnd = weekStart.AddDays(7);

            weeks.Add(new WeekApplicationStat
            {
                WeekStart = weekStart,
                Count = applications.Count(a => a.AppliedOn >= weekStart && a.AppliedOn < weekEnd)
            });
        }

        return weeks;
    }
}
