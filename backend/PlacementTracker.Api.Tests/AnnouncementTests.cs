using System.Net;
using System.Net.Http.Json;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Tests.Infrastructure;

namespace PlacementTracker.Api.Tests;

// Admin announcements with branch/batch targeting and expiry.
public class AnnouncementTests : ApiTestBase
{
    [Fact]
    public async Task Admin_CanCreateAndListAnnouncements()
    {
        var announcement = await CreateAnnouncementAsync("Placement drive on Monday");

        var admin = await LoginAsAdminAsync();
        var all = await GetAnnouncementsAsync(admin.Id);

        Assert.Contains(all, a => a.Id == announcement.Id);
    }

    [Fact]
    public async Task Student_SeesOnlyAnnouncementsTargetedAtThem()
    {
        var cseOnly = await CreateAnnouncementAsync("CSE only", targetBranch: "CSE");
        var eceOnly = await CreateAnnouncementAsync("ECE only", targetBranch: "ECE");
        var batch2026 = await CreateAnnouncementAsync("2026 batch only", targetBatch: 2026);
        var everyone = await CreateAnnouncementAsync("Everyone");

        var student = await RegisterStudentAsync(
            "announcement.feed@example.com",
            branch: "CSE",
            graduationYear: 2027);

        var feed = await GetAnnouncementsAsync(student.Id);
        var titles = feed.Select(a => a.Title).ToList();

        Assert.Contains("CSE only", titles);
        Assert.Contains("Everyone", titles);
        Assert.DoesNotContain("ECE only", titles);
        Assert.DoesNotContain("2026 batch only", titles);
        Assert.DoesNotContain(feed, a => a.Id == eceOnly.Id || a.Id == batch2026.Id);
        Assert.Contains(feed, a => a.Id == cseOnly.Id || a.Id == everyone.Id);
    }

    [Fact]
    public async Task ExpiredAnnouncement_IsHiddenFromStudents_ButVisibleToAdmin()
    {
        var expired = await CreateAnnouncementAsync(
            "Expired notice",
            expiresOn: DateTime.UtcNow.AddDays(-1));
        var active = await CreateAnnouncementAsync("Active notice");

        var student = await RegisterStudentAsync("expiry.feed@example.com");
        var feed = await GetAnnouncementsAsync(student.Id);

        Assert.DoesNotContain(feed, a => a.Id == expired.Id);
        Assert.Contains(feed, a => a.Id == active.Id);

        var admin = await LoginAsAdminAsync();
        var all = await GetAnnouncementsAsync(admin.Id);

        Assert.Contains(all, a => a.Id == expired.Id && a.IsExpired);
    }

    [Fact]
    public async Task Student_CannotCreateAnnouncements()
    {
        var student = await RegisterStudentAsync("no.announcements@example.com");
        UseUser(student.Id);

        var response = await Client.PostAsJsonAsync("/api/announcements", new SaveAnnouncementRequest
        {
            Title = "Not allowed",
            Body = "Students cannot post notices.",
            Priority = PlacementTracker.Api.Models.AnnouncementPriority.Normal
        }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AnnouncementWithoutTitle_IsRejected()
    {
        await LoginAsAdminAsync();

        var response = await Client.PostAsJsonAsync("/api/announcements", new SaveAnnouncementRequest
        {
            Title = "   ",
            Body = "Body is present but title is blank."
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnnouncementWithoutBody_IsRejected()
    {
        await LoginAsAdminAsync();

        var response = await Client.PostAsJsonAsync("/api/announcements", new SaveAnnouncementRequest
        {
            Title = "A title",
            Body = "   "
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDeleteAnAnnouncement()
    {
        var announcement = await CreateAnnouncementAsync("Temporary notice");
        await LoginAsAdminAsync();

        var response = await Client.DeleteAsync($"/api/announcements/{announcement.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var all = await GetAnnouncementsAsync((await LoginAsAdminAsync()).Id);
        Assert.DoesNotContain(all, a => a.Id == announcement.Id);
    }

    [Fact]
    public async Task Admin_CanUpdateAnAnnouncement()
    {
        var announcement = await CreateAnnouncementAsync("Original title");

        await LoginAsAdminAsync();
        var response = await Client.PutAsJsonAsync($"/api/announcements/{announcement.Id}", new SaveAnnouncementRequest
        {
            Title = "Updated title",
            Body = "Updated body text.",
            Priority = PlacementTracker.Api.Models.AnnouncementPriority.High,
            TargetBranch = "CSE",
            TargetBatch = 2027
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<AnnouncementResponse>(Json);
        Assert.NotNull(updated);
        Assert.Equal("Updated title", updated!.Title);
        Assert.Equal("CSE", updated.TargetBranch);
        Assert.Equal(2027, updated.TargetBatch);
    }

    [Fact]
    public async Task Student_CannotUpdateAnnouncements()
    {
        var announcement = await CreateAnnouncementAsync("Read only notice");
        var student = await RegisterStudentAsync("update.blocked@example.com");
        UseUser(student.Id);

        var response = await Client.PutAsJsonAsync($"/api/announcements/{announcement.Id}", new SaveAnnouncementRequest
        {
            Title = "Hijacked",
            Body = "Students cannot edit notices."
        }, Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotDeleteAnnouncements()
    {
        var announcement = await CreateAnnouncementAsync("Protected notice");
        var student = await RegisterStudentAsync("delete.blocked@example.com");
        UseUser(student.Id);

        var response = await Client.DeleteAsync($"/api/announcements/{announcement.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
