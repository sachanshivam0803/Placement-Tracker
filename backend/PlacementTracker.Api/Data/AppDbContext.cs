using Microsoft.EntityFrameworkCore;
using PlacementTracker.Api.Models;

namespace PlacementTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Opening> Openings => Set<Opening>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<ApplicationStatusHistory> ApplicationStatusHistory => Set<ApplicationStatusHistory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<InterviewRound> InterviewRounds => Set<InterviewRound>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Announcement> Announcements => Set<Announcement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Store enums as readable text ("Student", "Applied") instead of numbers
        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasConversion<string>();

        modelBuilder.Entity<JobApplication>()
            .Property(a => a.Status)
            .HasConversion<string>();

        // Status history is also stored as readable text
        modelBuilder.Entity<ApplicationStatusHistory>()
            .Property(h => h.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Emails must be unique
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // CGPA is a decimal: give it a fixed precision (numeric(4,2) in PostgreSQL)
        modelBuilder.Entity<User>()
            .Property(u => u.Cgpa)
            .HasPrecision(4, 2);

        // Resume file paths are short enough for this length
        modelBuilder.Entity<User>()
            .Property(u => u.ResumePath)
            .HasMaxLength(300);

        modelBuilder.Entity<Opening>()
            .Property(o => o.MinCgpa)
            .HasPrecision(4, 2);

        // Opening document paths and names are short enough for these lengths
        modelBuilder.Entity<Opening>()
            .Property(o => o.DocumentPath)
            .HasMaxLength(300);

        modelBuilder.Entity<Opening>()
            .Property(o => o.DocumentFileName)
            .HasMaxLength(260);

        // A student can apply to the same opening only once
        modelBuilder.Entity<JobApplication>()
            .HasIndex(a => new { a.StudentId, a.OpeningId })
            .IsUnique();

        // Deleting an opening removes its applications
        modelBuilder.Entity<JobApplication>()
            .HasOne(a => a.Opening)
            .WithMany()
            .HasForeignKey(a => a.OpeningId)
            .OnDelete(DeleteBehavior.Cascade);

        // Deleting an application removes its timeline
        modelBuilder.Entity<ApplicationStatusHistory>()
            .HasOne(h => h.JobApplication)
            .WithMany(a => a.StatusHistory)
            .HasForeignKey(h => h.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Notification messages and their optional Angular links
        modelBuilder.Entity<Notification>()
            .Property(n => n.Message)
            .HasMaxLength(500);

        modelBuilder.Entity<Notification>()
            .Property(n => n.Link)
            .HasMaxLength(300);

        // The bell only ever asks for one user's unread messages
        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.UserId, n.IsRead });

        // Interview round text fields
        modelBuilder.Entity<InterviewRound>()
            .Property(i => i.RoundName)
            .HasMaxLength(100);

        modelBuilder.Entity<InterviewRound>()
            .Property(i => i.Mode)
            .HasMaxLength(20);

        modelBuilder.Entity<InterviewRound>()
            .Property(i => i.VenueOrLink)
            .HasMaxLength(300);

        modelBuilder.Entity<InterviewRound>()
            .Property(i => i.Notes)
            .HasMaxLength(500);

        // Deleting an application also deletes its interviews
        modelBuilder.Entity<InterviewRound>()
            .HasOne(i => i.JobApplication)
            .WithMany(a => a.Interviews)
            .HasForeignKey(i => i.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Password reset tokens are looked up by their hash
        modelBuilder.Entity<PasswordResetToken>()
            .Property(t => t.TokenHash)
            .HasMaxLength(64);

        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        modelBuilder.Entity<PasswordResetToken>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Offers are stored as readable text and use a fixed decimal precision
        modelBuilder.Entity<Offer>()
            .Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Offer>()
            .Property(o => o.Package)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Offer>()
            .Property(o => o.Role)
            .HasMaxLength(200);

        modelBuilder.Entity<Offer>()
            .Property(o => o.Location)
            .HasMaxLength(200);

        modelBuilder.Entity<Offer>()
            .Property(o => o.OfferLetterPath)
            .HasMaxLength(300);

        modelBuilder.Entity<Offer>()
            .Property(o => o.OfferLetterFileName)
            .HasMaxLength(260);

        // A selected application can have only one offer
        modelBuilder.Entity<Offer>()
            .HasIndex(o => o.JobApplicationId)
            .IsUnique();

        // Deleting an application also deletes its offer
        modelBuilder.Entity<Offer>()
            .HasOne(o => o.JobApplication)
            .WithOne(a => a.Offer)
            .HasForeignKey<Offer>(o => o.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Announcement text lengths and priority text
        modelBuilder.Entity<Announcement>()
            .Property(a => a.Title)
            .HasMaxLength(200);

        modelBuilder.Entity<Announcement>()
            .Property(a => a.Body)
            .HasMaxLength(2000);

        modelBuilder.Entity<Announcement>()
            .Property(a => a.Priority)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Announcement>()
            .Property(a => a.TargetBranch)
            .HasMaxLength(100);
    }
}
