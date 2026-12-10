using Microsoft.AspNetCore.Mvc;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api")]
public class ResumeController : BaseApiController
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly string _resumeFolder;

    public ResumeController(
        AppDbContext db,
        IWebHostEnvironment environment,
        IConfiguration configuration) : base(db)
    {
        _environment = environment;
        _configuration = configuration;
        _resumeFolder = Path.Combine(
            StoragePaths.GetUploadsRoot(environment, configuration),
            "resumes");
    }

    // POST /api/profile/resume -> student uploads or replaces their resume
    [HttpPost("profile/resume")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<StudentProfileResponse>> UploadResume(IFormFile file)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can upload a resume." });
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please choose a PDF file." });
        }

        if (file.Length > MaxFileSize)
        {
            return BadRequest(new { message = "The resume must be 5 MB or smaller." });
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        if (!await PdfValidator.HasPdfSignatureAsync(file))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        Directory.CreateDirectory(_resumeFolder);

        var newFileName = $"{Guid.NewGuid():N}.pdf";
        var newFullPath = Path.Combine(_resumeFolder, newFileName);

        await using (var stream = System.IO.File.Create(newFullPath))
        {
            await file.CopyToAsync(stream);
        }

        // The new file is saved, so it is safe to delete the old one
        DeleteFile(currentUser.ResumePath);

        currentUser.ResumePath = $"uploads/resumes/{newFileName}";
        await Db.SaveChangesAsync();

        return Ok(ToProfileResponse(currentUser));
    }

    // GET /api/profile/resume -> student downloads their own resume
    [HttpGet("profile/resume")]
    public async Task<IActionResult> DownloadOwnResume()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students have a resume." });
        }

        return DownloadResumeFile(currentUser);
    }

    // GET /api/students/{studentId}/resume -> admin (or the student) downloads a resume
    [HttpGet("students/{studentId}/resume")]
    public async Task<IActionResult> DownloadStudentResume(int studentId)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin && currentUser.Id != studentId)
        {
            return StatusCode(403, new { message = "You can only download your own resume." });
        }

        var student = await Db.Users.FindAsync(studentId);

        if (student is null || student.Role != UserRole.Student)
        {
            return NotFound(new { message = "Student not found." });
        }

        return DownloadResumeFile(student);
    }

    private IActionResult DownloadResumeFile(User student)
    {
        if (string.IsNullOrWhiteSpace(student.ResumePath))
        {
            return NotFound(new { message = "This student has not uploaded a resume." });
        }

        var fullPath = StoragePaths.Resolve(_environment, _configuration, student.ResumePath);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new { message = "The resume file was not found." });
        }

        return PhysicalFile(fullPath, "application/pdf", $"resume-student-{student.Id}.pdf");
    }

    private void DeleteFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var fullPath = StoragePaths.Resolve(_environment, _configuration, relativePath);

        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private static StudentProfileResponse ToProfileResponse(User user) => new()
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
