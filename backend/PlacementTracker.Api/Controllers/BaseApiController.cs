using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Controllers;

// Shared helper for controllers that need to know who is calling.
// The caller proves their identity with a JWT in the Authorization header.
// [Authorize] is inherited by every controller that derives from this class,
// so any action without a valid token returns 401 automatically.
[Microsoft.AspNetCore.Authorization.Authorize]
public abstract class BaseApiController : ControllerBase
{
    protected readonly AppDbContext Db;

    protected BaseApiController(AppDbContext db)
    {
        Db = db;
    }

    protected async Task<User?> GetCurrentUserAsync()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(idValue, out var userId))
        {
            return null;
        }

        return await Db.Users.FindAsync(userId);
    }
}
