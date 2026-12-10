using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Services;

// Small helper that adds notification rows.
// The controller's next SaveChangesAsync stores them together with the main change.
public static class NotificationWriter
{
    public static void Add(AppDbContext db, int userId, string message, string? link = null)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Message = message,
            Link = link
        });
    }

    // Tell every currently eligible student about a new opening.
    // The list is small in this project, so checking each student is fine.
    public static async Task AddForEligibleStudentsAsync(AppDbContext db, Opening opening)
    {
        var students = await db.Users
            .Where(u => u.Role == UserRole.Student)
            .ToListAsync();

        foreach (var student in students)
        {
            if (EligibilityChecker.Check(opening, student).Eligible)
            {
                Add(
                    db,
                    student.Id,
                    $"New opening: {opening.JobTitle} at {opening.CompanyName}.",
                    $"/student/openings/{opening.Id}");
            }
        }
    }
}
