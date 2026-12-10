using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Tests.Infrastructure;

// Shared setup and small helpers for calling the API like the Angular app does.
public abstract class ApiTestBase : IAsyncLifetime
{
    protected const string AdminEmail = "admin@placement.local";
    protected const string AdminPassword = "Admin@123";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private PlacementTrackerApiFactory _factory = null!;
    private readonly Dictionary<int, string> _tokens = new();
    protected HttpClient Client { get; private set; } = null!;

    public Task InitializeAsync()
    {
        _factory = new PlacementTrackerApiFactory();
        Client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    protected void ClearAuth()
    {
        Client.DefaultRequestHeaders.Authorization = null;
        Client.DefaultRequestHeaders.Remove("X-User-Id");
    }

    protected void UseToken(string token)
    {
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    // Uses the token saved when this user logged in or registered.
    // Unknown ids deliberately leave the client unauthenticated (401).
    protected void UseUser(int userId)
    {
        ClearAuth();

        if (_tokens.TryGetValue(userId, out var token))
        {
            UseToken(token);
        }
    }

    protected async Task<HttpResponseMessage> PostLoginAsync(string email, string password)
    {
        ClearAuth();
        return await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        }, Json);
    }

    protected async Task<HttpResponseMessage> PostRegisterAsync(string email)
    {
        ClearAuth();
        return await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            FullName = "Test Student",
            Email = email,
            Password = "Student@123",
            Branch = "CSE",
            Cgpa = 8.5m,
            BacklogCount = 0,
            GraduationYear = 2027
        }, Json);
    }

    protected async Task<AuthResponse> LoginAsAdminAsync()
    {
        var response = await PostLoginAsync(AdminEmail, AdminPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));

        _tokens[auth.Id] = auth.Token;
        UseToken(auth.Token);
        return auth;
    }

    protected async Task<AuthResponse> RegisterStudentAsync(
        string email,
        string branch = "CSE",
        decimal cgpa = 8.5m,
        int backlogCount = 0,
        int graduationYear = 2027)
    {
        ClearAuth();

        var response = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            FullName = "Test Student",
            Email = email,
            Password = "Student@123",
            Branch = branch,
            Cgpa = cgpa,
            BacklogCount = backlogCount,
            GraduationYear = graduationYear
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));

        _tokens[auth.Id] = auth.Token;
        UseToken(auth.Token);
        return auth;
    }

    protected async Task<OpeningResponse> CreateOpeningAsync(
        string companyName,
        string eligibleBranch = "CSE",
        decimal minCgpa = 7m,
        int maxBacklogs = 0,
        int graduationYear = 2027,
        DateTime? deadline = null)
    {
        await LoginAsAdminAsync();

        var response = await Client.PostAsJsonAsync("/api/openings", new CreateOpeningRequest
        {
            CompanyName = companyName,
            JobTitle = "Software Engineer Intern",
            Description = "Integration test opening",
            EligibleBranch = eligibleBranch,
            MinCgpa = minCgpa,
            MaxBacklogs = maxBacklogs,
            GraduationYear = graduationYear,
            Deadline = deadline ?? DateTime.UtcNow.AddDays(30)
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var opening = await response.Content.ReadFromJsonAsync<OpeningResponse>(Json);
        Assert.NotNull(opening);
        return opening!;
    }

    protected async Task<HttpResponseMessage> ApplyAsync(int studentId, int openingId)
    {
        UseUser(studentId);
        return await Client.PostAsync($"/api/openings/{openingId}/apply", null);
    }

    protected async Task<ApplicationResponse> ApplySuccessfullyAsync(int studentId, int openingId)
    {
        var response = await ApplyAsync(studentId, openingId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var application = await response.Content.ReadFromJsonAsync<ApplicationResponse>(Json);
        Assert.NotNull(application);
        return application!;
    }

    protected async Task<List<ApplicationResponse>> GetMyApplicationsAsync(int studentId)
    {
        UseUser(studentId);

        var response = await Client.GetAsync("/api/applications/mine");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var applications = await response.Content.ReadFromJsonAsync<List<ApplicationResponse>>(Json);
        Assert.NotNull(applications);
        return applications!;
    }

    protected async Task<EligibilityResponse> GetEligibilityAsync(int studentId, int openingId)
    {
        UseUser(studentId);

        var response = await Client.GetAsync($"/api/openings/{openingId}/eligibility");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var eligibility = await response.Content.ReadFromJsonAsync<EligibilityResponse>(Json);
        Assert.NotNull(eligibility);
        return eligibility!;
    }

    protected async Task SetStatusAsync(int applicationId, ApplicationStatus status)
    {
        var response = await PutStatusAsync(applicationId, status);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    protected async Task<HttpResponseMessage> PutStatusAsync(
        int applicationId,
        ApplicationStatus status)
    {
        await LoginAsAdminAsync();

        return await Client.PutAsJsonAsync(
            $"/api/applications/{applicationId}/status",
            new UpdateStatusRequest { Status = status },
            Json);
    }

    protected async Task<HttpResponseMessage> BulkStatusAsync(
        IEnumerable<int> applicationIds,
        ApplicationStatus status)
    {
        await LoginAsAdminAsync();

        return await Client.PutAsJsonAsync("/api/applications/bulk-status", new BulkStatusRequest
        {
            ApplicationIds = applicationIds.ToList(),
            Status = status
        }, Json);
    }

    protected async Task<HttpResponseMessage> PutOfferAsync(
        int applicationId,
        DateTime? responseDeadline = null)
    {
        await LoginAsAdminAsync();

        return await Client.PutAsJsonAsync($"/api/applications/{applicationId}/offer", new SaveOfferRequest
        {
            Package = 12.5m,
            Role = "Software Engineer",
            Location = "Bengaluru",
            JoiningDate = DateTime.UtcNow.AddMonths(6),
            ResponseDeadline = responseDeadline ?? DateTime.UtcNow.AddDays(7)
        }, Json);
    }

    protected async Task<OfferResponse> CreateOfferSuccessfullyAsync(
        int applicationId,
        DateTime? responseDeadline = null)
    {
        var response = await PutOfferAsync(applicationId, responseDeadline);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var offer = await response.Content.ReadFromJsonAsync<OfferResponse>(Json);
        Assert.NotNull(offer);
        return offer!;
    }

    protected async Task<HttpResponseMessage> RespondToOfferAsync(
        int studentId,
        int offerId,
        bool accept)
    {
        UseUser(studentId);

        var action = accept ? "accept" : "decline";
        return await Client.PostAsync($"/api/offers/{offerId}/{action}", null);
    }

    protected async Task<AnnouncementResponse> CreateAnnouncementAsync(
        string title,
        string? targetBranch = null,
        int? targetBatch = null,
        DateTime? expiresOn = null)
    {
        await LoginAsAdminAsync();

        var response = await Client.PostAsJsonAsync("/api/announcements", new SaveAnnouncementRequest
        {
            Title = title,
            Body = "Integration test announcement",
            Priority = AnnouncementPriority.High,
            TargetBranch = targetBranch,
            TargetBatch = targetBatch,
            ExpiresOn = expiresOn
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var announcement = await response.Content.ReadFromJsonAsync<AnnouncementResponse>(Json);
        Assert.NotNull(announcement);
        return announcement!;
    }

    protected async Task<List<AnnouncementResponse>> GetAnnouncementsAsync(int userId)
    {
        UseUser(userId);

        var response = await Client.GetAsync("/api/announcements");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var announcements = await response.Content.ReadFromJsonAsync<List<AnnouncementResponse>>(Json);
        Assert.NotNull(announcements);
        return announcements!;
    }

    protected static async Task<ApiError?> ReadErrorAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<ApiError>(Json);

    protected sealed class ApiError
    {
        public string? Message { get; set; }
        public List<string>? Reasons { get; set; }
    }
}
