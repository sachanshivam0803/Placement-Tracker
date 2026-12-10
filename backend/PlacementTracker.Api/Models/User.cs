namespace PlacementTracker.Api.Models;

public class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    // Used to log in, so it must be unique (configured in AppDbContext)
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    // The next four fields only matter for students.
    // They are nullable because an Admin does not need them.
    public string? Branch { get; set; }

    public decimal? Cgpa { get; set; }

    public int? BacklogCount { get; set; }

    public int? GraduationYear { get; set; }

    // Relative path of the uploaded resume, e.g. "uploads/resumes/abc123.pdf".
    // Null when the student has not uploaded one.
    public string? ResumePath { get; set; }
}
