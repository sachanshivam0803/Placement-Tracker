# Missing Tasks — Ordered Checklist

Goal: close the gaps found in the study-sequence and evaluation review.

Rules:

- Work **top to bottom**. Do not start the next phase until the current phase's **Done when** is true.
- Tick a box only after you have verified the result.
- Commit after every phase and keep the CI run green.
- Do not add demo/test data back into the README; use your own data for the demo.

Legend: `[ ]` todo · `[x]` done

---

## Phase 1 — Put the project under Git

**Why:** The evaluation gives points for Git/Docker/CI/CD, and the project currently has no `.git` folder.
**Effort:** about 1 hour.

- [x] 1.1 Run `git init` in the project root. (Initialized on branch `main`.)
- [x] 1.2 Confirm `.gitignore` excludes `bin/`, `obj/`, `node_modules/`, `dist/`, `.angular/`, `uploads/` and `*.log`. (Also added `.publish/`, `TestResults/`, `*.trx`, `coverage/` and `.vscode/settings.json`.)
- [x] 1.3 Stage the source and docs with `git add .`. (167 files.)
- [x] 1.4 Check `git status` and `git diff --cached --stat`; make sure no build output, uploads, secrets or large files are staged. (Verified with `git check-ignore`; no build output, uploads or secrets staged.)
- [x] 1.5 Create the first commit: `git commit -m "Initial commit: placement tracker"`. (Commit `4c47ee1`.)
- [ ] 1.6 Create an empty GitHub repository, add it as `origin`, and push `main`.
- [ ] 1.7 Add a short **Repository** link/section to `README.md`.

**Done when:** GitHub shows the source and commit history, and `uploads/`, `node_modules/`, `bin/` and `obj/` are absent from the repository.

### When you're ready to push

The local repository is finished: branch `main`, two commits, 167 tracked files, clean working tree.
`uploads/`, `node_modules/`, `dist/`, `.angular/`, `bin/` and `obj/` are confirmed ignored, and no secrets are committed.
Only the GitHub side is left, so run these commands from the project root in a VS Code terminal:

```powershell
# 1. Create an empty repo at https://github.com/new
#    - name: placement-tracker
#    - visibility: Public
#    - do NOT add a README, .gitignore or licence (this project already has them)

# 2. Point this project at it (replace YOUR-USERNAME)
git remote add origin https://github.com/YOUR-USERNAME/placement-tracker.git

# 3. Push the history
git push -u origin main
```

Windows will open a browser window the first time and ask you to sign in to GitHub.
When the push finishes, open the **Actions** tab: the `CI` workflow should start on its own and both jobs
(`Backend build and tests`, `Frontend build`) should turn green in about 3-5 minutes.
Then replace `YOUR-USERNAME` in steps 1.6 and 1.7 above, add the badge from 2.6, and tick both.

If the push is rejected with "repository not found", the remote URL has a typo, or the browser sign-in was
cancelled. Run `git remote -v` to check the URL, and `git push -u origin main` again.

---

## Phase 2 — Add a CI build

**Why:** Proves the project builds on a clean machine and provides CI/CD evidence.
**Effort:** about 1–2 hours.

- [x] 2.1 Create `.github/workflows/ci.yml`.
- [x] 2.2 Backend job: checkout, set up .NET, `dotnet restore`, `dotnet build --no-restore`. (Now .NET 10 LTS.)
- [x] 2.3 Frontend job: checkout, set up Node 22, `npm ci`, `npm run build` in `frontend/` (uses Node 22 because Angular 22 requires it).
- [x] 2.4 Run the workflow on pushes and pull requests to `main`.
- [ ] 2.5 Push and confirm both jobs are green.
- [ ] 2.6 Add the CI status badge to `README.md`.

**Done when:** A fresh push runs both jobs successfully on GitHub Actions.

---

## Phase 3 — Add automated tests

**Why:** There are currently no unit or integration tests, which is the largest technical gap.
**Effort:** about 1–2 days.

- [x] 3.1 Create `backend/PlacementTracker.Api.Tests` as an xUnit project.
- [x] 3.2 Add `Microsoft.AspNetCore.Mvc.Testing` and a test database provider (SQLite in-memory is simplest for CI).
- [x] 3.3 Create a `PlacementTrackerApiFactory` that gives each test run a clean database.
- [x] 3.4 Test authentication: valid login, wrong password, missing/invalid user identity.
- [x] 3.5 Test eligibility: eligible case; branch, CGPA, backlog, batch and deadline failures; multiple reasons returned.
- [x] 3.6 Test status transitions: valid move, invalid move, final-state protection, bulk all-or-nothing.
- [x] 3.7 Test offers: create only for `Selected`, accept, duplicate response rejected, expired deadline rejected.
- [x] 3.8 Test announcements: branch/batch targeting, expiry, admin-only create/update/delete.
- [x] 3.9 Run `dotnet test` locally until all tests pass.
- [x] 3.10 Add `dotnet test` to the CI workflow.
- [ ] 3.11 Optional: add Angular unit tests for services and guards.

**Done when:** At least 10 meaningful tests pass locally and in GitHub Actions.

---

## Phase 4 — Harden security

**Why:** `X-User-Id` lets anyone impersonate the admin by sending a number. This is the most serious code issue.
**Effort:** about 2–3 days.

- [x] 4.1 Add JWT authentication (recommended) or cookie authentication to the API.
- [x] 4.2 Keep the signing key in user-secrets for development and environment variables in deployment; never commit it.
- [x] 4.3 Replace `BaseApiController.GetCurrentUserAsync` header parsing with the authenticated user's claims.
- [x] 4.4 Add `[Authorize]` and role policies to controllers; remove manual role checks where policies cover them. (`[Authorize]` is on the base controller and is inherited; manual role checks are kept for friendly 403 messages.)
- [x] 4.5 Update Angular: store the token on login, send `Authorization: Bearer` in the interceptor, and update guards.
- [x] 4.6 Move the seeded admin email/password to configuration; remove the hardcoded `Admin@123`.
- [x] 4.7 Add rate limiting to the login endpoint.
- [x] 4.8 Validate uploads by content (`%PDF-` magic bytes), not only by file extension.
- [x] 4.9 Add a global exception handler with logging and consistent error responses.
- [x] 4.10 Make CORS origins configurable per environment.
- [x] 4.11 Add security tests: 401 without credentials, 403 for wrong role, impersonation attempt rejected.
- [ ] 4.12 Re-run the full test suite and CI. (53 tests pass locally; CI runs after the first push.)

**Done when:** No endpoint reads `X-User-Id`; unauthenticated calls return 401; wrong-role calls return 403; CI is green.

---

## Phase 5 — Deploy the application

**Why:** The app currently runs only locally. LocalDB, the hardcoded API URL and localhost CORS block a real deployment.
**Target chosen:** Render (one Docker service that serves the Angular app and the API). Render does not host SQL Server, so a hosted SQL Server is still required.
**Effort:** about 1–3 days.

- [x] 5.1 Choose the target: Azure App Service + Azure SQL + Azure Static Web Apps (recommended) or another host. (Chosen: Render + hosted SQL Server.)
- [ ] 5.2 Replace LocalDB with hosted SQL Server/Azure SQL; keep the connection string in environment variables. (Supported via `ConnectionStrings__Default`; a database still has to be created.)
- [x] 5.3 Move the API base URL out of `frontend/src/app/core/api.ts` into an Angular environment file or runtime configuration.
- [x] 5.4 Configure CORS for the deployed frontend origin. (Production is same-origin; CORS stays configurable for a split deployment.)
- [x] 5.5 Apply EF Core migrations during deployment (or a controlled startup step).
- [x] 5.6 Move uploads to persistent storage (Azure Blob or a mounted volume). (Supports `Storage__UploadsPath`; attach a Render disk to use it.)
- [x] 5.7 Build Angular with `npm run build`; configure SPA fallback to `index.html`.
- [x] 5.8 Publish the API with `dotnet publish -c Release`.
- [x] 5.9 Set the admin seed password through environment variables and change it immediately.
- [ ] 5.10 Smoke test the deployed app: login, create opening, register student, apply, offer, announcement, analytics.
- [x] 5.11 Add the live URL and deployment steps to `README.md`. (Steps added; add the live URL after the first Render deploy.)

**Done when:** The public URL completes the full workflow over HTTPS.

---

## Phase 6 — Documentation, Agile evidence and presentation

**Why:** Documentation is already strong; this fills the Agile/Scrum and presentation gaps.
**Effort:** about half a day to one day.

- [ ] 6.1 Add an architecture diagram: Angular → API → EF Core → SQL Server, including auth and file storage.
- [ ] 6.2 Add a `docs/` folder with setup, architecture, API summary and security notes.
- [ ] 6.3 Add a retrospective product backlog and 2–3 short sprint summaries (planned vs done).
- [ ] 6.4 Add a contribution matrix: team member → area → evidence.
- [ ] 6.5 Add a 5-minute demo script.
- [ ] 6.6 Add screenshots or a short demo video/GIF.
- [ ] 6.7 Verify README links and instructions after the deployment/security changes.
- [ ] 6.8 Rehearse the demo from a clean database.

**Done when:** A reviewer can understand the project without running it, and each team member's contribution is visible.

---

## Phase 7 — Optional: Docker

Only do this if your checklist explicitly requires Docker. Git + CI already satisfies a “Git, Docker or CI/CD” requirement.

**Effort:** about half a day to one day.

- [ ] 7.1 Add a `Dockerfile` for the API.
- [ ] 7.2 Add a frontend build + nginx image.
- [ ] 7.3 Add `docker-compose.yml` with API, frontend and SQL Server.
- [ ] 7.4 Replace LocalDB with the SQL Server container connection string.
- [ ] 7.5 Document `docker compose up` without replacing the local run instructions.

**Done when:** `docker compose up` runs the complete stack with a persistent SQL Server container.

---

## Phase 8 — Optional study topics

These are learning exercises. They are not blockers for this capstone.

- [ ] 8.1 Stored procedures: create a separate practice database, write one procedure and call it from a small API.
- [ ] 8.2 Hand-written T-SQL joins: write five join queries against the placement schema.
- [ ] 8.3 Console applications: build three small C# apps covering LINQ, async/await and exception handling.
- [ ] 8.4 Plain JavaScript: build a small DOM + `fetch` page separate from Angular.
- [ ] 8.5 Microservices decision record: document why this project stays a modular monolith instead of being rewritten.

**Note:** Do not rewrite the capstone as microservices just to tick a checklist item. A documented monolith is the better engineering decision here.

---

## Suggested stopping points

- **Rubric-ready (~80+):** Phases 1–4 and 6.
- **Publicly deployable:** add Phase 5.
- **Docker/cloud showcase:** add Phase 7.
- **Study-sequence completeness:** do Phase 8 as separate practice, not inside the capstone.
