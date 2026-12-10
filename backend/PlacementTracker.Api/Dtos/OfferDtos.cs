using System.ComponentModel.DataAnnotations;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Dtos;

// One offer sent to the Angular app
public class OfferResponse
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public decimal Package { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public DateTime ResponseDeadline { get; set; }
    public OfferStatus Status { get; set; }
    public DateTime? RespondedOn { get; set; }
    public bool HasLetter { get; set; }
    public string? LetterFileName { get; set; }
    public DateTime CreatedOn { get; set; }
}

// Admin fills this form to create or update an offer
public class SaveOfferRequest
{
    [Required]
    public decimal Package { get; set; }

    [Required]
    public string Role { get; set; } = string.Empty;

    [Required]
    public string Location { get; set; } = string.Empty;

    [Required]
    public DateTime JoiningDate { get; set; }

    [Required]
    public DateTime ResponseDeadline { get; set; }
}
