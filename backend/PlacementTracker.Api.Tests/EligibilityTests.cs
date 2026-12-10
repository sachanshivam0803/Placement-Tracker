using System.Net;
using System.Net.Http.Json;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Tests.Infrastructure;

namespace PlacementTracker.Api.Tests;

// The five eligibility rules and the rule that blocks ineligible applications.
public class EligibilityTests : ApiTestBase
{
    [Fact]
    public async Task EligibleStudent_HasNoReasons()
    {
        var opening = await CreateOpeningAsync("Eligible Co");
        var student = await RegisterStudentAsync("eligible@example.com");

        var result = await GetEligibilityAsync(student.Id, opening.Id);

        Assert.True(result.Eligible);
        Assert.Empty(result.Reasons);
    }

    [Fact]
    public async Task EveryFailedRule_IsReportedTogether()
    {
        var opening = await CreateOpeningAsync(
            "Strict Co",
            eligibleBranch: "CSE",
            minCgpa: 7m,
            maxBacklogs: 0,
            graduationYear: 2027,
            deadline: DateTime.UtcNow.AddDays(-1));

        var student = await RegisterStudentAsync(
            "ineligible@example.com",
            branch: "ECE",
            cgpa: 5.5m,
            backlogCount: 2,
            graduationYear: 2026);

        var result = await GetEligibilityAsync(student.Id, opening.Id);

        Assert.False(result.Eligible);

        // Branch, CGPA, backlogs, graduation year and deadline all fail.
        Assert.Equal(5, result.Reasons.Count);
    }

    [Fact]
    public async Task IneligibleStudent_CannotApply()
    {
        var opening = await CreateOpeningAsync("No Entry Co", eligibleBranch: "CSE");
        var student = await RegisterStudentAsync("blocked@example.com", branch: "ECE");

        var response = await ApplyAsync(student.Id, opening.Id);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await ReadErrorAsync(response);
        Assert.NotNull(error);
        Assert.Equal("You are not eligible for this opening.", error!.Message);
        Assert.NotEmpty(error.Reasons!);
    }

    [Fact]
    public async Task AnyoneBranchOpening_AcceptsEveryBranch()
    {
        var opening = await CreateOpeningAsync("Open To All Co", eligibleBranch: "Any");
        var student = await RegisterStudentAsync("any.branch@example.com", branch: "Mechanical");

        var result = await GetEligibilityAsync(student.Id, opening.Id);

        Assert.True(result.Eligible);
    }

    [Fact]
    public async Task ClosedOpening_ReportsClosedReason()
    {
        var opening = await CreateOpeningAsync("Closed Co");
        var student = await RegisterStudentAsync("closed.opening@example.com");

        // The admin closes the opening early.
        await LoginAsAdminAsync();
        var update = new PlacementTracker.Api.Dtos.UpdateOpeningRequest
        {
            CompanyName = opening.CompanyName,
            JobTitle = opening.JobTitle,
            Description = opening.Description,
            EligibleBranch = opening.EligibleBranch,
            MinCgpa = opening.MinCgpa,
            MaxBacklogs = opening.MaxBacklogs,
            GraduationYear = opening.GraduationYear,
            Deadline = opening.Deadline,
            IsClosed = true
        };
        var closeResponse = await Client.PutAsJsonAsync($"/api/openings/{opening.Id}", update, Json);
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);

        var result = await GetEligibilityAsync(student.Id, opening.Id);

        Assert.False(result.Eligible);
        Assert.Contains(result.Reasons, reason => reason.Contains("closed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task EligibleStudent_CanApply_AndTimelineStartsAtApplied()
    {
        var opening = await CreateOpeningAsync("Good Fit Co");
        var student = await RegisterStudentAsync("applicant@example.com");

        var application = await ApplySuccessfullyAsync(student.Id, opening.Id);

        Assert.Equal(ApplicationStatus.Applied, application.Status);

        var mine = await GetMyApplicationsAsync(student.Id);
        var saved = Assert.Single(mine);
        var firstStep = Assert.Single(saved.Timeline);
        Assert.Equal(ApplicationStatus.Applied, firstStep.Status);
    }

    [Fact]
    public async Task Student_CannotApplyToTheSameOpeningTwice()
    {
        var opening = await CreateOpeningAsync("One Shot Co");
        var student = await RegisterStudentAsync("once@example.com");
        await ApplySuccessfullyAsync(student.Id, opening.Id);

        var second = await ApplyAsync(student.Id, opening.Id);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotApply()
    {
        var opening = await CreateOpeningAsync("Admin Apply Co");
        var admin = await LoginAsAdminAsync();

        var response = await ApplyAsync(admin.Id, opening.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
