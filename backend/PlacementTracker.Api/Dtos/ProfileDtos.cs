using System.ComponentModel.DataAnnotations;

namespace PlacementTracker.Api.Dtos;

// What the student profile page reads
public class StudentProfileResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public decimal? Cgpa { get; set; }
    public int? BacklogCount { get; set; }
    public int? GraduationYear { get; set; }
    public bool HasResume { get; set; }
}

// What the student profile page sends when saving
public class UpdateProfileRequest
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Branch { get; set; } = string.Empty;

    [Required, Range(0, 10)]
    public decimal Cgpa { get; set; }

    [Required, Range(0, 1000)]
    public int BacklogCount { get; set; }

    [Required, Range(2000, 2100)]
    public int GraduationYear { get; set; }
}
