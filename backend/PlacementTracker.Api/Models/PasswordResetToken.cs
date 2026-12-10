namespace PlacementTracker.Api.Models;

// A one-time token that lets a user set a new password.
// Only the hash of the token is stored, so a database leak cannot be used to reset accounts.
public class PasswordResetToken
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
