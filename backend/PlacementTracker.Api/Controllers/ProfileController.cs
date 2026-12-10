using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/profile")]
public class ProfileController : BaseApiController
{
    public ProfileController(AppDbContext db) : base(db)
    {
    }

    // GET /api/profile -> the logged-in student's profile
    [HttpGet]
    public async Task<ActionResult<StudentProfileResponse>> GetProfile()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students have a profile." });
        }

        return Ok(ToResponse(currentUser));
    }

    // PUT /api/profile -> update branch, CGPA, backlogs and graduation year
    [HttpPut]
    public async Task<ActionResult<StudentProfileResponse>> UpdateProfile(UpdateProfileRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can edit a profile." });
        }

        currentUser.FullName = request.FullName.Trim();
        currentUser.Branch = request.Branch.Trim();
        currentUser.Cgpa = request.Cgpa;
        currentUser.BacklogCount = request.BacklogCount;
        currentUser.GraduationYear = request.GraduationYear;

        await Db.SaveChangesAsync();

        return Ok(ToResponse(currentUser));
    }

    private static StudentProfileResponse ToResponse(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Branch = user.Branch,
        Cgpa = user.Cgpa,
        BacklogCount = user.BacklogCount,
        GraduationYear = user.GraduationYear,
        HasResume = !string.IsNullOrWhiteSpace(user.ResumePath)
    };
}
