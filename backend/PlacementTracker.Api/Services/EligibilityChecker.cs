using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Services;

// The standout feature: checks a student against an opening's 5 rules.
// Returns every failed rule, not just the first one.
public static class EligibilityChecker
{
    public static EligibilityResponse Check(Opening opening, User student)
    {
        var reasons = new List<string>();

        // 1. Branch ("Any" in the opening means no branch restriction)
        if (!string.Equals(opening.EligibleBranch, "Any", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(opening.EligibleBranch, student.Branch, StringComparison.OrdinalIgnoreCase))
        {
            reasons.Add($"This opening is for {opening.EligibleBranch} students. Your branch is {student.Branch ?? "not set"}.");
        }

        // 2. CGPA
        if (student.Cgpa is null)
        {
            reasons.Add("Your CGPA is missing from your profile.");
        }
        else if (student.Cgpa < opening.MinCgpa)
        {
            reasons.Add($"Minimum CGPA is {opening.MinCgpa:0.##}. Your CGPA is {student.Cgpa:0.##}.");
        }

        // 3. Backlogs
        if (student.BacklogCount is null)
        {
            reasons.Add("Your backlog count is missing from your profile.");
        }
        else if (student.BacklogCount > opening.MaxBacklogs)
        {
            reasons.Add($"At most {opening.MaxBacklogs} backlog(s) allowed. You have {student.BacklogCount}.");
        }

        // 4. Graduation year
        if (student.GraduationYear != opening.GraduationYear)
        {
            reasons.Add($"This opening is for the {opening.GraduationYear} graduating batch. Your graduation year is {student.GraduationYear?.ToString() ?? "not set"}.");
        }

        // 5. Deadline (or the admin closed the opening early)
        if (opening.IsClosed)
        {
            reasons.Add("This opening has been closed by the placement office.");
        }
        else if (DateTime.UtcNow > opening.Deadline)
        {
            reasons.Add($"The application deadline has passed ({opening.Deadline.ToLocalTime():dd MMM yyyy, h:mm tt}).");
        }

        return new EligibilityResponse
        {
            Eligible = reasons.Count == 0,
            Reasons = reasons
        };
    }
}
