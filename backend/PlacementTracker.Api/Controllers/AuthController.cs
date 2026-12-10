using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Data;
using PlacementTracker.Api.Dtos;
using PlacementTracker.Api.Models;
using PlacementTracker.Api.Services;
using System.Security.Cryptography;
using System.Text;

namespace PlacementTracker.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly JwtTokenService _tokens;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        AppDbContext db,
        IPasswordHasher<User> hasher,
        JwtTokenService tokens,
        IWebHostEnvironment environment)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _environment = environment;
    }

    // POST /api/auth/register  -> creates a Student account
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            return BadRequest(new { message = "This email is already registered." });
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Role = UserRole.Student,
            Branch = request.Branch,
            Cgpa = request.Cgpa,
            BacklogCount = request.BacklogCount,
            GraduationYear = request.GraduationYear
        };

        // Never store the real password, only its hash
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(ToResponse(user));
    }

    // POST /api/auth/login -> checks password, returns the user's details and a JWT
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        return Ok(ToResponse(user));
    }

    // POST /api/auth/forgot-password -> create a one-time reset token
    [HttpPost("forgot-password")]
    public async Task<ActionResult<ForgotPasswordResponse>> ForgotPassword(ForgotPasswordRequest request)
    {
        var email = request.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Always return the same message, so the API cannot be used to discover accounts
        var response = new ForgotPasswordResponse
        {
            Message = "If an account exists for that email, a reset link has been created."
        };

        if (user is null)
        {
            return Ok(response);
        }

        // A new request replaces any old unused tokens
        var oldTokens = await _db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAt == null)
            .ToListAsync();
        _db.PasswordResetTokens.RemoveRange(oldTokens);

        var token = CreateResetToken();

        _db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashToken(token),
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        });

        await _db.SaveChangesAsync();

        // The demo has no email server, so Development returns the token to the app
        if (_environment.IsDevelopment())
        {
            response.ResetToken = token;
        }

        return Ok(response);
    }

    // POST /api/auth/reset-password -> set a new password using a valid token
    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordRequest request)
    {
        if (request.NewPassword.Length < 6)
        {
            return BadRequest(new { message = "Password must be at least 6 characters." });
        }

        var hash = HashToken(request.Token.Trim());

        var record = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (record is null || record.User is null ||
            record.UsedAt != null || record.ExpiresAt <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "This reset link is invalid or has expired." });
        }

        record.User.PasswordHash = _hasher.HashPassword(record.User, request.NewPassword);
        record.UsedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new { message = "Password updated. You can log in now." });
    }

    private static string CreateResetToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

    private AuthResponse ToResponse(User user)
    {
        var (token, expiresAt) = _tokens.CreateToken(user);

        return new AuthResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString(),
            Token = token,
            ExpiresAt = expiresAt
        };
    }
}
