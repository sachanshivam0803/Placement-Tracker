using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api")]
public class OffersController : BaseApiController
{
    private const long MaxLetterSize = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly string _offerFolder;

    public OffersController(
        AppDbContext db,
        IWebHostEnvironment environment,
        IConfiguration configuration) : base(db)
    {
        _environment = environment;
        _configuration = configuration;
        _offerFolder = Path.Combine(
            StoragePaths.GetUploadsRoot(environment, configuration),
            "offers");
    }

    // PUT /api/applications/{applicationId}/offer -> admin creates or updates the offer
    [HttpPut("applications/{applicationId}/offer")]
    public async Task<ActionResult<OfferResponse>> SaveOffer(int applicationId, SaveOfferRequest request)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can create an offer." });
        }

        var application = await Db.JobApplications
            .Include(a => a.Opening)
            .Include(a => a.Offer)
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application is null)
        {
            return NotFound(new { message = "Application not found." });
        }

        if (application.Status != ApplicationStatus.Selected)
        {
            return BadRequest(new { message = "Mark the application as Selected before creating an offer." });
        }

        var role = request.Role?.Trim() ?? string.Empty;
        var location = request.Location?.Trim() ?? string.Empty;

        if (request.Package <= 0)
        {
            return BadRequest(new { message = "Please enter the annual package." });
        }

        if (string.IsNullOrWhiteSpace(role))
        {
            return BadRequest(new { message = "Please enter the offered role." });
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            return BadRequest(new { message = "Please enter the job location." });
        }

        if (request.JoiningDate == default || request.ResponseDeadline == default)
        {
            return BadRequest(new { message = "Please choose the joining date and response deadline." });
        }

        var offer = application.Offer;
        var isNew = offer is null;

        if (offer is not null && offer.Status != OfferStatus.Pending)
        {
            return BadRequest(new { message = "The student has already responded to this offer." });
        }

        if (offer is null)
        {
            offer = new Offer
            {
                JobApplicationId = application.Id,
                Status = OfferStatus.Pending,
                CreatedOn = DateTime.UtcNow
            };
            Db.Offers.Add(offer);
        }

        offer.Package = request.Package;
        offer.Role = role;
        offer.Location = location;
        offer.JoiningDate = request.JoiningDate.ToUniversalTime();
        offer.ResponseDeadline = request.ResponseDeadline.ToUniversalTime();

        await Db.SaveChangesAsync();

        if (isNew)
        {
            NotificationWriter.Add(
                Db,
                application.StudentId,
                $"You received an offer from {application.Opening!.CompanyName} for {application.Opening.JobTitle}. Respond by {offer.ResponseDeadline:dd MMM yyyy}.",
                "/student/offers");

            await Db.SaveChangesAsync();
        }

        return Ok(OfferMapper.ToResponse(offer, application));
    }

    // POST /api/offers/{offerId}/letter -> admin attaches or replaces the offer letter
    [HttpPost("offers/{offerId}/letter")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<OfferResponse>> UploadLetter(int offerId, IFormFile? file)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can upload an offer letter." });
        }

        var offer = await Db.Offers
            .Include(o => o.JobApplication)
                .ThenInclude(a => a!.Opening)
            .FirstOrDefaultAsync(o => o.Id == offerId);

        if (offer is null || offer.JobApplication is null)
        {
            return NotFound(new { message = "Offer not found." });
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please choose a PDF file." });
        }

        if (file.Length > MaxLetterSize)
        {
            return BadRequest(new { message = "The offer letter must be 5 MB or smaller." });
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        if (!await PdfValidator.HasPdfSignatureAsync(file))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        Directory.CreateDirectory(_offerFolder);

        var newFileName = $"{Guid.NewGuid():N}.pdf";
        var newFullPath = Path.Combine(_offerFolder, newFileName);

        await using (var stream = System.IO.File.Create(newFullPath))
        {
            await file.CopyToAsync(stream);
        }

        // The new file is saved, so it is safe to delete the old one
        DeleteLetterFile(offer.OfferLetterPath);

        offer.OfferLetterPath = $"uploads/offers/{newFileName}";
        offer.OfferLetterFileName = Path.GetFileName(file.FileName);
        await Db.SaveChangesAsync();

        return Ok(OfferMapper.ToResponse(offer, offer.JobApplication));
    }

    // GET /api/offers/{offerId}/letter -> the student or an admin downloads the letter
    [HttpGet("offers/{offerId}/letter")]
    public async Task<IActionResult> DownloadLetter(int offerId)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        var offer = await Db.Offers
            .Include(o => o.JobApplication)
            .FirstOrDefaultAsync(o => o.Id == offerId);

        if (offer is null || offer.JobApplication is null)
        {
            return NotFound(new { message = "Offer not found." });
        }

        if (currentUser.Role != UserRole.Admin && offer.JobApplication.StudentId != currentUser.Id)
        {
            return StatusCode(403, new { message = "You can only download your own offer letter." });
        }

        if (string.IsNullOrWhiteSpace(offer.OfferLetterPath))
        {
            return NotFound(new { message = "No offer letter has been attached yet." });
        }

        var fullPath = StoragePaths.Resolve(_environment, _configuration, offer.OfferLetterPath);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new { message = "The offer letter file was not found." });
        }

        var downloadName = string.IsNullOrWhiteSpace(offer.OfferLetterFileName)
            ? $"offer-letter-{offer.Id}.pdf"
            : offer.OfferLetterFileName;

        return PhysicalFile(fullPath, "application/pdf", downloadName);
    }

    // GET /api/offers/mine -> the logged-in student's offers
    [HttpGet("offers/mine")]
    public async Task<ActionResult<List<OfferResponse>>> MyOffers()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can see their offers." });
        }

        var offers = await Db.Offers
            .Include(o => o.JobApplication)
                .ThenInclude(a => a!.Opening)
            .Where(o => o.JobApplication!.StudentId == currentUser.Id)
            .OrderByDescending(o => o.CreatedOn)
            .ToListAsync();

        return Ok(offers
            .Where(o => o.JobApplication is not null)
            .Select(o => OfferMapper.ToResponse(o, o.JobApplication!))
            .ToList());
    }

    // POST /api/offers/{offerId}/accept -> student accepts a pending offer
    [HttpPost("offers/{offerId}/accept")]
    public async Task<ActionResult<OfferResponse>> Accept(int offerId)
    {
        return await Respond(offerId, accept: true);
    }

    // POST /api/offers/{offerId}/decline -> student declines a pending offer
    [HttpPost("offers/{offerId}/decline")]
    public async Task<ActionResult<OfferResponse>> Decline(int offerId)
    {
        return await Respond(offerId, accept: false);
    }

    private async Task<ActionResult<OfferResponse>> Respond(int offerId, bool accept)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Student)
        {
            return StatusCode(403, new { message = "Only students can respond to offers." });
        }

        var offer = await Db.Offers
            .Include(o => o.JobApplication)
                .ThenInclude(a => a!.Opening)
            .FirstOrDefaultAsync(o => o.Id == offerId);

        if (offer is null || offer.JobApplication is null || offer.JobApplication.StudentId != currentUser.Id)
        {
            return NotFound(new { message = "Offer not found." });
        }

        if (offer.Status != OfferStatus.Pending)
        {
            return BadRequest(new { message = "You have already responded to this offer." });
        }

        if (offer.ResponseDeadline < DateTime.UtcNow)
        {
            return BadRequest(new { message = "The response deadline for this offer has passed." });
        }

        var application = offer.JobApplication;
        var verb = accept ? "accepted" : "declined";

        offer.Status = accept ? OfferStatus.Accepted : OfferStatus.Declined;
        offer.RespondedOn = DateTime.UtcNow;

        // Tell every admin so they can update their records
        var admins = await Db.Users
            .Where(u => u.Role == UserRole.Admin)
            .ToListAsync();

        foreach (var admin in admins)
        {
            NotificationWriter.Add(
                Db,
                admin.Id,
                $"{currentUser.FullName} {verb} the offer for {application.Opening!.JobTitle} at {application.Opening.CompanyName}.",
                $"/admin/openings/{application.OpeningId}/applicants");
        }

        await Db.SaveChangesAsync();

        return Ok(OfferMapper.ToResponse(offer, application));
    }

    private void DeleteLetterFile(string? relativePath)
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
