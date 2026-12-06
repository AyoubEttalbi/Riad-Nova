# Architecture - Riad Nova

## 1. Context

Riad Nova is a hotel reservation system with two user interfaces sharing one backend and one database.

```mermaid
flowchart LR
    subgraph Clients
        WPF["WPF Back-office\n(Windows)"]
        MVC["ASP.NET Core MVC\nFront-office (browser)"]
    end

    WPF -->|"HTTPS + JWT\n/api/*"| WEB
    MVC -->|"HTTPS + Cookie"| WEB

    subgraph Server
        WEB["RiadNova.Web\nMVC + REST API"]
        APP["RiadNova.Application\nbusiness rules"]
        INFRA["RiadNova.Infrastructure\nEF Core / Identity / services"]
        WEB --> APP
        APP --> INFRA
    end

    INFRA --> DB[("SQL Server 2022")]
    INFRA -.-> MAIL["SMTP\nMailpit (dev) / provider (prod)"]
```

Key decisions:

- **One backend** for both clients so reservation rules exist once.
- **WPF never touches the database** - it only calls the REST API.
- **SQL Server only reachable by the backend** - no public database port in production.

## 2. Layers (Clean Architecture, modular monolith)

| Project | Contents | Depends on |
| --- | --- | --- |
| `RiadNova.Domain` | Entities, enums, invariants (`BaseEntity`, `Reservation`, `Room`, ...). No framework code. | - |
| `RiadNova.Application` | DTOs, service interfaces, business services (`ReservationService`, ...), `IAppDbContext`, mapping extensions, paged results, domain exceptions. | Domain |
| `RiadNova.Infrastructure` | `AppDbContext` (Identity + EF Core), entity configurations, migrations, seeder, external services (MailKit, QuestPDF, QRCoder, ClosedXML, CsvHelper, JWT), DI registration. | Application, Domain |
| `RiadNova.Web` | Program, MVC controllers + Razor views, API controllers, authentication (cookie + JWT selector), Swagger, Serilog, exception middleware. | Application, Infrastructure |
| `RiadNova.BackOffice.WPF` | MVVM views, light MVVM toolkit (`ObservableObject`, `AsyncRelayCommand`), `ApiClient` (HttpClient + JWT). | Application (DTOs only) |
| `RiadNova.UnitTests` | Business rule tests with EF Core InMemory. | Application, Infrastructure |

Note: `IAppDbContext` exposes `DbSet<T>` so Application services can write LINQ queries directly. This is a pragmatic alternative to a full repository + unit-of-work stack; it keeps the domain rules in one layer and is explained in the report. If the reviewer requires repositories, wrap the same interface.

## 3. Request flows

### 3.1 Front-office (MVC)

```mermaid
sequenceDiagram
    participant B as Browser
    participant W as RiadNova.Web (MVC)
    participant S as Application services
    participant D as SQL Server
    participant M as SMTP

    B->>W: POST /Account/Register
    W->>D: Create Identity user + Customer
    W-->>B: Cookie (.AspNetCore.Identity.Application)

    B->>W: POST /Booking/Create (rooms, dates)
    W->>S: IReservationService.CreateAsync
    S->>D: overlap check + reservation insert
    S-->>M: confirmation email (best effort)
    W-->>B: redirect to reservation details
```

### 3.2 Back-office (WPF)

```mermaid
sequenceDiagram
    participant W as WPF
    participant A as /api/auth/login
    participant API as /api/*
    participant S as Application services

    W->>A: email + password
    A-->>W: JWT (roles, 2 h)
    W->>API: Authorization: Bearer <token>
    API->>S: authorized call (StaffOnly / AdminOnly)
    S-->>W: JSON DTOs
```

The Web project registers a **policy scheme**:

- `/api/*` -> JWT bearer handler.
- everything else -> Identity application cookie.

This lets MVC pages use cookies while the desktop app uses JWTs, without duplicating controllers.

## 4. Data model

```mermaid
erDiagram
    ApplicationUser ||--o| Customer : "IdentityUserId"
    ApplicationUser ||--o| Employee : "IdentityUserId"

    Customer ||--o{ Reservation : books
    Reservation ||--|{ ReservationRoom : contains
    Room ||--o{ ReservationRoom : assigned
    RoomType ||--o{ Room : categorizes
    RoomType ||--o{ RoomImage : illustrates
    Reservation ||--o| Payment : paid_by

    Customer {
        guid Id
        string FirstName
        string LastName
        string Email
        string Phone
        string IdentityUserId
    }
    Employee {
        guid Id
        string FirstName
        string LastName
        string Email
        string Position
        date HireDate
        bool IsActive
    }
    RoomType {
        guid Id
        string Name
        string Description
        decimal BasePrice
        int Capacity
        bool IsActive
    }
    RoomImage {
        guid Id
        guid RoomTypeId
        string Url
        bool IsCover
        int SortOrder
    }
    Room {
        guid Id
        string Number
        int Floor
        enum Status
        guid RoomTypeId
    }
    Reservation {
        guid Id
        string Reference
        guid CustomerId
        date CheckIn
        date CheckOut
        enum Status
        decimal TotalPrice
        string Notes
    }
    ReservationRoom {
        guid ReservationId
        guid RoomId
        decimal PricePerNight
    }
    Payment {
        guid Id
        guid ReservationId
        decimal Amount
        enum Method
        enum Status
        datetime PaidAt
    }
```

Supporting tables: `Notification` (in-app alerts) and `AuditLog` (admin actions).

Enums:

- `RoomStatus`: Available, Occupied, Maintenance, Cleaning.
- `ReservationStatus`: Pending, Confirmed, CheckedIn, CheckedOut, Cancelled.
- `PaymentStatus`: Pending, Paid, Refunded, Failed.
- `PaymentMethod`: Cash, CreditCard, BankTransfer, Online.

### Indexes and constraints

- Unique: `Customer.Email`, `Employee.Email`, `Room.Number`, `RoomType.Name`, `Reservation.Reference`, `Payment.ReservationId`.
- Index: reservation dates `(CheckIn, CheckOut)`, `Reservation.Status`, `ReservationRoom.RoomId`, `AuditLog.CreatedAt`.
- Delete behaviour: customer/room/type protected by `Restrict` when referenced; reservation rooms and room images cascade.

## 5. Availability and double-booking

Two date ranges overlap when:

```
existing.CheckIn < requested.CheckOut && existing.CheckOut > requested.CheckIn
```

`ReservationService.CreateAsync`:

1. Validates dates (today or later, checkout after checkin, max 30 nights), customer and rooms exist.
2. Runs one query for conflicting room numbers among the requested rooms, ignoring cancelled reservations.
3. Sums `nights x RoomType.BasePrice` server-side.
4. Inserts the reservation and its `ReservationRoom` rows.
5. Enqueues a confirmation email on `IEmailQueue`; `EmailWorker` delivers it in the background.

Steps 2-4 run in a SQL Server serializable transaction from `IAppDbContext.BeginBookingTransactionAsync` and roll back on conflict. The InMemory test provider skips transactions. SQL Server has no native exclusion constraint for date ranges.

## 6. Authentication and authorization

- **Identity** manages users/passwords/roles. Roles: `Admin`, `Receptionist`, `Customer`.
- **Cookies** for MVC; **JWT** (HS256, issuer/audience validated, 2 h) for WPF.
- Policies:
  - `StaffOnly` = Admin or Receptionist.
  - `AdminOnly` = Admin.
- Front-office ownership check: a customer can only read/cancel/download their own reservations (`MyReservationsController`).
- Secrets: connection string password and JWT secret come from configuration / environment; `.env` is git-ignored and `.env.example` documents required variables.

## 7. Cross-cutting concerns

- **Logging**: Serilog console + rolling file in `logs/riadnova-<date>.log`. EF Core noise reduced to warnings.
- **Errors**: `ExceptionHandlingMiddleware` maps `NotFoundException` -> 404 and `BusinessRuleException` -> 400; API returns RFC7807-style problem JSON.
- **Validation**: service-level guards (`BusinessRuleException`) plus DataAnnotations on MVC view models.
- **Pagination**: every list endpoint returns `PagedResult<T>` (page, pageSize, totalCount, totalPages). Page size clamped to 1..100.
- **PDF/QR**: QuestPDF builds the voucher; the QR contains `RIADNOVA|reference|checkin|checkout|total`.
- **Excel/CSV**: shared export service; customer import tolerates invalid rows by counting failures.

## 8. Docker topology

```mermaid
flowchart LR
    HOST["Host ports\n5080 web\n1433 sql\n8025 mailpit ui"]
    subgraph net_riadnova [Docker network riadnova]
        WEB["riadnova-web\nASP.NET 10, non-root"]
        DB[("riadnova-db\nSQL Server 2022\nvolume sql-data")]
        MAIL["riadnova-mailpit"]
    end
    HOST --> WEB
    HOST --> DB
    HOST --> MAIL
    WEB -->|"Server=db,1433"| DB
    WEB -->|"SMTP mailpit:1025"| MAIL
```

- Multi-stage Dockerfile: SDK build image -> ASP.NET runtime, `USER app`.
- Healthcheck on SQL Server; `web` waits for `service_healthy`.
- Named volume `sql-data` preserves data across restarts.
- WPF is **not** containerized (Windows desktop).

## 9. Trade-offs and future improvements

| Decision | Why | Cost / next step |
| --- | --- | --- |
| `IAppDbContext` instead of repositories | Less boilerplate for 3 weeks, queries are still centralized in Application services | Introduce repositories if the reviewer requires it |
| InMemory provider for tests | Fast, no Docker in CI | Add integration tests with Testcontainers SQL Server |
| Manual DTO mapping | Zero magic, easy to explain in defence | AutoMapper if the object graph grows |
| Availability check at write time | Simple and correct for a single instance | Serializable transaction / row locks for concurrency |
| Sona template images | Local assets copied from the Colorlib template | Add upload/storage service for real photos |
| Mailpit in dev | No real SMTP credentials needed | Configure a real provider for deployment |
