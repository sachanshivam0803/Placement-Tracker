using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController : BaseApiController
{
    public NotificationsController(AppDbContext db) : base(db)
    {
    }

    // GET /api/notifications -> the logged-in user's latest 50 notifications
    [HttpGet]
    public async Task<ActionResult<List<NotificationResponse>>> GetMine()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var notifications = await Db.Notifications
            .Where(n => n.UserId == currentUser.Id)
            .OrderByDescending(n => n.CreatedOn)
            .Take(50)
            .Select(n => new NotificationResponse
            {
                Id = n.Id,
                Message = n.Message,
                Link = n.Link,
                IsRead = n.IsRead,
                CreatedOn = DateTime.SpecifyKind(n.CreatedOn, DateTimeKind.Utc)
            })
            .ToListAsync();

        return Ok(notifications);
    }

    // PUT /api/notifications/{id}/read -> mark one message as read
    [HttpPut("{id}/read")]
    public async Task<ActionResult> MarkRead(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var notification = await Db.Notifications.FindAsync(id);

        if (notification is null || notification.UserId != currentUser.Id)
        {
            return NotFound(new { message = "Notification not found." });
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await Db.SaveChangesAsync();
        }

        return NoContent();
    }

    // PUT /api/notifications/read-all -> clear the unread badge
    [HttpPut("read-all")]
    public async Task<ActionResult> MarkAllRead()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var unread = await Db.Notifications
            .Where(n => n.UserId == currentUser.Id && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unread)
        {
            notification.IsRead = true;
        }

        await Db.SaveChangesAsync();

        return NoContent();
    }
}
