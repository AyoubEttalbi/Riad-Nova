# Riad Nova - Hotel Reservation System

Mini projet .NET (EMSI S7) : application de gestion des réservations d'un hôtel (Riad Nova).

The customer website uses the **Sona** hotel template (Colorlib, CC BY 3.0) ported to Razor views; its assets live in `wwwroot/{css,js,img,fonts}` and the required copyright credit is kept in the layout.

Two applications, one backend, one database:

- **Back-office (WPF, Windows)** - administrators and receptionists.
- **Front-office (ASP.NET Core MVC)** - customers book online.
- **Web API** - used by the WPF desktop app, secured with JWT.
- **SQL Server 2022** - single source of truth.

## Stack

| Layer | Technology |
| --- | --- |
| Runtime | .NET 10 (LTS) |
| Back-office | WPF, MVVM (lightweight, no framework) |
| Front-office | ASP.NET Core MVC + Razor + Bootstrap |
| API | ASP.NET Core controllers + Swagger |
| Data | EF Core 10 + SQL Server 2022 |
| Auth | ASP.NET Core Identity (cookies) + JWT (desktop API) |
| Logging | Serilog (console + rolling files in `logs/`) |
| Documents | QuestPDF (voucher), QRCoder (QR) |
| Data exchange | ClosedXML (Excel), CsvHelper (CSV) |
| Email | MailKit (Mailpit in development) |
| Tests | xUnit + EF Core InMemory |
| Infra | Docker, Docker Compose, GitHub Actions |

## Solution structure

```
Riad-Nova/
├── src/
│   ├── RiadNova.Domain/            entities + enums, no dependencies
│   ├── RiadNova.Application/       DTOs, interfaces, business services
│   ├── RiadNova.Infrastructure/    EF Core, Identity, email, PDF, QR, Excel, CSV, JWT
│   ├── RiadNova.Web/               MVC front-office + REST API + auth
│   └── RiadNova.BackOffice.WPF/    desktop back-office (Windows only)
├── tests/
│   └── RiadNova.UnitTests/         reservation / payment business rules
├── docs/
│   ├── ARCHITECTURE.md             design, diagrams, decisions
│   ├── PLAN.md                     3-week plan, team split, requirements matrix
│   └── GUIDE.md                    setup, run, migrate, troubleshoot
├── docker/
│   └── Dockerfile                  multi-stage web image
├── docker-compose.yml              web + SQL Server + Mailpit
└── .env.example                    environment template (copy to .env)
```

Dependency rule: `Domain <- Application <- Infrastructure <- Web`. WPF talks only to the Web API over HTTP.

## Quick start

### 1. Database and mail (Docker)

```bash
cp .env.example .env
# edit .env with a strong SQL password and a long JWT secret
docker compose up -d db mailpit
```

### 2. Run the web app (API + MVC)

```bash
cd src/RiadNova.Web
dotnet run
```

- Website: http://localhost:5080
- Swagger: http://localhost:5080/swagger
- Mailpit inbox: http://localhost:8025 (all outgoing mail is captured here)

EF Core migrations are applied automatically at startup, then demo data is seeded.

### 3. Run the WPF back-office (Windows only)

```powershell
cd src\RiadNova.BackOffice.WPF
dotnet run
```

The app calls `http://localhost:5080` by default. Override with the `RIADNOVA_API_URL` environment variable.

### Everything in Docker

```bash
docker compose up --build
```

Web: http://localhost:5080 - Swagger: http://localhost:5080/swagger - Mailpit: http://localhost:8025

## Demo accounts

| Role | Email | Password |
| --- | --- | --- |
| Admin | admin@riadnova.ma | Admin@123 |
| Receptionist | reception@riadnova.ma | Reception@123 |
| Customer | customer@riadnova.ma | Customer@123 |

## Useful commands

```bash
dotnet build                              # build everything (WPF included via EnableWindowsTargeting)
dotnet test                               # run unit tests
dotnet ef migrations add <Name> -p src/RiadNova.Infrastructure -s src/RiadNova.Web -o Persistence/Migrations
dotnet ef database update -p src/RiadNova.Infrastructure -s src/RiadNova.Web
```

## API overview

| Area | Endpoints | Auth |
| --- | --- | --- |
| Auth | `POST /api/auth/login` | anonymous |
| Users | `POST /api/users` | admin |
| Rooms | `GET/POST/PUT/DELETE /api/rooms` | staff / admin |
| Room availability | `GET /api/rooms/available` | anonymous |
| Room types | `GET/POST/PUT/DELETE /api/room-types` | staff / admin |
| Reservations | `GET/POST /api/reservations`, `PATCH /api/reservations/{id}/status`, `POST /api/reservations/{id}/cancel` | staff |
| Customers | `GET/POST/PUT/DELETE /api/customers` | staff / admin |
| Employees | `GET/POST/PUT/DELETE /api/employees` | admin |
| Payments | `GET/POST /api/payments` | staff |
| Dashboard | `GET /api/dashboard` | staff |
| Documents | `GET /api/documents/reservations/{id}/pdf`, `.../qr` | staff |
| Exports | `GET /api/exports/reservations`, `GET /api/exports/customers`, `POST /api/exports/customers/import` | staff |

Authentication for API calls: `Authorization: Bearer <token>`.

## Business rules implemented

- A room cannot be double-booked: overlapping active reservations are rejected (`ReservationService.CreateAsync`).
- Reservation total is computed server-side from nights x room-type price.
- Cancelling a reservation releases its rooms and refunds a paid payment; checked-in reservations cannot be cancelled.
- Status transitions are validated: Pending -> Confirmed/CheckedIn, Confirmed -> CheckedIn, CheckedIn -> CheckedOut.
- Check-in requires a paid reservation; check-in/out updates the physical room status.
- Payments must match the reservation total; paying confirms a pending reservation.
- Confirmation emails are queued (`IEmailQueue`) and sent by a background worker; booking never waits for SMTP.
- Only the owning customer can view/cancel their reservation on the MVC front-office.

## Team

- Ayoub ETTALBI - backend / architecture
- Souhail BECHCHARI - front-office web
- Oubaydoullah ASLI - qualité / intégrations / tests
- Yassine Lamghari El Kossori - authentification / back-office WPF

## Deliverables

- Report: `compte rendu/Mini Projet Riad Nova.docx` (+ `.pdf`), 19 pages.
- Diagrams: `docs/diagrams/*.png` (use case, classes, ER, sequences, architecture).
- Screenshots: `docs/screenshots/*.png`.
- Slides: `presentation/Riad Nova - Presentation.pptx` (+ `.pdf`), 13 slides.

## Status

Implemented: solution architecture, database + migration, seeding, Identity (cookie + JWT), all business services, overlap prevention, MVC booking flow, PDF voucher with QR, Excel/CSV export/import, email notifications, Serilog, Docker, CI, 22 unit tests, WPF dashboard/reservations/rooms/customers/employees/alerts with check-in/out, cancel, voucher and export commands.

Remaining: full charting (line/donut) and the graded report/UML/PPT. See [docs/PLAN.md](docs/PLAN.md).
