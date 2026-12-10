using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Services;

// Turns an Offer row into the shape the Angular app expects.
// Shared by the offers, applications and analytics controllers.
public static class OfferMapper
{
    public static OfferResponse ToResponse(Offer offer, JobApplication application)
    {
        return new OfferResponse
        {
            Id = offer.Id,
            ApplicationId = offer.JobApplicationId,
            CompanyName = application.Opening?.CompanyName ?? string.Empty,
            JobTitle = application.Opening?.JobTitle ?? string.Empty,
            Package = offer.Package,
            Role = offer.Role,
            Location = offer.Location,

            // SQL Server does not remember DateTimeKind, so mark these as UTC
            JoiningDate = ToUtc(offer.JoiningDate),
            ResponseDeadline = ToUtc(offer.ResponseDeadline),
            Status = offer.Status,
            RespondedOn = offer.RespondedOn is null ? null : ToUtc(offer.RespondedOn.Value),
            HasLetter = !string.IsNullOrWhiteSpace(offer.OfferLetterPath),
            LetterFileName = offer.OfferLetterFileName,
            CreatedOn = ToUtc(offer.CreatedOn)
        };
    }

    private static DateTime ToUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
