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
- Double-booking prevention + room status transitions.
- Identity (cookie for MVC, JWT for WPF), role policies, exception middleware, Serilog.
- MVC front-office: register/login, room catalogue, availability search, booking, my reservations, cancel, PDF voucher with QR.
- REST API for WPF: auth, rooms, room types, reservations, customers, employees, payments, dashboard, exports/import, PDF/QR.
- Excel/CSV export, customer import, email via Mailpit.
- WPF: login + dashboard + reservations/rooms read-only views.
- Docker Compose (web + SQL Server + Mailpit), Dockerfile, CI, unit tests, docs.

## 2. Three-week schedule

### Week 1 - finish the foundation (22-27 Nov)

| Day | Owner | Task |
| --- | --- | --- |
| 22 | All | Review scaffold, run it locally, read ARCHITECTURE.md |
| 23 | A | UML: use case + class diagrams; import into StarUML |
| 23 | B | Verify MVC flow end to end; fix UI wording/branding |
| 23 | C | Install .NET 10 SDK on Windows, run WPF against the API |
| 24 | D | GitHub repo, branch protection, README screenshots, CI green |
| 24 | All | Cahier des charges (needs, actors, functional + non-functional) |
| 25 | A | DB diagram + data dictionary in the report |
| 26 | C | WPF: employees CRUD screen |
| 27 | B | MVC: room details polish + responsive check |
| 27 | D | Docker full-stack smoke test; document run commands |

### Week 2 - CRUD and booking features (28 Nov - 5 Dec)

| Owner | Scope |
| --- | --- |
| A | Customers + employees APIs hardening, validation tests, audit log service |
| B | MVC: booking edge cases (payment page stub, cancellation rules), pagination/sorting in listings |
| C | WPF CRUD: customers, room types + images, rooms, reservations (check-in/out/cancel), payments |
| D | WPF dashboard charts (simple bars), alerts/notifications screen, import/export buttons wired |

Checkpoint 2 Dec: all CRUD usable in WPF, booking demo end-to-end, API documented in Swagger.

### Week 3 - integrations, quality, deliverables (6-13 Dec)

| Day | Task |
| --- | --- |
| 6-7 | WPF: reservation creation form with availability calendar; PDF/QR print button; payment dialog |
| 8 | Emails: confirmation, cancellation, payment receipt; template polish |
| 9 | Import/export UI + error report; dashboard counters verified |
| 10 | Unit tests for payments/cancellation; fix bugs from bug bash |
| 11 | Report: conception chapter (UML, DB, screenshots), mise en oeuvre chapter |
| 12 | PowerPoint, README final pass, tag v1.0, rehearse demo |
| 13 | **Delivery**: report, project archive, GitHub link, PPT |

## 3. Team split (4 students)

| Member | Role | Owns |
| --- | --- | --- |
| A | Backend / domain | Domain + Application, EF model, migrations, reservation rules, tests |
| B | Front-office web | MVC controllers/views, customer accounts, booking UX |
| C | Back-office desktop (Windows) | WPF views/viewmodels, API client features, printing |
| D | Platform / integrations / docs | Docker, Identity/JWT, Serilog, PDF/QR/Excel/email wiring, report + PPT |

Rules: one feature = one branch = one pull request into `develop`; `main` only receives tested merges; a feature is done when it builds, has a screenshot, and is demoed to the group.

## 4. Requirement compliance matrix (teacher PDF)

Legend: **Done** = implemented and testable now; **Partial** = backend ready, UI missing; **Todo** = not started.

### Back-office (Desktop, admins)

| Requirement | Status | Where |
| --- | --- | --- |
| Gestion des employés/utilisateurs | Done | API `api/employees`, Identity users; WPF tab |
| Gestion des clients | Done | API `api/customers`; WPF tab + Export |
| Types de chambres, images, tarifs | Partial | Entity + API; WPF rooms tab |
| Disponibilité des chambres | Done | `GET /api/rooms/available`, room status transitions |
| Gestion et suivi des réservations | Done | API + WPF Check-in/out/cancel/voucher actions |
| Gestion des paiements | Done | API + service rules + auto-refund on cancel |
| Alertes | Done | `AlertService`, `/api/alerts`, WPF Alerts tab |
| Import/export Excel, CSV | Done | `/api/exports/*`, WPF export buttons |
| Génération QR Code | Done | `/api/documents/reservations/{id}/qr` |
| PDF bon de réservation avec QR | Done | `/api/documents/reservations/{id}/pdf`, WPF voucher download |
| Notification email | Done | MailKit; Mailpit in dev |
| Tableaux de bord | Partial | `GET /api/dashboard` + WPF cards; charts Todo |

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
| Recherche, filtrage, tri, pagination | Partial | Services support search/paging; add sort menu + UI paging |
| Envoi d'email asynchrone | Partial | `IEmailService.SendAsync` is awaited during booking (failures logged); fire-and-forget queue still TODO |
| Fichiers logs | Done | Serilog file sink |
| GitHub | Done (repo setup) | CI workflow, README, docs |

## 5. Deliverables checklist

- [ ] Report: cahier des charges (actors, needs, scope, non-functional).
- [ ] Report: conception (use case diagram, class diagram, ER diagram, sequence diagrams: booking, payment, login).
- [ ] Report: mise en oeuvre (architecture, stack, screenshots, difficulties, tests).
- [ ] Working project archive (without `bin/obj`, with `.env.example` and README).
- [ ] GitHub repository link (public, README + screenshots + tags).
- [ ] PowerPoint (problem, architecture, demo screenshots, business rules, team split, next steps).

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
