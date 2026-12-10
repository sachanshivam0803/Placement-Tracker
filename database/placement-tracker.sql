-- Placement Tracker - database queries
-- Read-only queries, safe to run at any time.
--
-- How to use:
--   1. Open the SQL Server panel in VS Code (database icon in the sidebar).
--   2. Expand "Placement Tracker (LocalDB)" and click Connect if asked.
--   3. Open this file, highlight a query and press Ctrl+Shift+E.
--
-- The connection already selects the PlacementTrackerDb database.

USE [PlacementTrackerDb];
GO

-- All users (passwords are hashes and are intentionally not selected)
SELECT Id, FullName, Email, Role, Branch, Cgpa, BacklogCount, GraduationYear
FROM Users
ORDER BY Role, FullName;
GO

-- Openings with an application count
SELECT o.Id, o.CompanyName, o.JobTitle, o.Deadline, o.IsClosed, o.PostedOn,
       COUNT(a.Id) AS ApplicationCount
FROM Openings o
LEFT JOIN JobApplications a ON a.OpeningId = o.Id
GROUP BY o.Id, o.CompanyName, o.JobTitle, o.Deadline, o.IsClosed, o.PostedOn
ORDER BY o.PostedOn DESC;
GO

-- Applications with student and opening names
SELECT a.Id, u.FullName AS Student, o.CompanyName, o.JobTitle, a.Status, a.AppliedOn
FROM JobApplications a
JOIN Users u ON u.Id = a.StudentId
JOIN Openings o ON o.Id = a.OpeningId
ORDER BY a.AppliedOn DESC;
GO

-- Status history (the audit trail of the pipeline)
SELECT h.Id, h.JobApplicationId, u.FullName AS Student, h.Status, h.ChangedOn
FROM ApplicationStatusHistory h
JOIN JobApplications a ON a.Id = h.JobApplicationId
JOIN Users u ON u.Id = a.StudentId
ORDER BY h.ChangedOn DESC;
GO

-- Interview rounds
SELECT i.Id, i.JobApplicationId, u.FullName AS Student,
       i.RoundName, i.ScheduledAt, i.Mode, i.VenueOrLink
FROM InterviewRounds i
JOIN JobApplications a ON a.Id = i.JobApplicationId
JOIN Users u ON u.Id = a.StudentId
ORDER BY i.ScheduledAt DESC;
GO

-- Offers
SELECT f.Id, u.FullName AS Student, o.CompanyName, f.Role, f.Package,
       f.Status, f.ResponseDeadline, f.RespondedOn
FROM Offers f
JOIN JobApplications a ON a.Id = f.JobApplicationId
JOIN Users u ON u.Id = a.StudentId
JOIN Openings o ON o.Id = a.OpeningId
ORDER BY f.CreatedOn DESC;
GO

-- Notifications and announcements
SELECT Id, UserId, Message, Link, IsRead, CreatedOn
FROM Notifications
ORDER BY CreatedOn DESC;
GO

SELECT Id, Title, Priority, TargetBranch, TargetBatch, ExpiresOn, CreatedOn
FROM Announcements
ORDER BY CreatedOn DESC;
GO

-- Applied EF Core migrations
SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId;
GO
