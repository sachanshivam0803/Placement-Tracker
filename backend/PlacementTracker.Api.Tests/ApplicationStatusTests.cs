using System.Net;
using System.Net.Http.Json;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Tests.Infrastructure;

namespace PlacementTracker.Api.Tests;

// The applied -> shortlisted -> interview -> selected/rejected pipeline.
public class ApplicationStatusTests : ApiTestBase
{
    private async Task<(int StudentId, int ApplicationId)> CreateApplicationAsync(string email)
    {
        var opening = await CreateOpeningAsync($"Company for {email}");
        var student = await RegisterStudentAsync(email);
        var application = await ApplySuccessfullyAsync(student.Id, opening.Id);
        return (student.Id, application.Id);
    }

    [Fact]
    public async Task Applied_To_Shortlisted_IsAllowed_AndRecordedInTimeline()
    {
        var (studentId, applicationId) = await CreateApplicationAsync("shortlist@example.com");

        await SetStatusAsync(applicationId, ApplicationStatus.Shortlisted);

        var mine = await GetMyApplicationsAsync(studentId);
        var saved = Assert.Single(mine);
        Assert.Equal(ApplicationStatus.Shortlisted, saved.Status);
        Assert.Equal(2, saved.Timeline.Count);
        Assert.Equal(ApplicationStatus.Shortlisted, saved.Timeline[1].Status);
    }

    [Fact]
    public async Task FullPipeline_Applied_Shortlisted_Interview_Selected_IsAllowed()
    {
        var (studentId, applicationId) = await CreateApplicationAsync("pipeline@example.com");

        await SetStatusAsync(applicationId, ApplicationStatus.Shortlisted);
        await SetStatusAsync(applicationId, ApplicationStatus.Interview);
        await SetStatusAsync(applicationId, ApplicationStatus.Selected);

        var mine = await GetMyApplicationsAsync(studentId);
        Assert.Equal(ApplicationStatus.Selected, Assert.Single(mine).Status);
    }

    [Fact]
    public async Task FinalState_CannotMoveBackwards()
    {
        var (_, applicationId) = await CreateApplicationAsync("final.state@example.com");
        await SetStatusAsync(applicationId, ApplicationStatus.Selected);

        var response = await PutStatusAsync(applicationId, ApplicationStatus.Shortlisted);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Contains("Cannot change status", error!.Message);
    }

    [Fact]
    public async Task Rejected_To_Interview_IsRejected()
    {
        var (_, applicationId) = await CreateApplicationAsync("rejected.final@example.com");
        await SetStatusAsync(applicationId, ApplicationStatus.Rejected);

        var response = await PutStatusAsync(applicationId, ApplicationStatus.Interview);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SameStatus_IsAnIdempotentSuccess()
    {
        var (_, applicationId) = await CreateApplicationAsync("same.status@example.com");

        var response = await PutStatusAsync(applicationId, ApplicationStatus.Applied);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotChangeTheirOwnStatus()
    {
        var (studentId, applicationId) = await CreateApplicationAsync("self.status@example.com");
        UseUser(studentId);

        var response = await Client.PutAsJsonAsync(
            $"/api/applications/{applicationId}/status",
            new UpdateStatusRequest { Status = ApplicationStatus.Selected },
            Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task BulkUpdate_MovesEverySelectedApplication()
    {
        var first = await CreateApplicationAsync("bulk.one@example.com");
        var second = await CreateApplicationAsync("bulk.two@example.com");

        var response = await BulkStatusAsync(
            new[] { first.ApplicationId, second.ApplicationId },
            ApplicationStatus.Shortlisted);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var firstApplications = await GetMyApplicationsAsync(first.StudentId);
        var secondApplications = await GetMyApplicationsAsync(second.StudentId);
        Assert.Equal(ApplicationStatus.Shortlisted, Assert.Single(firstApplications).Status);
        Assert.Equal(ApplicationStatus.Shortlisted, Assert.Single(secondApplications).Status);
    }

    [Fact]
    public async Task BulkUpdate_IsAllOrNothing_WhenOneMoveIsInvalid()
    {
        var first = await CreateApplicationAsync("atomic.one@example.com");
        var second = await CreateApplicationAsync("atomic.two@example.com");

        // Put the second application in a final state.
        await SetStatusAsync(second.ApplicationId, ApplicationStatus.Selected);

        var response = await BulkStatusAsync(
            new[] { first.ApplicationId, second.ApplicationId },
            ApplicationStatus.Shortlisted);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // The first application must still be Applied - no half-applied batch.
        var firstApplications = await GetMyApplicationsAsync(first.StudentId);
        Assert.Equal(ApplicationStatus.Applied, Assert.Single(firstApplications).Status);
    }

    [Fact]
    public async Task BulkUpdate_WithNoApplications_IsRejected()
    {
        var response = await BulkStatusAsync(Array.Empty<int>(), ApplicationStatus.Shortlisted);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Student_CanWithdrawOnlyWhileApplied()
    {
        var (studentId, applicationId) = await CreateApplicationAsync("withdraw@example.com");
        UseUser(studentId);

        var response = await Client.DeleteAsync($"/api/applications/{applicationId}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var mine = await GetMyApplicationsAsync(studentId);
        Assert.Empty(mine);
    }

    [Fact]
    public async Task Student_CannotWithdrawAfterShortlisting()
    {
        var (studentId, applicationId) = await CreateApplicationAsync("no.withdraw@example.com");
        await SetStatusAsync(applicationId, ApplicationStatus.Shortlisted);
        UseUser(studentId);

        var response = await Client.DeleteAsync($"/api/applications/{applicationId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
