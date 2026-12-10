using System.Net;
using System.Net.Http.Json;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Tests.Infrastructure;

namespace PlacementTracker.Api.Tests;

// Authentication: login, register and the JWT identity header.
public class AuthTests : ApiTestBase
{
    [Fact]
    public async Task Login_WithValidAdminCredentials_ReturnsAdminRole()
    {
        var auth = await LoginAsAdminAsync();

        Assert.Equal(AdminEmail, auth.Email);
        Assert.Equal("Admin", auth.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_IsRejected()
    {
        var response = await PostLoginAsync(AdminEmail, "not-the-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_IsRejected()
    {
        var response = await PostLoginAsync("nobody@example.com", "Student@123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_CreatesAStudentAccount()
    {
        var auth = await RegisterStudentAsync("first.student@example.com");

        Assert.Equal("Student", auth.Role);
        Assert.Equal("first.student@example.com", auth.Email);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));
        Assert.True(auth.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_IsRejected()
    {
        await RegisterStudentAsync("duplicate@example.com");

        var response = await PostRegisterAsync("duplicate@example.com");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithoutAToken_IsUnauthorized()
    {
        ClearAuth();

        var response = await Client.GetAsync("/api/applications/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OldImpersonationHeader_IsIgnored()
    {
        // The old, insecure API trusted "X-User-Id: 1" and let anyone be the admin.
        ClearAuth();
        Client.DefaultRequestHeaders.Add("X-User-Id", "1");

        var response = await Client.GetAsync("/api/admin/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TamperedToken_IsRejected()
    {
        var admin = await LoginAsAdminAsync();
        UseToken(admin.Token + "tampered");

        var response = await Client.GetAsync("/api/admin/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithUnknownUser_IsUnauthorized()
    {
        UseUser(9999);

        var response = await Client.GetAsync("/api/applications/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublicOpeningList_NowRequiresAToken()
    {
        // GET /api/openings has no manual auth check, so this proves the
        // [Authorize] attribute on the base controller is really applied.
        ClearAuth();

        var response = await Client.GetAsync("/api/openings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotUseAnAdminEndpoint()
    {
        var student = await RegisterStudentAsync("student.role@example.com");
        UseUser(student.Id);

        var response = await Client.GetAsync("/api/openings/1/applications");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task EmailComparison_IsCaseInsensitive()
    {
        await RegisterStudentAsync("mixed.case@example.com");

        var response = await PostLoginAsync("MIXED.CASE@example.com", "Student@123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegisterRequestWithShortPassword_IsRejected()
    {
        ClearAuth();

        var response = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            FullName = "Short Password",
            Email = "short.password@example.com",
            Password = "123",
            Branch = "CSE",
            Cgpa = 8m,
            BacklogCount = 0,
            GraduationYear = 2027
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
