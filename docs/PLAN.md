# Plan de développement - Riad Nova

Deadline: **13/12/2026**. Team of 4. Started: 22/11/2026.

## 1. Where we stand (22/11, reviewed 05/12)

Reviewers were run on 05/12; the high-priority bugs they found (status transitions, payment
guards, room status checks, email HTML encoding, API authorization, lockout, booking dates,
WPF error handling, Docker log directory and DB port) are fixed. GitHub repo is created and
pushed; the report, UML and PPT remain the critical path.

The foundation is in place and builds/tests green:

- Clean Architecture solution (Domain, Application, Infrastructure, Web, WPF, Tests).
- SQL Server model + `InitialCreate` migration + seeder (roles, users, room types, 12 rooms).
- Business services: room types, rooms, availability, customers, employees, reservations, payments, dashboard.
- Double-booking prevention via serializable DB transaction + room status transitions.
- Identity (cookie for MVC, JWT for WPF), role policies, exception middleware, Serilog.
- MVC front-office (Sona template): register/login, room catalogue, availability search, booking, my reservations, cancel, PDF voucher with QR.
- REST API for WPF: auth, rooms, room types, reservations, customers, employees, payments, dashboard, exports/import, PDF/QR.
- Excel/CSV export, customer import, email via Mailpit.
- WPF: login, dashboard KPI cards + bars, reservations/rooms/room types/customers/employees/alerts/users tabs with check-in/out, cancel, PDF, export, payment dialog and CRUD forms.
- Docker Compose (web + SQL Server + Mailpit), Dockerfile, CI, unit tests, docs.

## 2. Final sprint (05-13 Dec) - 8 days

**Feature freeze: 08/12.** After that, only bug fixes and deliverables.

| Day | Owner | Task | Output |
| --- | --- | --- | --- |
| 05 | All | Commit the Sona UI; capture screenshots (home, rooms, details, booking, reservations, PDF, WPF) | `screenshots/` |
| 06 | A + B | UML in StarUML: use case, class, ER, sequence (booking, payment, login); cahier des charges outline | diagrams |
| 07 | A | `sortBy/sortDir` on room/customer/employee/reservation filters + pager controls (with B) | code |
| 07 | D | Report chapter 1 (cahier des charges) + chapter 2 (conception) with diagrams | report draft |
| 08 | C | WPF CRUD: room types + images/rates, rooms, customers, employees; payment dialog; admin user creation | code |
| 08 | B | Wire sorting into MVC/WPF lists; dashboard charts | code |
| 09 | A | Fire-and-forget email queue; serializable transaction / row lock for booking | code |
| 09 | D | Screenshots of new WPF screens; update requirement matrix | docs |
| 10 | All | Bug bash: booking -> payment -> check-in -> PDF -> email demo; integration tests; fix blockers | green build/tests |
| 11 | D | Report chapter 3 (mise en oeuvre: architecture, stack, screenshots, difficulties, tests) | report draft |
| 12 | D + All | PowerPoint; README final pass; `git tag v1.0`; GitHub link in report; rehearse | PPT + tag |
| 13 | All | Delivery: report, project, GitHub link, PPT | done |

If behind schedule, drop in this order: email queue + DB lock -> sorting UI -> WPF user provisioning -> WPF payment dialog. **Never drop the report, UML, PPT or the final demo rehearsal.**

## 3. Team split (4 students)

| Member | Role | Owns |
| --- | --- | --- |
| A - Ayoub ETTALBI | Backend / architecture | Domain + Application, EF model, migrations, reservation rules |
| B - Souhail BECHCHARI | Front-office web | MVC controllers/views, customer accounts, booking UX |
| C - Oubaydoullah ASLI | Qualité / intégrations | Tests xUnit, Docker, Serilog, PDF/QR/Excel, documentation |
| D - Yassine Lamghari El Kossori | Authentification / back-office desktop | Identity/JWT, vues WPF, ApiClient, connexion et impression |


Rules: one feature = one branch = one pull request into `develop`; `main` only receives tested merges; a feature is done when it builds, has a screenshot, and is demoed to the group.

## 4. Requirement compliance matrix (teacher PDF)

Legend: **Done** = implemented and testable now; **Partial** = backend ready, UI missing; **Todo** = not started.

### Back-office (Desktop, admins)

| Requirement | Status | Where |
| --- | --- | --- |
| Gestion des employés/utilisateurs | Done | API `api/employees` + `POST /api/users`; WPF CRUD + Users tab |
| Gestion des clients | Done | API `api/customers`; WPF CRUD + Export |
| Types de chambres, images, tarifs | Done | API + WPF Room Types tab (images via comma-separated URLs) |
| Disponibilité des chambres | Done | `GET /api/rooms/available`, room status transitions |
| Gestion et suivi des réservations | Done | API + WPF Check-in/out/cancel/voucher actions |
| Gestion des paiements | Done | API + service rules + WPF payment dialog |
| Alertes | Done | `AlertService`, `/api/alerts`, WPF Alerts tab |
| Import/export Excel, CSV | Done | `/api/exports/*`, WPF export buttons |
| Génération QR Code | Done | `/api/documents/reservations/{id}/qr` |
| PDF bon de réservation avec QR | Done | `/api/documents/reservations/{id}/pdf`, WPF voucher download |
| Notification email | Done | MailKit; Mailpit in dev |
| Tableaux de bord | Partial | WPF KPI cards + occupancy/availability/pending bars; full charts Todo |

### Front-office (Web, customers)

| Requirement | Status | Where |
| --- | --- | --- |
| Création des comptes | Done | `Account/Register` (Identity + Customer) |
| Réservation + confirmation mail | Done | `Booking/Create` + email |
| PDF du bon de réservation | Done | `MyReservations/Pdf` |
| Historique / annulation | Done | `MyReservations` |

### Technical specifications

| Requirement | Status | Where |
| --- | --- | --- |
| Base de données au choix | Done | SQL Server 2022 |
| ADO.NET ou EF Core | Done | EF Core 10, code-first migrations |
| WPF ou WinUI back-office | Done (skeleton) | `RiadNova.BackOffice.WPF` |
| ASP.NET Core MVC front-office | Done | `RiadNova.Web` |
| Authentification | Done | Identity cookies + JWT |
| Recherche, filtrage, tri, pagination | Done | `sortBy`/`sortDescending` on all list APIs; sort + paging controls in WPF and MVC room list |
| Envoi d'email asynchrone | Done | `IEmailQueue` (Channel) + `EmailWorker` background service; booking only enqueues |
| Fichiers logs | Done | Serilog file sink |
| GitHub | Done (repo setup) | CI workflow, README, docs |

## 5. Deliverables checklist

- [x] Report: cahier des charges (acteurs, besoins, périmètre, contraintes).
- [x] Report: conception (cas d'utilisation, classes, ER, séquences réservation/paiement/authentification).
- [x] Report: mise en œuvre (architecture, stack, captures, difficultés, tests).
- [x] Projet livré via le dépôt GitHub (`bin/obj` et `.env` exclus par `.gitignore`, `.env.example` fourni).
- [x] GitHub repository (README + docs + captures ; tag v1.0 à créer).
- [x] PowerPoint (problème, architecture, démo, règles métier, équipe, perspectives).

## 6. Risks and mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| WPF work blocked because members are on Ubuntu | High | C develops on Windows; commit early; keep UI thin over API |
| Docker/SQL not starting on a teammate machine | Medium | Guide section "Troubleshooting"; fallback to `docker compose up db` only |
| Scope creep (React, microservices, etc.) | High | Stack frozen: MVC + WPF + API + SQL Server |
| Merge conflicts on shared views | Medium | Small PRs, feature branches, owner per area |
| Report written at the last minute | High | Chapters started week 1, screenshots collected as features land |
| Demo fails live | Medium | Pre-recorded fallback screenshots + seeded demo data |

## 7. Definition of done (per feature)

1. Builds with `dotnet build` and tests pass.
2. Business rules covered by at least one unit test when applicable.
3. Added to Swagger if it is an API endpoint.
4. Screenshot captured for the report.
5. README/PLAN status updated.
6. Reviewed by one teammate (PR approved).
