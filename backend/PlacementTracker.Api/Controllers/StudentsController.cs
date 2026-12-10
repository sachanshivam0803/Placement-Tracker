using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/admin/students")]
public class StudentsController : BaseApiController
{
    // Every imported student gets this password and can change it after logging in.
    private const string DefaultPassword = "Student@123";
    private const long MaxCsvSize = 1 * 1024 * 1024;

    private readonly IPasswordHasher<User> _hasher;

    public StudentsController(AppDbContext db, IPasswordHasher<User> hasher) : base(db)
    {
        _hasher = hasher;
    }

    // GET /api/admin/students -> every student account
    [HttpGet]
    public async Task<ActionResult<List<StudentRowResponse>>> GetStudents()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can see students." });
        }

        var students = await Db.Users
            .Where(u => u.Role == UserRole.Student)
            .OrderBy(u => u.FullName)
            .Select(u => new StudentRowResponse
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Branch = u.Branch,
                Cgpa = u.Cgpa,
                BacklogCount = u.BacklogCount,
                GraduationYear = u.GraduationYear,
                HasResume = u.ResumePath != null
            })
            .ToListAsync();

        return Ok(students);
    }

    // GET /api/admin/students/import-template -> a ready-to-fill CSV
    [HttpGet("import-template")]
    public async Task<IActionResult> DownloadTemplate()
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can download the template." });
        }

        var csv = new StringBuilder();
        csv.AppendLine("fullName,email,branch,cgpa,backlogs,graduationYear");
        csv.AppendLine("Asha Verma,asha.verma@example.com,CSE,8.40,0,2027");

        // A UTF-8 BOM helps Excel open the file with the right encoding
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv.ToString());

        return File(bytes, "text/csv", "student-import-template.csv");
    }

    // POST /api/admin/students/import -> create many students from a CSV file
    [HttpPost("import")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<ImportStudentsResponse>> Import(IFormFile? file)
    {
        var currentUser = await GetCurrentUserAsync();

        if (currentUser is null)
        {
            return Unauthorized(new { message = "Please log in." });
        }

        if (currentUser.Role != UserRole.Admin)
        {
            return StatusCode(403, new { message = "Only an admin can import students." });
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please choose a CSV file." });
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only .csv files are allowed." });
        }

        if (file.Length > MaxCsvSize)
        {
            return BadRequest(new { message = "The CSV must be 1 MB or smaller." });
        }

        using var reader = new StreamReader(file.OpenReadStream());
        var content = await reader.ReadToEndAsync();
        var lines = content.Split('\n');

        var result = new ImportStudentsResponse();
        var newUsers = new List<User>();
        var emailValidator = new EmailAddressAttribute();

        // Existing accounts and duplicates inside this same file
        var usedEmails = new HashSet<string>(
            await Db.Users.Select(u => u.Email).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < lines.Length; index++)
        {
            var raw = lines[index].Trim().TrimStart('\uFEFF').Trim();

            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var rowNumber = index + 1;

            // Skip a header row like "fullName,email,branch,cgpa,backlogs,graduationYear"
            if (rowNumber == 1 &&
                raw.Contains("fullname", StringComparison.OrdinalIgnoreCase) &&
                raw.Contains("email", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var cells = raw.Split(',').Select(cell => cell.Trim().Trim('"')).ToArray();
            var rowErrors = new List<string>();

            if (cells.Length < 6)
            {
                result.Errors.Add(new ImportRowError
                {
                    Row = rowNumber,
                    Message = "Expected 6 columns: fullName,email,branch,cgpa,backlogs,graduationYear."
                });
                result.Skipped++;
                continue;
            }

            var fullName = cells[0];
            var email = cells[1].ToLowerInvariant();
            var branch = cells[2];

            if (string.IsNullOrWhiteSpace(fullName))
            {
                rowErrors.Add("Full name is required.");
            }

            if (!emailValidator.IsValid(email))
            {
                rowErrors.Add("Email is not valid.");
            }
            else if (usedEmails.Contains(email))
            {
                rowErrors.Add("This email is already registered or appears twice in the file.");
            }

            if (string.IsNullOrWhiteSpace(branch))
            {
                rowErrors.Add("Branch is required.");
            }

            if (!decimal.TryParse(cells[3], NumberStyles.Number, CultureInfo.InvariantCulture, out var cgpa) ||
                cgpa < 0 || cgpa > 10)
            {
                rowErrors.Add("CGPA must be a number between 0 and 10.");
            }

            if (!int.TryParse(cells[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var backlogs) ||
                backlogs < 0)
            {
                rowErrors.Add("Backlogs must be a whole number of 0 or more.");
            }

            if (!int.TryParse(cells[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var graduationYear) ||
                graduationYear < 2000 || graduationYear > 2100)
            {
                rowErrors.Add("Graduation year must be between 2000 and 2100.");
            }

            if (rowErrors.Count > 0)
            {
                result.Errors.Add(new ImportRowError
                {
                    Row = rowNumber,
                    Message = string.Join(" ", rowErrors)
                });
                result.Skipped++;
                continue;
            }

            usedEmails.Add(email);

            var student = new User
            {
                FullName = fullName,
                Email = email,
                Role = UserRole.Student,
                Branch = branch,
                Cgpa = cgpa,
                BacklogCount = backlogs,
                GraduationYear = graduationYear
            };
            student.PasswordHash = _hasher.HashPassword(student, DefaultPassword);

            newUsers.Add(student);
        }

        if (newUsers.Count > 0)
        {
            Db.Users.AddRange(newUsers);
            await Db.SaveChangesAsync();
        }

        result.Created = newUsers.Count;
        return Ok(result);
    }
}
