using System.ComponentModel.DataAnnotations;

namespace PlacementTracker.Api.Dtos;

// What the Angular register form sends
public class RegisterRequest
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    // Student details, used later by the eligibility check
    [Required]
    public string Branch { get; set; } = string.Empty;

    [Required]
    public decimal Cgpa { get; set; }

    [Required]
    public int BacklogCount { get; set; }

    [Required]
    public int GraduationYear { get; set; }
}

// What the Angular login form sends
public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

// What the API sends back after register/login.
// The Angular app stores the token and sends it as "Authorization: Bearer ...".
public class AuthResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

// Student asks for a password reset link
public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

// The API always returns the same message.
// In Development it also returns the token so the demo works without an email server.
public class ForgotPasswordResponse
{
    public string Message { get; set; } = string.Empty;
    public string? ResetToken { get; set; }
}

// Student sends the token from the reset link plus a new password
public class ResetPasswordRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;
}
