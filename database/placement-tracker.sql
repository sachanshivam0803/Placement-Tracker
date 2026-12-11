-- Placement Tracker - database queries (PostgreSQL / Supabase)
-- Read-only queries, safe to run at any time.
--
-- How to use:
--   1. Open your Supabase project -> SQL Editor -> New query.
--   2. Paste one query (or the whole file) and press Run.
--
-- EF Core created the tables with quoted PascalCase names, so every table and
-- column below is written in double quotes. Without the quotes PostgreSQL
-- would fold the names to lowercase and the query would fail.
--
-- Do NOT edit data here. Use the API or the Angular app so the business rules
-- (eligibility, status transitions, notifications) still run.

-- All users (passwords are hashes and are intentionally not selected)
SELECT "Id", "FullName", "Email", "Role", "Branch", "Cgpa", "BacklogCount", "GraduationYear"
FROM "Users"
ORDER BY "Role", "FullName";

-- Openings with an application count
SELECT o."Id", o."CompanyName", o."JobTitle", o."Deadline", o."IsClosed", o."PostedOn",
       COUNT(a."Id") AS "ApplicationCount"
FROM "Openings" o
LEFT JOIN "JobApplications" a ON a."OpeningId" = o."Id"
GROUP BY o."Id", o."CompanyName", o."JobTitle", o."Deadline", o."IsClosed", o."PostedOn"
ORDER BY o."PostedOn" DESC;

-- Applications with student and opening names
SELECT a."Id", u."FullName" AS "Student", o."CompanyName", o."JobTitle", a."Status", a."AppliedOn"
FROM "JobApplications" a
JOIN "Users" u ON u."Id" = a."StudentId"
JOIN "Openings" o ON o."Id" = a."OpeningId"
ORDER BY a."AppliedOn" DESC;

-- Status history (the audit trail of the pipeline)
SELECT h."Id", h."JobApplicationId", u."FullName" AS "Student", h."Status", h."ChangedOn"
FROM "ApplicationStatusHistory" h
JOIN "JobApplications" a ON a."Id" = h."JobApplicationId"
JOIN "Users" u ON u."Id" = a."StudentId"
ORDER BY h."ChangedOn" DESC;

-- Interview rounds
SELECT i."Id", i."JobApplicationId", u."FullName" AS "Student",
       i."RoundName", i."ScheduledAt", i."Mode", i."VenueOrLink"
FROM "InterviewRounds" i
JOIN "JobApplications" a ON a."Id" = i."JobApplicationId"
JOIN "Users" u ON u."Id" = a."StudentId"
ORDER BY i."ScheduledAt" DESC;

-- Offers
SELECT f."Id", u."FullName" AS "Student", o."CompanyName", f."Role", f."Package",
       f."Status", f."ResponseDeadline", f."RespondedOn"
FROM "Offers" f
JOIN "JobApplications" a ON a."Id" = f."JobApplicationId"
JOIN "Users" u ON u."Id" = a."StudentId"
JOIN "Openings" o ON o."Id" = a."OpeningId"
ORDER BY f."CreatedOn" DESC;

-- Notifications and announcements
SELECT "Id", "UserId", "Message", "Link", "IsRead", "CreatedOn"
FROM "Notifications"
ORDER BY "CreatedOn" DESC;

SELECT "Id", "Title", "Priority", "TargetBranch", "TargetBatch", "ExpiresOn", "CreatedOn"
FROM "Announcements"
ORDER BY "CreatedOn" DESC;

-- Applied EF Core migration(s)
SELECT "MigrationId", "ProductVersion" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";
