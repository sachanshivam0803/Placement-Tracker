# Placement & Internship Tracker

[![CI](https://github.com/sachanshivam0803/Placement-Tracker/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/sachanshivam0803/Placement-Tracker/actions/workflows/ci.yml)

A full-stack placement portal built for a 15-hour hackathon.

Admins (placement officers) post internship and placement openings. Students apply, and each
student sees **exactly why they are or are not eligible** before applying. Applications move
through a tracked hiring pipeline, ending with an offer the student can accept or decline.

**Stack:** Angular 22 · ASP.NET Core 10 Web API · Entity Framework Core 10 · PostgreSQL (Supabase in deployment)

## Contents

- [Overview](#overview)
- [Repository](#repository)
- [Features](#features)
- [Tech stack](#tech-stack)
- [How the pieces fit together](#how-the-pieces-fit-together)
- [Getting started](#getting-started)
- [Login details](#login-details)
- [Pages and routes](#pages-and-routes)
- [How it works](#how-it-works)
- [API reference](#api-reference)
- [Configuration and file storage](#configuration-and-file-storage)
- [Project structure](#project-structure)
- [Troubleshooting](#troubleshooting)
- [Limitations and security notes](#limitations-and-security-notes)
- [Deploy to Render](#deploy-to-render)
- [Docker and DevOps](#docker-and-devops)

## Overview

The project has two roles:

| Role | What they do |
|---|---|
| **Student** | Create an account, check eligibility, apply to openings, track status and interviews, download offer letters, accept or decline offers, read notices, manage a profile and resume |
| **Admin (placement officer)** | Post and manage openings, review applicants, move them through the hiring pipeline, schedule interviews, send offers, post announcements, import students, and view analytics |

The core flow is:

```
Admin posts an opening
  -> Student checks eligibility
  -> Student applies
  -> Admin moves the application through the pipeline
  -> Admin sends an offer
  -> Student accepts or declines
  -> Analytics counts accepted offers as placements
```

## Repository

Source, commit history and CI runs: **[github.com/sachanshivam0803/Placement-Tracker](https://github.com/sachanshivam0803/Placement-Tracker)**

The `CI` workflow builds the API, runs the 53 integration tests and builds the Angular app on every
push to `main`. The badge at the top links to the latest run.

## Features

### Student features

- **Account and profile:** register, log in, and edit branch, CGPA, backlog count and graduation
  year. Updated values are used by the next eligibility check.
- **Openings list and details:** search by company/title, filter by branch, show only eligible
  openings, see a deadline countdown, and open a shareable details page with every rule.
- **Eligibility explanation:** a green "eligible" note or a red panel listing **every** failed
  rule, not just the first one.
- **Applications:** apply once per opening, see the full status timeline, withdraw while the
  application is still `Applied`, and view scheduled interview rounds.
- **Offers:** see offer package, role, location, joining date and deadline; download the offer
  letter PDF; accept or decline before the response deadline.
- **Notice board:** read active announcements for their branch and batch, with high-priority
  notices highlighted in a banner.
- **Notifications:** a header bell shows unread messages for new eligible openings, status
  changes, interviews, offers and announcements.
- **Resume:** upload or replace a PDF resume, which the admin can download from the applicant
  table.
- **Dashboard summary:** cards on the openings page show application counts, shortlisted and
  selected counts, remaining eligible openings, and the next deadline.

### Admin features

- **Opening management:** create, edit, close early, reopen and delete closed openings. Each
  opening stores branch, minimum CGPA, maximum backlogs, graduation batch and deadline.
- **Applicant review:** per-opening applicant table with student details, resume download,
  status timeline, interview rounds and offer status.
- **Status updates:** single or bulk moves through the pipeline. Bulk updates are all-or-nothing,
  and invalid transitions are rejected by the API.
- **CSV export:** download one opening's applicants as a CSV file.
- **Interview scheduling:** round name, date/time, Online or On-campus mode, venue/link and notes.
  Scheduling a round for an `Applied` or `Shortlisted` application moves it to `Interview`.
- **Offer management:** send an offer with package (LPA), role, location, joining date, response
  deadline and an optional PDF letter. The admin can edit it until the student responds.
- **Announcements:** post, edit and delete notices with Normal/High priority, optional target
  branch and batch, and an optional expiry date.
- **Analytics:** placement rate, hiring funnel, pending/accepted/declined offers, offers by
  branch and company, and weekly application volume.
- **Student import:** download a CSV template, upload filled rows, and review created rows plus
  every skipped row with the row number and reason.
- **Dashboard:** counts by status and a branch summary.

### Platform behavior

- **JWT authentication:** logging in returns a signed token, and the Angular app sends it as
  `Authorization: Bearer <token>`. The API validates the token and reads the user and role from
  its claims. Tokens expire after 8 hours.
- **Two roles side by side:** each tab stores its own session in `sessionStorage`, so an admin
  tab and a student tab can run independently.
- **Server-enforced rules:** eligibility, deadlines, status transitions and offer responses are
  validated in the API even if the UI is bypassed.
- **UTC storage:** deadlines, interview times, offer dates and announcements are stored as UTC
  and displayed in the browser's local timezone.
- **Forgot/reset password:** one-time reset tokens are valid for 30 minutes. In Development the
  API returns the token to the page instead of sending email.
- **Plain CSS UI:** no chart library and no CSS framework. Analytics uses CSS bars only.
- **Login rate limit:** the login endpoint accepts a limited number of attempts per minute and
  returns **429** when the limit is exceeded.
- **Safe uploads:** PDF uploads are checked for the `%PDF-` file signature, not only the extension.
- **Consistent errors:** an unhandled API exception is logged and returns a JSON 500 message
  instead of a stack trace.

## Tech stack

| Layer | Technology |
|---|---|
| Frontend | Angular 22.3 (standalone components, signals), TypeScript 6, plain CSS |
| Backend | ASP.NET Core 10 Web API, C# 14, Entity Framework Core 10.0.16 |
| Database | PostgreSQL (Supabase free tier); in-memory SQLite for the automated tests |
| Authentication | `PasswordHasher<User>` for passwords + JWT bearer tokens for requests |
| API docs | Swagger / OpenAPI (Development only) |
| Tooling | .NET 10 SDK 10.0.405 (LTS), Node.js and npm, EF Core CLI 10.0.16 (local tool) |

## How the pieces fit together

```
Angular app (http://localhost:4200)
        |
        |  HTTP + Authorization: Bearer <token>
        v
ASP.NET Core Web API (http://localhost:5193)
        |
        |  Entity Framework Core
        v
PostgreSQL (Supabase)  ->  database "postgres"
```

- The frontend is a separate Angular app and calls the API directly.
- `auth.interceptor.ts` adds the bearer token to API requests.
- `role.guard.ts` protects student and admin routes in the frontend; the API also checks roles.
- Uploaded files are stored on disk under `backend/PlacementTracker.Api/uploads/`.
- JSON enums are serialized as names (`"Selected"`, `"Accepted"`) rather than numbers.
- In production, **one Docker container** serves both the Angular files and the API from the same
  URL, so the frontend calls `/api` directly and no CORS rule is needed.

## Getting started

All commands below assume **Windows PowerShell** and the **project root** folder unless stated
otherwise.

### Prerequisites

- .NET 10 SDK (the repository pins `10.0.405` in `global.json` with `rollForward: latestFeature`)
- Node.js 22 LTS or newer and npm
- A PostgreSQL database. The no-install option is a free [Supabase](https://supabase.com) project;
  local PostgreSQL 17 works too
- EF Core CLI as a local tool (already listed in `.config/dotnet-tools.json`)

Check the SDK:

```powershell
dotnet --version
```

### 1. Connect to PostgreSQL

The tables are created automatically: on startup the API applies the EF Core migration
`20261211091018_InitialCreate`, which covers every table. You only need a connection string, set in
the next step.

For Supabase, open **Project → Connect → Session pooler** and copy the string. It looks like this:

```
postgresql://postgres.<project-ref>:[YOUR-PASSWORD]@aws-0-<region>.pooler.supabase.com:5432/postgres
```

The API needs Npgsql key/value form instead of the `postgresql://` URL:

```
Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<password>;SSL Mode=Require
```

Use port **5432** (session mode), not 6543 (transaction mode): startup migrations need a normal
session. The pooler host cannot be guessed from the region, and the user name is
`postgres.<project-ref>`; copy both from the dashboard.

Optional: apply the migration manually instead of waiting for startup:

```powershell
dotnet tool restore
dotnet ef database update --project backend/PlacementTracker.Api
```

### 2. Set the development secrets (one-time)

Three values are **not** stored in the repository: the database connection string, the JWT signing
key and the admin password. Keep them in user-secrets for development and in environment variables
(`ConnectionStrings__Default`, `Jwt__Key`, `SeedAdmin__Password`) for deployment.

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "<connection string>" --project backend/PlacementTracker.Api
dotnet user-secrets set "Jwt:Key" "<at-least-32-characters>" --project backend/PlacementTracker.Api
dotnet user-secrets set "SeedAdmin:Password" "your-admin-password" --project backend/PlacementTracker.Api
```

The password is required the first time the API starts on an empty database: without it, the API
stops with a message telling you to set `SeedAdmin:Password`. The connection string is required in
every environment. If the JWT key is missing in Development, the API generates a temporary one, so
logins stop working whenever the API restarts. Outside Development all three values are required.

### 3. Start the API

```powershell
dotnet run --project backend/PlacementTracker.Api --launch-profile http
```

- API: http://localhost:5193
- Swagger: http://localhost:5193/swagger

Use the `http` launch profile: it sets `ASPNETCORE_ENVIRONMENT=Development`, which enables
Swagger and the reset-token response.

### 4. Start the frontend

In a second terminal:

```powershell
cd frontend
npm install
npm start
```

Open http://localhost:4200.

CORS is allowed only for the origins in `Cors:AllowedOrigins` (by default `http://localhost:4200`).
If you use a different port, add it to `backend/PlacementTracker.Api/appsettings.json`.

**PowerShell tip:** if `npm` is blocked by the `npm.ps1` execution policy, use `npm.cmd start`
or `npm.cmd run build`.

### Run the automated tests

The backend has an xUnit integration test suite. It starts the real API with an in-memory
SQLite database, so it never touches your PostgreSQL data.

```powershell
dotnet test backend/PlacementTracker.Api.Tests/PlacementTracker.Api.Tests.csproj
```

The suite has 53 tests and covers authentication and roles, all five eligibility rules, allowed and
blocked status transitions, bulk updates, offers, announcements and withdrawal rules.

### First run checklist

1. API listening on port **5193**.
2. Frontend listening on port **4200**.
3. Log in as the admin; the openings page loads.
4. Register a student in a fresh tab; the student lands on the openings page.
5. Check that the header shows the role and the notification bell.

## Login details

| Role | Email | Password | Notes |
|---|---|---|---|
| Admin | `admin@placement.local` | `Admin@123` | Seeded on the first API start from `SeedAdmin:Password` |

The database starts with **only this admin account**. `Admin@123` is the password used in these
instructions; set your own with `SeedAdmin:Password` (environment variable `SeedAdmin__Password`).
The API will not create the first admin without a password. Student accounts, openings,
applications, offers and announcements are not seeded, so you can add your own from the app:

1. Log in as the admin and create an opening.
2. Register a student account in a fresh tab.
3. Apply, review applicants and continue the workflow with your own data.

### Two roles side by side

Each browser tab keeps its own login in `sessionStorage`:

1. Open http://localhost:4200 and log in as the admin.
2. Open a **new tab**, type the URL again (do not duplicate the tab), and log in as a student
   account you registered.
3. Closing a tab logs that tab out.

## Pages and routes

| Route | Page | Who |
|---|---|---|
| `/login` | Login | Anyone |
| `/register` | Student registration | Anyone |
| `/forgot-password` | Request a reset token | Anyone |
| `/reset-password` | Set a new password | Anyone |
| `/student` | Openings list + student summary | Student |
| `/student/openings/:id` | Opening details and Apply | Student |
| `/student/applications` | My applications, timeline, interviews, offer summary | Student |
| `/student/offers` | Accept/decline offers and download letters | Student |
| `/student/announcements` | Notice board | Student |
| `/student/profile` | Profile and resume | Student |
| `/admin` | Openings dashboard and management | Admin |
| `/admin/openings/:id/applicants` | Applicant table, status, interviews, offers | Admin |
| `/admin/analytics` | Placement analytics | Admin |
| `/admin/students` | Student list and CSV import | Admin |
| `/admin/announcements` | Announcement management | Admin |

Unknown routes redirect to `/login`.

## How it works

### Application status rules

```
Applied -> Shortlisted / Interview / Selected / Rejected
Shortlisted -> Interview / Selected / Rejected
Interview -> Selected / Rejected
Selected, Rejected -> final
```

- Every change is recorded in `ApplicationStatusHistory` and shown on the student timeline.
- Scheduling an interview for an `Applied` or `Shortlisted` application moves it to `Interview`.
- Invalid moves return HTTP 400. Bulk updates reject the whole batch if any selected application
  cannot make the requested move.
- A `Selected` application is the only one that can receive an offer.

### Eligibility rules

A student is eligible only when all five checks pass:

1. **Branch** matches the opening branch, or the opening uses `"Any"`.
2. **CGPA** is at least the opening minimum.
3. **Backlogs** are at most the opening maximum.
4. **Graduation year** equals the opening batch.
5. **Deadline** has not passed, and the opening has not been closed early.

`GET /api/openings/{id}/eligibility` returns the result and every failed reason. The apply
endpoint runs the same check, so bypassing the UI does not bypass the rules.

### Offers

- One offer per application, linked to a `Selected` application.
- Statuses: `Pending`, `Accepted`, `Declined`.
- The admin can create/edit the offer and attach a PDF until the student responds.
- The student can respond only while the offer is `Pending` and before `ResponseDeadline`.
- Accepted offers count toward **Placed students**, **Placement rate** and **Accepted offers**.
- Declined offers are recorded but do not count as placements.
- Creating an offer notifies the student; accepting or declining notifies every admin.
- Offer letters are stored under `uploads/offers/`.

### Announcements

- Fields: title, body, priority (`Normal`/`High`), optional target branch, optional target batch,
  optional expiry date.
- Students see only active notices that match their branch and graduation year.
- Admins see every notice, including expired ones.
- Posting a notice notifies every targeted student.
- A blank branch or `"Any"` targets every branch; an empty batch targets every year.

### Notifications

Notifications are created for:

- a new opening the student is eligible for,
- an application status change,
- a scheduled interview,
- a new offer,
- an offer accepted or declined (to admins),
- a new targeted announcement.

`GET /api/notifications` returns the latest 50. Notifications can be marked read one at a time or
all at once, and each message can link to the relevant page.

### Analytics definitions

| Metric | Meaning |
|---|---|
| Students | Total student accounts |
| Openings | Total openings, including closed ones |
| Applications | Total applications |
| Placed students | Distinct students with at least one **accepted** offer |
| Placement rate | `placed students / total students * 100`, rounded to one decimal |
| Pending/Accepted/Declined offers | Offer rows by status |
| Hiring funnel | Applications that **ever reached** Applied, Shortlisted, Interview or Selected |
| Offers by branch | All offers grouped by the student's branch |
| Offers by company | All offers grouped by company |
| Applications per week | Application counts for the last 8 weeks, weeks starting Monday (UTC) |

Placement rate uses accepted offers, while offers-by-branch and offers-by-company include every
offer regardless of response.

## API reference

### Authentication

Only the four auth endpoints are public. Every other endpoint requires an
`Authorization: Bearer <token>` header. Login and register return the token, its expiry time and the
user details.

| Method | Route | Who | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Anyone | Create a student account and return a token |
| POST | `/api/auth/login` | Anyone | Log in and return the user details plus a JWT |
| POST | `/api/auth/forgot-password` | Anyone | Create a one-time reset token (always returns 200) |
| POST | `/api/auth/reset-password` | Anyone | Set a new password with a valid token |

A missing, expired or tampered token returns **401**. Wrong role returns **403**. Too many login
attempts within a minute return **429**.

### Openings and documents

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/openings` | Anyone | List openings with applicant counts |
| GET | `/api/openings/{id}` | Anyone | One opening with applicant count |
| POST | `/api/openings` | Admin | Create an opening |
| PUT | `/api/openings/{id}` | Admin | Edit, close or reopen an opening |
| DELETE | `/api/openings/{id}` | Admin | Delete a closed opening |
| POST | `/api/openings/{id}/document` | Admin | Attach or replace the company PDF (max 5 MB) |
| GET | `/api/openings/{id}/document` | Logged-in user | Download the company PDF |
| GET | `/api/openings/{id}/eligibility` | Student | Check eligibility and reasons |
| POST | `/api/openings/{id}/apply` | Student | Apply (blocked when ineligible, closed or past deadline) |

### Applications and interviews

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/applications/mine` | Student | Own applications, timeline, interviews and offer |
| DELETE | `/api/applications/{id}` | Student | Withdraw an application still `Applied` |
| GET | `/api/openings/{id}/applications` | Admin | Applicants for one opening |
| GET | `/api/openings/{id}/applications/export` | Admin | Download applicants as CSV |
| PUT | `/api/applications/{id}/status` | Admin | Change one status |
| PUT | `/api/applications/bulk-status` | Admin | Change several statuses (all-or-nothing) |
| POST | `/api/applications/{id}/interviews` | Admin | Schedule an interview round |
| DELETE | `/api/interviews/{id}` | Admin | Remove an interview round |

### Offers

| Method | Route | Who | Purpose |
|---|---|---|---|
| PUT | `/api/applications/{applicationId}/offer` | Admin | Create or update the offer for a `Selected` application |
| POST | `/api/offers/{id}/letter` | Admin | Attach or replace the offer letter PDF (max 5 MB) |
| GET | `/api/offers/{id}/letter` | Admin or the owner | Download the offer letter |
| GET | `/api/offers/mine` | Student | Own offers |
| POST | `/api/offers/{id}/accept` | Student | Accept a pending offer before its deadline |
| POST | `/api/offers/{id}/decline` | Student | Decline a pending offer |

### Announcements

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/announcements` | Logged-in user | Admin: all notices; student: active notices for their branch/batch |
| POST | `/api/announcements` | Admin | Post a notice and notify targeted students |
| PUT | `/api/announcements/{id}` | Admin | Edit a notice |
| DELETE | `/api/announcements/{id}` | Admin | Delete a notice |

### Notifications

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/notifications` | Logged-in user | Latest 50 notifications |
| PUT | `/api/notifications/{id}/read` | Logged-in user | Mark one notification read |
| PUT | `/api/notifications/read-all` | Logged-in user | Mark every notification read |

### Profile, resumes and students

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/profile` | Student | Read own profile |
| PUT | `/api/profile` | Student | Update own profile |
| POST | `/api/profile/resume` | Student | Upload or replace a resume PDF (max 5 MB) |
| GET | `/api/profile/resume` | Student | Download own resume |
| GET | `/api/students/{studentId}/resume` | Admin or the owner | Download a student's resume |
| GET | `/api/admin/students` | Admin | List every student account |
| GET | `/api/admin/students/import-template` | Admin | Download the import CSV template |
| POST | `/api/admin/students/import` | Admin | Import students from a CSV file |

### Admin analytics and dashboard

| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/admin/analytics` | Admin | Placement rate, funnel, offers and weekly volume |
| GET | `/api/dashboard` | Admin | Counts by status and selected applications by branch |

### Example request

```powershell
# 1. Log in and copy the "token" value from the JSON response
curl.exe -s -X POST http://localhost:5193/api/auth/login `
  -H "Content-Type: application/json" `
  -d "{\"email\":\"admin@placement.local\",\"password\":\"Admin@123\"}"

# 2. Send that token on every later request
curl.exe -s http://localhost:5193/api/admin/students `
  -H "Authorization: Bearer <token>"
```

Swagger at http://localhost:5193/swagger lists every endpoint and its request schema. Use its
**Authorize** button to paste a token and call protected endpoints from the browser.

## Configuration and file storage

| Setting | Where | Notes |
|---|---|---|
| Database connection | user-secrets (dev) / `ConnectionStrings__Default` (deploy) | PostgreSQL; the committed default is empty |
| JWT signing key | user-secrets (dev) / `Jwt__Key` (deploy) | Never committed to the repository |
| JWT issuer, audience and expiry | `appsettings.json` | `Jwt` section, 8-hour tokens by default |
| CORS origins | `appsettings.json` | `Cors:AllowedOrigins` |
| Seed admin email and name | `appsettings.json` | `SeedAdmin` section |
| Seed admin password | user-secrets (dev) / `SeedAdmin__Password` (deploy) | Required on a fresh database; no built-in fallback |
| API port | `backend/PlacementTracker.Api/Properties/launchSettings.json` | `http` profile uses 5193 |
| Frontend port | `ng serve` / `npm start` | Defaults to 4200 |
| Uploads folder | `Storage:UploadsPath` (env `Storage__UploadsPath`) | Empty = `<content root>/uploads`; point at a mounted disk on Render |
| Container port | `PORT` environment variable | Set by Render; local launch profile uses 5193 |
| Reset token (Development) | `AuthController` + `ASPNETCORE_ENVIRONMENT` | Returned only in Development |

Uploads are written to disk, not to the database:

```
backend/PlacementTracker.Api/uploads/
  resumes/    student resumes
  openings/   company/opening PDFs
  offers/     offer letters
```

The whole `uploads/` folder is ignored by git. Resumes, opening documents and offer letters must be
`.pdf` files up to **5 MB**, and the API checks the `%PDF-` signature; there is no virus scan.

## Project structure

```
Placement Tracker/
  README.md
  MISSING_TASKS.md
  global.json
  Dockerfile                   Angular + API in one Render image
  render.yaml                  Render Blueprint (environment variables)
  .dockerignore
  .github/workflows/ci.yml     GitHub Actions build + tests
  .config/dotnet-tools.json
  backend/PlacementTracker.Api/
    Program.cs                 API setup, JWT, CORS, rate limit, admin seeding
    appsettings.json           JWT settings, CORS origins (connection string comes from secrets)
    Controllers/               Auth, openings, applications, interviews, offers,
                               announcements, notifications, analytics, students,
                               profile/resume, dashboard
    Data/                      AppDbContext, DbSeeder, DesignTimeDbContextFactory
    Dtos/                      Request and response shapes
    Middleware/                ExceptionHandlingMiddleware
    Migrations/                InitialCreate (PostgreSQL)
    Models/                    User, Opening, JobApplication, ApplicationStatusHistory,
                               InterviewRound, Offer, Announcement, Notification,
                               PasswordResetToken, enums
    Services/                  EligibilityChecker, NotificationWriter, OfferMapper,
                               JwtTokenService, PdfValidator, StoragePaths
    uploads/                   Local PDF storage (ignored by git)
  backend/PlacementTracker.Api.Tests/
    Infrastructure/            SQLite test host + shared API helpers
    AuthTests, EligibilityTests, ApplicationStatusTests, OfferTests, AnnouncementTests
  frontend/src/app/
    core/                      API URL, auth service, interceptor, guard, models, services
    pages/
      login, register, forgot-password, reset-password
      student/                 openings, opening details, applications, offers,
                               announcements, profile
      admin/                   openings dashboard, applicants, analytics, students,
                               announcements
  frontend/src/environments/   Development and production API URLs
```

## Troubleshooting

### `npm` cannot be loaded because running scripts is disabled

PowerShell is blocking `npm.ps1`. Use `npm.cmd` instead:

```powershell
npm.cmd install
npm.cmd start
```

### Port 4200 or 5193 is already in use

Stop the old process by port (Windows):

```powershell
Get-NetTCPConnection -LocalPort 5193 -State Listen |
  Select-Object -ExpandProperty OwningProcess -Unique |
  ForEach-Object { Stop-Process -Id $_ -Force }
```

Use the same command with `4200` for the frontend.

### The backend build cannot copy `PlacementTracker.Api.exe`

A running API is locking the file. Stop the API (or the process on port 5193) and build again.

### `dotnet ef` uses an old build

The EF CLI loads the compiled assembly. Build first, then update:

```powershell
dotnet build backend/PlacementTracker.Api
dotnet ef database update --project backend/PlacementTracker.Api
```

### The database connection fails

- **`password authentication failed`** — the password in `ConnectionStrings__Default` is wrong.
  Copy the string again from Supabase (Project → Connect). The shared pooler user name is
  `postgres.<project-ref>`, not plain `postgres`.
- **`Tenant or user not found`** — the host and user name belong to different projects. Copy the
  whole Session pooler string from the dashboard instead of typing it.
- **Timeout or `Connection refused`** — use the **Session pooler** host on port 5432. A direct
  connection (`db.<project-ref>.supabase.co`) is IPv6-only on the free plan.
- **Special characters in the password** — wrap the value in single quotes if it contains `;`, for
  example `Password='abc;def'`. Do not percent-encode it; that is only for `postgresql://` URLs.

### Requests return 401 or 403

- **401:** the token is missing, expired or invalid. Log in again.
- **403:** the logged-in user has the wrong role for that endpoint.
- **429:** too many login attempts; wait a minute and try again.
- If both tabs show the same user, open the second tab with a fresh URL instead of duplicating a
  tab, because `sessionStorage` can be copied by duplication.

### The browser blocks API calls (CORS)

Run the frontend on port **4200**, or add the new origin to `Cors:AllowedOrigins` in
`backend/PlacementTracker.Api/appsettings.json` (or the `Cors__AllowedOrigins__0` environment
variable).

### PDF upload is rejected

Only `.pdf` files up to **5 MB** are accepted, and the file must really start with `%PDF-`.
Renaming another file type to `.pdf` will not work.

## Limitations and security notes

- **Token key management.** The JWT signing key must be supplied through user-secrets or an
  environment variable. The development fallback generates a temporary key, so logins do not
  survive an API restart until you set a stable key.
- **Admin password is not hardcoded.** Supply `SeedAdmin:Password` through user-secrets or an
  environment variable. The `Admin@123` value in this guide is a local example, not a default.
- **Reset token exposure.** In Development the reset token is returned in the API response so the
  reset flow works without email. A real deployment must send it by email and never expose it.
- **File validation.** Uploads check the `%PDF-` signature and size; they are not virus-scanned.
  A production system should also store files outside the web root and serve them with signed URLs.
- **PostgreSQL is required.** The API uses Npgsql; there is no LocalDB fallback. Free Supabase
  projects pause after a week without activity, so open the dashboard to resume one before a demo.
- **Uploads are ephemeral on Render's free plan.** Files survive until the next deploy unless you
  attach a disk and set `Storage__UploadsPath`.
- **Small-scale analytics.** Analytics loads applications and offers into memory. This is fine
  for a hackathon dataset, not for large production volumes.
- **No pagination.** Lists return all relevant rows.
- **CI is green.** `.github/workflows/ci.yml` builds the backend, runs the 53 integration tests and
  builds the frontend on every push to `main`.

## Deploy to Render

The repository ships with **one Docker image** that builds the Angular app, publishes the API and
serves both from a single URL. Production therefore uses `/api` on the same origin, so there is no
CORS setup or second URL to configure. `render.yaml` describes the service for Render Blueprints.

### Before you deploy: a Supabase database

Render's own PostgreSQL service expires after a short free trial, so create a free
[Supabase](https://supabase.com) project first:

1. Sign in at https://supabase.com and choose **New project**.
2. Pick a name, a strong database password and the region closest to your Render region.
   Save the password; it is shown only once.
3. Wait until the project finishes provisioning (about two minutes).
4. Open **Project → Connect** and choose the **Session pooler** tab. Copy the string:

```
postgresql://postgres.<project-ref>:[YOUR-PASSWORD]@aws-0-<region>.pooler.supabase.com:5432/postgres
```

5. Convert it to the key/value form Npgsql expects, replacing the password placeholder:

```
Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<your-password>;SSL Mode=Require
```

Use port **5432** (session mode). Port 6543 is transaction mode and cannot run the startup
migration. Keep the string private: it contains the database password.

The tables are created automatically on the first API start. You do not need to run any SQL in
the Supabase dashboard.

Supabase free projects pause after about a week without activity. Open the dashboard and press
**Restore** before a demo, then wait for the project to resume.

### Deploy with the Blueprint

1. Push the project to GitHub.
2. In Render, choose **New → Blueprint**, pick the repository and apply it.
3. Render asks for two secret values:
   - `ConnectionStrings__Default` — the Supabase Session pooler string above.
   - `SeedAdmin__Password` — the first admin password (the e-mail is `admin@placement.local`).
4. Open the service URL when the deploy finishes. The first start applies the EF Core migration
   automatically (creating every table in Supabase) and then creates the admin account.

`render.yaml` also sets the admin e-mail/name and generates a `Jwt__Key` value. If you prefer to
create the service by hand instead of using the Blueprint, choose **New → Web Service**, select
**Docker** as the runtime, keep the free plan and add the same environment variables.

### Uploaded files

On the free plan the disk is ephemeral, so resumes, opening documents and offer letters are lost
when the service redeploys or restarts. To keep them:

1. Use a paid instance type.
2. Add a Render disk with mount path `/var/data` (1 GB is enough).
3. Add the environment variable `Storage__UploadsPath` = `/var/data/uploads`.

The API already reads `Storage__UploadsPath`, so no code change is needed.

### Free-plan behaviour

Render's free web services sleep after 15 minutes without traffic. The first request afterwards
can take up to a minute while the container starts. Open the URL a few minutes before a demo or
viva, or use a paid instance.

### Environment variables

| Variable | Required | Purpose |
|---|---|---|
| `ConnectionStrings__Default` | Yes | Supabase Session pooler connection string (PostgreSQL) |
| `Jwt__Key` | Yes | Signs login tokens; at least 32 characters (generated by the blueprint) |
| `SeedAdmin__Password` | Yes on first start | Password for the seeded admin |
| `SeedAdmin__Email` | No | Defaults to `admin@placement.local` |
| `SeedAdmin__FullName` | No | Defaults to `Placement Officer` |
| `Storage__UploadsPath` | No | Persistent folder for PDFs, e.g. `/var/data/uploads` |
| `Cors__AllowedOrigins__0` | No | Only needed if the frontend is hosted separately |
| `PORT` | Set by Render | The container listens on this port automatically |

### Run the production build locally

```powershell
cd frontend
npm.cmd ci
npm.cmd run build

dotnet publish backend/PlacementTracker.Api -c Release -o .publish
New-Item -ItemType Directory -Force .publish/wwwroot | Out-Null
Copy-Item -Recurse frontend/dist/frontend/browser/* .publish/wwwroot

$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:PORT = "5193"
$env:Jwt__Key = "<at-least-32-characters>"
$env:SeedAdmin__Password = "<your-admin-password>"
$env:ConnectionStrings__Default = "<Supabase Session pooler connection string>"
dotnet .publish/PlacementTracker.Api.dll
```

Open http://localhost:5193. This is the same layout the Docker image produces.

## Docker and DevOps

Docker is optional for local development: `dotnet run` and `npm start` still work without it.

The root `Dockerfile` is what Render builds. It has three stages:

1. `node:22` builds the Angular app.
2. `dotnet/sdk:10.0` publishes the API in Release mode.
3. `dotnet/aspnet:10.0` runs the API and serves the Angular files from `wwwroot`.

To build the image locally (requires Docker Desktop):

```powershell
docker build -t placement-tracker .
docker run --rm -p 5193:10000 `
  -e PORT=10000 `
  -e Jwt__Key="<at-least-32-characters>" `
  -e SeedAdmin__Password="<your-admin-password>" `
  -e ConnectionStrings__Default="<Supabase Session pooler connection string>" `
  placement-tracker
```

The container needs a real PostgreSQL database. Use the Supabase connection string; a `localhost`
database inside the container is not reachable. The [Deploy to Render](#deploy-to-render) section
shows the same steps without Docker.

`.github/workflows/ci.yml` builds and tests the backend and builds the frontend on every push to
`main`; the [latest run](https://github.com/sachanshivam0803/Placement-Tracker/actions/workflows/ci.yml)
is green.
