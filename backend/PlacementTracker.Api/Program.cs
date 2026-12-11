using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Middleware;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Cloud hosts such as Render give the app a PORT to listen on.
// Locally the launch profile (5193) is used instead.
var port = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Register the database context (PostgreSQL, as hosted by Supabase).
// The connection string is never committed: use user-secrets locally and the
// ConnectionStrings__Default environment variable on Render.
var connectionString = builder.Configuration.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    if (builder.Environment.IsEnvironment("Testing"))
    {
        // The test factory replaces this registration with SQLite, so the value
        // only has to be syntactically valid.
        connectionString =
            "Host=localhost;Port=5432;Database=placement_tracker_tests;Username=postgres;Password=postgres";
    }
    else
    {
        throw new InvalidOperationException(
            "No database connection string. Set ConnectionStrings:Default in user-secrets " +
            "(dotnet user-secrets set \"ConnectionStrings:Default\" \"...\") or the " +
            "ConnectionStrings__Default environment variable. For Supabase, copy the " +
            "Session pooler string from Project -> Connect.");
    }
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Used to hash and verify passwords (built into ASP.NET Core)
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// JWT settings.
// The signing key is NOT stored in the repository.
//   Development: put it in user-secrets (dotnet user-secrets set "Jwt:Key" "<value>")
//   Deployment:  set the Jwt__Key environment variable
// If it is missing in development we generate a temporary key so the app still
// runs, but every API restart invalidates existing logins.
var jwtKey = builder.Configuration["Jwt:Key"];
var usingEphemeralJwtKey = false;

if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
    {
        jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        usingEphemeralJwtKey = true;
    }
    else
    {
        throw new InvalidOperationException(
            "Jwt:Key is required outside development. Set the Jwt__Key environment variable.");
    }
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "PlacementTracker";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "PlacementTrackerClient";
var jwtExpiryMinutes = builder.Configuration.GetValue<int?>("Jwt:ExpiryMinutes") ?? 480;
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddSingleton(
    new JwtTokenService(jwtKey, jwtIssuer, jwtAudience, jwtExpiryMinutes));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// Origins are configurable so the deployed frontend can be added without code changes.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins is null || allowedOrigins.Length == 0)
{
    allowedOrigins = new[] { "http://localhost:4200" };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Basic protection against password guessing on the login endpoint.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = builder.Environment.IsEnvironment("Testing") ? 1000 : 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Send/receive enums as text ("Applied") instead of numbers (0)
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false));
    });

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Lets you paste the login token into Swagger's "Authorize" button.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the token returned by POST /api/auth/login."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (usingEphemeralJwtKey && app.Environment.IsDevelopment())
{
    app.Logger.LogWarning(
        "Jwt:Key is not configured. Using a temporary development key, so logins " +
        "will be invalid after the API restarts. Set a stable key with: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<at-least-32-characters>\"");
}

// Create the default admin account the first time the API starts.
// The password is read from configuration so it can be changed in deployment.
var seedEmail = builder.Configuration["SeedAdmin:Email"] ?? "admin@placement.local";
var seedFullName = builder.Configuration["SeedAdmin:FullName"] ?? "Placement Officer";
// Required on a fresh database. Supply it through user-secrets (development)
// or the SeedAdmin__Password environment variable (deployment). DbSeeder
// stops the app with a clear message if no admin exists and this is empty.
var seedPassword = builder.Configuration["SeedAdmin:Password"];

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Apply pending migrations on startup. Tests use SQLite with EnsureCreated,
    // so this only runs for the real PostgreSQL database.
    if (db.Database.IsNpgsql())
    {
        await db.Database.MigrateAsync();
    }

    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    await DbSeeder.SeedAdminAsync(db, hasher, seedEmail, seedFullName, seedPassword);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Render terminates HTTPS at its proxy and forwards the original scheme,
// so the app itself does not need to redirect HTTP to HTTPS.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();

app.UseForwardedHeaders(forwardedHeaders);

app.UseMiddleware<ExceptionHandlingMiddleware>();

// In the Docker image the Angular build is copied into wwwroot. Locally there
// is no wwwroot, so the Angular dev server serves the UI instead.
var hasSpa = Directory.Exists(app.Environment.WebRootPath);

if (hasSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseRouting();

app.UseCors("Angular");

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

if (hasSpa)
{
    // Unknown page URLs (such as /student/applications after a refresh) return
    // index.html so Angular's client-side routing takes over.
    app.MapFallbackToFile("index.html");
}

app.Run();

// Top-level statements create an internal Program class.
// Integration tests use WebApplicationFactory<Program>, so it must be public.
public partial class Program { }
