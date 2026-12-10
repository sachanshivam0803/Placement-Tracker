using System.Net;
using System.Net.Http.Json;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Tests.Infrastructure;

namespace PlacementTracker.Api.Tests;

// Offers may only exist for Selected applications, and only the student can answer.
public class OfferTests : ApiTestBase
{
    private async Task<(int StudentId, int ApplicationId)> CreateSelectedApplicationAsync(string email)
    {
        var opening = await CreateOpeningAsync($"Offer Company for {email}");
        var student = await RegisterStudentAsync(email);
        var application = await ApplySuccessfullyAsync(student.Id, opening.Id);
        await SetStatusAsync(application.Id, ApplicationStatus.Selected);
        return (student.Id, application.Id);
    }

    [Fact]
    public async Task Offer_CannotBeCreatedBeforeSelection()
    {
        var opening = await CreateOpeningAsync("Not Selected Co");
        var student = await RegisterStudentAsync("not.selected@example.com");
        var application = await ApplySuccessfullyAsync(student.Id, opening.Id);

        var response = await PutOfferAsync(application.Id);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Contains("Selected", error!.Message);
    }

    [Fact]
    public async Task SelectedApplication_CanReceiveAnOffer()
    {
        var (_, applicationId) = await CreateSelectedApplicationAsync("offer.received@example.com");

        var offer = await CreateOfferSuccessfullyAsync(applicationId);

        Assert.Equal(OfferStatus.Pending, offer.Status);
        Assert.Equal(12.5m, offer.Package);
        Assert.Equal("Software Engineer", offer.Role);
    }

    [Fact]
    public async Task Student_CanAcceptAPendingOffer()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("accept.offer@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);

        var response = await RespondToOfferAsync(studentId, offer.Id, accept: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<OfferResponse>(Json);
        Assert.NotNull(saved);
        Assert.Equal(OfferStatus.Accepted, saved!.Status);
        Assert.NotNull(saved.RespondedOn);
    }

    [Fact]
    public async Task Student_CanDeclineAPendingOffer()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("decline.offer@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);

        var response = await RespondToOfferAsync(studentId, offer.Id, accept: false);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<OfferResponse>(Json);
        Assert.Equal(OfferStatus.Declined, saved!.Status);
    }

    [Fact]
    public async Task Student_CannotRespondTwice()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("twice.offer@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);
        await RespondToOfferAsync(studentId, offer.Id, accept: true);

        var second = await RespondToOfferAsync(studentId, offer.Id, accept: false);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        var error = await ReadErrorAsync(second);
        Assert.Contains("already responded", error!.Message);
    }

    [Fact]
    public async Task ExpiredDeadline_BlocksResponse()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("expired.offer@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId, DateTime.UtcNow.AddDays(-1));

        var response = await RespondToOfferAsync(studentId, offer.Id, accept: true);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Contains("deadline", error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnotherStudent_CannotRespondToTheOffer()
    {
        var (_, applicationId) = await CreateSelectedApplicationAsync("offer.owner@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);
        var other = await RegisterStudentAsync("offer.stranger@example.com");

        var response = await RespondToOfferAsync(other.Id, offer.Id, accept: true);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotRespondToAnOffer()
    {
        var (_, applicationId) = await CreateSelectedApplicationAsync("admin.response@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);
        var admin = await LoginAsAdminAsync();

        var response = await RespondToOfferAsync(admin.Id, offer.Id, accept: true);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanEditAnOfferWhileItIsPending()
    {
        var (_, applicationId) = await CreateSelectedApplicationAsync("edit.offer@example.com");
        await CreateOfferSuccessfullyAsync(applicationId);

        var second = await PutOfferAsync(applicationId, DateTime.UtcNow.AddDays(10));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotEditAnOfferAfterTheStudentResponded()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("locked.offer@example.com");
        var offer = await CreateOfferSuccessfullyAsync(applicationId);
        await RespondToOfferAsync(studentId, offer.Id, accept: true);

        var response = await PutOfferAsync(applicationId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Contains("already responded", error!.Message);
    }

    [Fact]
    public async Task Student_SeesOnlyTheirOwnOffers()
    {
        var (studentId, applicationId) = await CreateSelectedApplicationAsync("my.offers@example.com");
        await CreateOfferSuccessfullyAsync(applicationId);
        await CreateSelectedApplicationAsync("other.offers@example.com");

        UseUser(studentId);
        var response = await Client.GetAsync("/api/offers/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var offers = await response.Content.ReadFromJsonAsync<List<OfferResponse>>(Json);
        Assert.NotNull(offers);
        Assert.Single(offers!);
    }
}
