using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/openings")]
public class OpeningsController : BaseApiController
{
    private const long MaxDocumentSize = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly string _documentFolder;

    public OpeningsController(
        AppDbContext db,
        IWebHostEnvironment environment,
        IConfiguration configuration) : base(db)
    {
        _environment = environment;
        _configuration = configuration;
        _documentFolder = Path.Combine(
            StoragePaths.GetUploadsRoot(environment, configuration),
            "openings");
    }

    // GET /api/openings -> every opening, newest first
    [HttpGet]
    public async Task<ActionResult<List<OpeningResponse>>> GetOpenings()
    {
        var openings = await Db.Openings
            .OrderByDescending(o => o.PostedOn)
            .Select(o => new OpeningResponse
            {
                Id = o.Id,
                CompanyName = o.CompanyName,
                JobTitle = o.JobTitle,
                Description = o.Description,
                EligibleBranch = o.EligibleBranch,
                MinCgpa = o.MinCgpa,
                MaxBacklogs = o.MaxBacklogs,
                GraduationYear = o.GraduationYear,
                Deadline = DateTime.SpecifyKind(o.Deadline, DateTimeKind.Utc),
                IsClosed = o.IsClosed,
                PostedOn = DateTime.SpecifyKind(o.PostedOn, DateTimeKind.Utc),
                ApplicantCount = Db.JobApplications.Count(a => a.OpeningId == o.Id),
                HasDocument = o.DocumentPath != null,
                DocumentFileName = o.DocumentFileName
            })
            .ToListAsync();

        return Ok(openings);
    }

    // POST /api/openings -> admin only
    [HttpPost]
    public async Task<ActionResult<OpeningResponse>> CreateOpening(CreateOpeningRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can post openings." });
        }

        var opening = new Opening
        {
            CompanyName = request.CompanyName.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Description = request.Description.Trim(),
            EligibleBranch = request.EligibleBranch.Trim(),
            MinCgpa = request.MinCgpa,
            MaxBacklogs = request.MaxBacklogs,
            GraduationYear = request.GraduationYear,
            Deadline = request.Deadline.ToUniversalTime(),
            PostedOn = DateTime.UtcNow
        };

        Db.Openings.Add(opening);
        await Db.SaveChangesAsync();

        // Tell every currently eligible student about the new opening
        await NotificationWriter.AddForEligibleStudentsAsync(Db, opening);
        await Db.SaveChangesAsync();

        return Ok(ToResponse(opening, applicantCount: 0));
    }

    // PUT /api/openings/{id} -> admin only (edit, close or reopen)
    [HttpPut("{id}")]
    public async Task<ActionResult<OpeningResponse>> UpdateOpening(int id, UpdateOpeningRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can edit openings." });
        }

        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        opening.CompanyName = request.CompanyName.Trim();
        opening.JobTitle = request.JobTitle.Trim();
        opening.Description = request.Description.Trim();
        opening.EligibleBranch = request.EligibleBranch.Trim();
        opening.MinCgpa = request.MinCgpa;
        opening.MaxBacklogs = request.MaxBacklogs;
        opening.GraduationYear = request.GraduationYear;
        opening.Deadline = request.Deadline.ToUniversalTime();
        opening.IsClosed = request.IsClosed;

        await Db.SaveChangesAsync();

        var applicantCount = await Db.JobApplications.CountAsync(a => a.OpeningId == opening.Id);
        return Ok(ToResponse(opening, applicantCount));
    }

    // GET /api/openings/{id} -> one opening with applicant count
    [HttpGet("{id}")]
    public async Task<ActionResult<OpeningResponse>> GetOpening(int id)
    {
        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        var applicantCount = await Db.JobApplications.CountAsync(a => a.OpeningId == id);
        return Ok(ToResponse(opening, applicantCount));
    }

    // DELETE /api/openings/{id} -> admin only, and only after the opening is closed
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteOpening(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can delete openings." });
        }

        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        // Delete is only offered for openings the admin has already closed.
        if (!opening.IsClosed)
        {
            return BadRequest(new { message = "Close the opening before deleting it." });
        }

        Db.Openings.Remove(opening);
        await Db.SaveChangesAsync();

        // The database row is gone, so the uploaded document can be removed too
        DeleteDocumentFile(opening.DocumentPath);

        return NoContent();
    }

    // POST /api/openings/{id}/document -> admin attaches or replaces the company PDF
    [HttpPost("{id}/document")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<OpeningResponse>> UploadDocument(int id, IFormFile? file)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can upload a document." });
        }

        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please choose a PDF file." });
        }

        if (file.Length > MaxDocumentSize)
        {
            return BadRequest(new { message = "The document must be 5 MB or smaller." });
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        if (!await PdfValidator.HasPdfSignatureAsync(file))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        Directory.CreateDirectory(_documentFolder);

        var newFileName = $"{Guid.NewGuid():N}.pdf";
        var newFullPath = Path.Combine(_documentFolder, newFileName);

        await using (var stream = System.IO.File.Create(newFullPath))
        {
            await file.CopyToAsync(stream);
        }

        // The new file is saved, so it is safe to delete the old one
        DeleteDocumentFile(opening.DocumentPath);

        opening.DocumentPath = $"uploads/openings/{newFileName}";
        opening.DocumentFileName = Path.GetFileName(file.FileName);
        await Db.SaveChangesAsync();

        var applicantCount = await Db.JobApplications.CountAsync(a => a.OpeningId == opening.Id);
        return Ok(ToResponse(opening, applicantCount));
    }

    // GET /api/openings/{id}/document -> any logged-in user downloads the company PDF
    [HttpGet("{id}/document")]
    public async Task<IActionResult> DownloadDocument(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        if (string.IsNullOrWhiteSpace(opening.DocumentPath))
        {
            return NotFound(new { message = "This opening has no document." });
        }

        var fullPath = StoragePaths.Resolve(_environment, _configuration, opening.DocumentPath);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new { message = "The document file was not found." });
        }

        var downloadName = string.IsNullOrWhiteSpace(opening.DocumentFileName)
            ? $"opening-{opening.Id}-document.pdf"
            : opening.DocumentFileName;

        return PhysicalFile(fullPath, "application/pdf", downloadName);
    }

    // GET /api/openings/{id}/eligibility -> can the logged-in student apply?
    [HttpGet("{id}/eligibility")]
    public async Task<ActionResult<EligibilityResponse>> CheckEligibility(int id)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can check eligibility." });
        }

        var opening = await Db.Openings.FindAsync(id);
        if (opening is null)
        {
            return NotFound(new { message = "Opening not found." });
        }

        return Ok(EligibilityChecker.Check(opening, currentUser));
    }

    private static OpeningResponse ToResponse(Opening o, int applicantCount) => new()
    {
        Id = o.Id,
        CompanyName = o.CompanyName,
        JobTitle = o.JobTitle,
        Description = o.Description,
        EligibleBranch = o.EligibleBranch,
        MinCgpa = o.MinCgpa,
        MaxBacklogs = o.MaxBacklogs,
        GraduationYear = o.GraduationYear,

        // SQL Server does not remember DateTimeKind, so mark these as UTC.
        // That makes the JSON end with "Z" and the browser shows local time.
        Deadline = DateTime.SpecifyKind(o.Deadline, DateTimeKind.Utc),
        IsClosed = o.IsClosed,
        PostedOn = DateTime.SpecifyKind(o.PostedOn, DateTimeKind.Utc),
        ApplicantCount = applicantCount,
        HasDocument = !string.IsNullOrWhiteSpace(o.DocumentPath),
        DocumentFileName = o.DocumentFileName
    };

    private void DeleteDocumentFile(string? relativePath)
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
}
