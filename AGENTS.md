# AGENTS.md - Riad Nova (Hotel Reservation System)

Context file for future AI sessions. Read this first, then `docs/ARCHITECTURE.md`,
`docs/PLAN.md` and `docs/GUIDE.md` if you need details.

## 1. Project identity

- Mini projet .NET, EMSI S7, teacher: Mr. IDMANSOUR. Deadline: **13/12/2026**.
- Teacher PDF: `../Mini Projet - DotNet - 26-27.pdf` (hotel reservation app).
- Team of 4: Ayoub ETTALBI (backend), Souhail BECHCHARI (web),
  Oubaydoullah ASLI (quality/integrations/tests), Yassine Lamghari El Kossori (auth/WPF).
- Product name: **Riad Nova** (hotel in Marrakech).
- Repository root: `/home/ayoub/school/s7/C# and .NET/PROJECT/Riad-Nova`.
- Git repo initialized and pushed: `origin https://github.com/AyoubEttalbi/Riad-Nova.git`
  (branch `main`, initial commit `3bd9d5f`). Do not commit unless explicitly asked.

## 2. Required stack (teacher constraint)

- Back-office: **WPF** (Windows only).
- Front-office: **ASP.NET Core MVC** (NOT React - the PDF explicitly requires MVC).
- Data access: **EF Core** (allowed alternative: ADO.NET).
- Database: SQL Server 2022 (free choice).
- Auth, search/filter/sort/pagination, async email, log files, GitHub.
- Deliverables: report (cahier des charges, conception, mise en oeuvre), project, GitHub link, PPT.

## 3. Runtime environment (this machine)

- Ubuntu 24.04 (Lenovo Y520), .NET SDK **10.0.114**, Docker 29.9 + Compose v5.6.
- WPF builds on Linux (`EnableWindowsTargeting=true` in the csproj) but **cannot run**;
  run it from the Windows dual-boot.
- WARNING: disk is nearly full (~2-3 GB free). Prune Docker build cache before large builds.
- .NET **11** packages exist on NuGet; EF Core / Identity / JwtBearer / EF Design must stay
  on `10.0.*`. Do not `dotnet add package X` without a version for these.

## 4. Accounts and development credentials

Seeded by `DbSeeder` on every startup (only creates missing rows).

| Role | Email | Password | Used for |
| --- | --- | --- | --- |
| Admin | `admin@riadnova.ma` | `Admin@123` | WPF back-office, all APIs, employees |
| Receptionist | `reception@riadnova.ma` | `Reception@123` | WPF back-office, reservations/payments |
| Customer | `customer@riadnova.ma` | `Customer@123` | MVC front-office, booking |

Other credentials / URLs:

| Item | Value |
| --- | --- |
| SQL Server (Docker) | `sa` / `RiadNova_Test123!` (from `.env`, also in dev `appsettings.json`) |
| JWT dev secret | `src/RiadNova.Web/appsettings.json` -> `Jwt:Secret` (Docker: `JWT_SECRET` env) |
| Website | http://localhost:5080 |
| Swagger | http://localhost:5080/swagger |
| Mailpit inbox | http://localhost:8025 (SMTP 1025) |
| SQL Server port | localhost:1433 |
| WPF API URL | `RIADNOVA_API_URL` env var, default `http://localhost:5080` |

Never commit `.env`. `.env.example` documents required variables. Change every credential
before any public deployment.

## 5. Commands

```bash
# build everything (WPF cross-compiled on Linux)
dotnet build

# unit tests (22 tests, EF Core InMemory)
dotnet test

# run web (MVC + API) - requires SQL Server below
cd src/RiadNova.Web && dotnet run          # http://localhost:5080

# infrastructure only
docker compose up -d db mailpit

# full stack
docker compose up --build

# migrations
dotnet ef migrations add <Name> -p src/RiadNova.Infrastructure -s src/RiadNova.Web -o Persistence/Migrations
dotnet ef database update -p src/RiadNova.Infrastructure -s src/RiadNova.Web

# WPF (Windows only)
cd src\RiadNova.BackOffice.WPF && dotnet run
```

Migrations are applied automatically at web startup; the seeder retries 10x/3s for SQL Server.

## 6. Architecture map

```
src/RiadNova.Domain          entities + enums, zero dependencies
src/RiadNova.Application     DTOs, interfaces, services, IAppDbContext, PagedResult, exceptions
src/RiadNova.Infrastructure  AppDbContext (Identity), configurations, migrations, seeder,
                             MailKit/QuestPDF/QRCoder/ClosedXML/CsvHelper/JWT services, DI
src/RiadNova.Web             Program.cs, MVC controllers+views, /api controllers, auth, Serilog
src/RiadNova.BackOffice.WPF  MVVM login + dashboard/reservations/rooms, ApiClient (HttpClient+JWT)
tests/RiadNova.UnitTests     reservation rules with InMemory provider
docs/                        ARCHITECTURE.md, PLAN.md, GUIDE.md
docker/Dockerfile            multi-stage, non-root, port 8080
```

Dependency direction: Domain <- Application <- Infrastructure <- Web. WPF references only
Application DTOs and talks HTTP to the API. WPF must never touch the database.

Key files:

- `src/RiadNova.Application/Services/ReservationService.cs` - pricing, overlap check, status/email.
- `src/RiadNova.Infrastructure/Persistence/AppDbContext.cs` + `Configurations/` - EF model.
- `src/RiadNova.Infrastructure/Persistence/DbSeeder.cs` - roles, accounts, room types, 12 rooms.
- `src/RiadNova.Web/Program.cs` - cookie+JWT policy scheme (`SmartScheme`), Serilog, startup seed.
- `src/RiadNova.Web/Middleware/ExceptionHandlingMiddleware.cs` - 400/404/500 mapping.
- `src/RiadNova.Web/Controllers/BookingController.cs` + `MyReservationsController.cs` - customer flow.
- `src/RiadNova.Web/Api/*.cs` - endpoints used by WPF.
- `src/RiadNova.BackOffice.WPF/Services/ApiClient.cs` - JWT login + JSON calls.

## 7. Business rules (do not break)

- Overlap formula: `existing.CheckIn < new.CheckOut && existing.CheckOut > new.CheckIn`,
  ignoring `ReservationStatus.Cancelled`. Checked in a single query in `CreateAsync`.
- Dates: check-in >= today, check-out > check-in, max 30 nights, at least one room.
- Total price is computed server-side: `nights * sum(roomType.BasePrice)`.
- Payment must equal the reservation total; paying a Pending reservation confirms it.
- Cancel releases rooms and refunds a Paid payment. Check-in/out flips `Room.Status`.
- Customers can only read/cancel/download their own reservations (ownership check).
- Reservation reference format: `RN-yyyyMMdd-XXXXXX`.

## 8. Auth model

- Identity users (`ApplicationUser` with `FullName`), roles: `Admin`, `Receptionist`, `Customer`.
- `/api/*` -> JWT bearer (HS256, 2 h, issuer/audience `RiadNova`).
- Everything else -> Identity application cookie.
- Policies: `StaffOnly` (Admin/Receptionist), `AdminOnly`.
- `JwtBearerOptions.MapInboundClaims = false` + explicit `RoleClaimType`/`NameClaimType`
  are REQUIRED; removing them broke role checks before.
- Explicit `DefaultAuthenticateScheme = "SmartScheme"` is required in `AddAuthentication`
  because `AddIdentity` sets the cookie as default authenticate scheme.

## 9. Conventions

- C# nullable enabled, file-scoped namespaces, primary constructors for services.
- **No comments in code** (project convention). English identifiers, French allowed in docs/UI copy.
- DTOs are positional records. Manual mapping in `MappingExtensions`.
- Business failures throw `BusinessRuleException`; missing entities throw `NotFoundException`.
- Services depend on `IAppDbContext` (DbSet + SaveChanges), not repositories. Documented trade-off.
- Lists must stay paginated (`PagedResult<T>`, page size clamped 1..100).
- New API endpoints: add `[Authorize(Policy = ...)]`, return DTOs, update README API table.
- Seed/dev passwords change: update `.env`, `.env.example`, `appsettings.json` together.

## 10. Gotchas / lessons already paid for

- **MailKit 5** changed SMTP API: `SendAsync(FormatOptions.Default, new SmtpSendRequest(message), ct)`.
- **CsvHelper 34** is a rewrite without `CsvConfiguration`/`GetRecords` -> pinned to **33.1.0**.
- **.NET 11 packages** are incompatible with this net10.0 solution -> pin `10.0.*`.
- WPF `Application` name clashes with namespace `RiadNova.Application` inside namespace
  `RiadNova.BackOffice.WPF` -> use `System.Windows.Application` in `App.xaml.cs`.
- `dotnet ef` runs the Web entry point only up to host build (seeding is NOT executed);
  `HostAbortedException` is normal.
- QRCoder: use `PngByteQRCode` (System.Drawing fails on Linux).
- QuestPDF requires `QuestPDF.Settings.License = LicenseType.Community` (set in DI).
- Front-office UI ported from Colorlib's **Sona** static template (`../sona-master`); assets are copied into `wwwroot/{css,js,img,fonts}`. The Colorlib copyright credit in `_Layout.cshtml` must stay (CC BY 3.0). Seeded room images now point to local `/img/room/*.jpg`; `DbSeeder` upgrades old picsum URLs on startup. jQuery UI datepicker was disabled in the copied `main.js` so native `type=date` inputs bind to `DateOnly`.
- Email sends are queued through `IEmailQueue` (Channel) and delivered by the `EmailWorker`
  background service; booking never waits for SMTP. Route SMTP to Mailpit in dev.
- Disk is tight: avoid `docker compose build` repeatedly; use `docker builder prune` if needed.

## 11. Current status (22/11/2026)

Done and verified end-to-end: architecture, DB + migration + seed, Identity cookie/JWT,
all Application services, double-booking prevention, MVC auth/booking/voucher PDF+QR,
API for WPF, Excel/CSV export + customer import, email (Mailpit), Serilog, Docker image,
CI workflow, 22 unit tests, docs, WPF login + dashboard/reservations/rooms/customers/employees/
alerts tabs with check-in/out/cancel/voucher/export commands.

Post-review fixes (see section 14): status transition state machine, payment-before-check-in,
room status checks on booking, HTML-encoded email, API authorization, login lockout,
booking validation, WPF API error handling, Docker logging/port hygiene.

Smoke test evidence: login 200 + JWT, dashboard 200, 12 available rooms, reservation
`RN-...` created (2 rooms x 2 nights = 1800 MAD), duplicate booking 400, PDF `%PDF`,
QR PNG, CSV/XLSX valid, confirmation email captured by Mailpit.

Remaining (see `docs/PLAN.md`): user provisioning UI (Identity accounts), room type/room
CRUD in WPF, payment dialog, admin user creation, dashboard bars, report + UML + PPT.
Sorting and async email are now done.

## 12. Verification checklist before claiming "done"

1. `dotnet build` -> 0 errors.
2. `dotnet test` -> all green.
3. `docker compose up -d db mailpit` + `dotnet run` -> home 200.
4. `POST /api/auth/login` with admin -> token; `GET /api/dashboard` with bearer -> 200.
5. Booking flow in MVC works; PDF downloaded; Mailpit shows the email.
6. No secrets committed (`.env` ignored, `.env.example` only placeholders/dev defaults).
7. Update `docs/PLAN.md` status matrix when a requirement moves from Partial/Todo to Done.

## 13. Review follow-up

Three reviewer agents were run on 05/12/2026. Verified and fixed: status transitions
(`UpdateStatusAsync` now whitelists transitions, routes Cancelled to `CancelAsync`, requires
payment before check-in and blocks cancelling a checked-in reservation), room status guard
on booking, payment guards + unique-violation handling, HTML encoding in confirmation email,
`[Authorize]` on room-type API, Identity lockout on both login paths, registration no longer
links arbitrary staff-created customers by email, MVC booking date validation, AccessDenied
page, WPF command error handling and problem+json parsing, Docker log directory/non-root,
DB port bound to localhost, `.dockerignore` log patterns, and stale docs.

Still open (by design/team work): no DB-level date-range exclusion constraint (a SQL
serializable transaction guards booking instead), full line/donut charts, report/UML/PPT.

## 14. Git workflow (when repo is created)

`main` (stable) <- `develop` (integration) <- `feature/<name>` branches; PRs into `develop`;
one feature = build + tests + screenshot + README/PLAN update. `main` receives only tested merges.
