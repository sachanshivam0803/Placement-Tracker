namespace PlacementTracker.Api.Models;

// Who is using the app
public enum UserRole
{
    Student,
    Admin
}

// The stages of an application
public enum ApplicationStatus
{
    Applied,
    Shortlisted,
    Interview,
    Selected,
    Rejected
}

// Where an offer stands: waiting for the student, or answered
public enum OfferStatus
{
    Pending,
    Accepted,
    Declined
}

// How loudly an announcement should be shown on the notice board
public enum AnnouncementPriority
{
    Normal,
    High
}
