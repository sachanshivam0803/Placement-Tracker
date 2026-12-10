namespace PlacementTracker.Api.Dtos;

// One student row on the admin students page
public class StudentRowResponse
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

// Result of a CSV import
public class ImportStudentsResponse
{
    public int Created { get; set; }
    public int Skipped { get; set; }
    public List<ImportRowError> Errors { get; set; } = new();
}

// One row that could not be imported, and why
public class ImportRowError
{
    public int Row { get; set; }
    public string Message { get; set; } = string.Empty;
}
