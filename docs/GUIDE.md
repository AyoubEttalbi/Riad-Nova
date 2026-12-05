# Setup and run guide - Riad Nova

## 1. Prerequisites

| Tool | Version | Check |
| --- | --- | --- |
| .NET SDK | 10.0 | `dotnet --version` |
| Docker + Compose | recent | `docker --version`, `docker compose version` |
| Git | any | `git --version` |
| Windows (for WPF) | 10/11 | WPF cannot run on Linux/macOS |

The API + MVC front-office run on Ubuntu/macOS/Windows. The WPF back-office requires Windows.

## 2. Accounts and development credentials

These accounts are created by the seeder (`DbSeeder.SeedAsync`) the first time the
database is migrated. They are development accounts only - change them before deploying.

| Role | Email | Password | Access |
| --- | --- | --- | --- |
| Admin | `admin@riadnova.ma` | `Admin@123` | WPF back-office, all APIs, employees CRUD |
| Receptionist | `reception@riadnova.ma` | `Reception@123` | WPF back-office, rooms/reservations/payments |
| Customer | `customer@riadnova.ma` | `Customer@123` | MVC front-office: book, history, PDF |

Infrastructure credentials:

| Item | Value | Where |
| --- | --- | --- |
| SQL Server user | `sa` | Docker Compose |
| SQL Server password | `RiadNova_Test123!` (dev) | `.env` / `appsettings.json` |
| JWT signing secret | dev value in config | `appsettings.json` -> `Jwt:Secret`, or `JWT_SECRET` in Docker |
| SMTP (dev) | no credentials, Mailpit on port 1025 | `appsettings.json` -> `Email` |
| Mailpit inbox | http://localhost:8025 | Docker |
| Website | http://localhost:5080 | `dotnet run` |
| Swagger | http://localhost:5080/swagger | Development only |

To create an admin for another teammate, either register through the website (creates a
Customer) or add the user with `UserManager` and assign the role in code/seeder. The API
does not expose user creation on purpose.

The web front-office uses the Sona HTML/CSS template from `../sona-master`. Its CSS/JS/images/fonts are already copied into `src/RiadNova.Web/wwwroot`; no extra npm/build step is needed. The Colorlib copyright notice in `Views/Shared/_Layout.cshtml` is required by the template license and must not be removed.

## 3. Configure the environment

```bash
cp .env.example .env
```

Edit `.env`:

```env
MSSQL_SA_PASSWORD=RiadNova_Test123!
JWT_SECRET=a-random-string-of-at-least-32-characters
```

The development password `RiadNova_Test123!` is aligned with `appsettings.json` so `dotnet run` works immediately. If you change it, either update the connection string in `appsettings.json` or export `ConnectionStrings__Default`. In production, always use a different secret. Never commit `.env`.

## 4. Database and mail (Docker)

Start only the infrastructure:

```bash
docker compose up -d db mailpit
```

Wait for SQL Server to become healthy:

```bash
docker compose ps
```

Expected: `riadnova-db` shows `healthy`.

If port 1433 is already used locally, change the mapping in `docker-compose.yml` (`"14330:1433"`) and update the local connection string.

## 5. Run the web application

```bash
cd src/RiadNova.Web
dotnet run
```

- Website: http://localhost:5080
- Swagger: http://localhost:5080/swagger
- Mailpit: http://localhost:8025

On startup the app:

1. Applies EF Core migrations.
2. Seeds roles (`Admin`, `Receptionist`, `Customer`).
3. Seeds demo users, room types and 12 rooms.

Seeding retries 10 times (3 s apart) while SQL Server starts.

### Connection string

Local development uses `src/RiadNova.Web/appsettings.json`:

```
Server=localhost,1433;Database=RiadNova;User Id=sa;Password=<from .env>;TrustServerCertificate=True
```

In Docker Compose the host is `db` and the value is injected through `ConnectionStrings__Default`.

## 6. Run the WPF back-office (Windows)

```powershell
cd src\RiadNova.BackOffice.WPF
dotnet run
```

- Default API URL: `http://localhost:5080`
- Override: `set RIADNOVA_API_URL=http://192.168.1.10:5080` (PowerShell: `$env:RIADNOVA_API_URL="..."`)
- Login with `admin@riadnova.ma` / `Admin@123`.

Building WPF on Linux is possible (`EnableWindowsTargeting=true`) but running it is not.

## 7. Full stack in Docker

```bash
docker compose up --build
```

Services:

| Service | URL |
| --- | --- |
| Web | http://localhost:5080 |
| Swagger | http://localhost:5080/swagger |
| Mailpit | http://localhost:8025 |
| SQL Server | localhost:1433 |

Stop and keep data: `docker compose down`. Remove data too: `docker compose down -v`.

## 8. Migrations

```bash
# add a migration after changing entities/configurations
dotnet ef migrations add MyChange -p src/RiadNova.Infrastructure -s src/RiadNova.Web -o Persistence/Migrations

# apply manually (also happens at startup)
dotnet ef database update -p src/RiadNova.Infrastructure -s src/RiadNova.Web

# list / remove
dotnet ef migrations list -p src/RiadNova.Infrastructure -s src/RiadNova.Web
dotnet ef migrations remove -p src/RiadNova.Infrastructure -s src/RiadNova.Web
```

Install the tool once: `dotnet tool install --global dotnet-ef --version "10.*"`.

## 9. Tests

```bash
dotnet test
```

Covers: total price computation, overlap rejection, adjacent stays allowed, cancelled releases the room, email failure tolerated, invalid dates rejected, check-in marks room occupied.

## 10. API quick test (curl)

```bash
TOKEN=$(curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@riadnova.ma","password":"Admin@123"}' | jq -r .token)

curl -s http://localhost:5080/api/dashboard -H "Authorization: Bearer $TOKEN" | jq
curl -s "http://localhost:5080/api/reservations?page=1&pageSize=10" -H "Authorization: Bearer $TOKEN" | jq
```

## 11. Demo scenario

1. Open http://localhost:5080, register a new customer.
2. Book a room (check availability -> select -> confirm).
3. Check Mailpit: confirmation email received.
4. Download the PDF voucher (contains the QR code).
5. Login as admin in WPF: dashboard counts, reservation visible.
6. API: `PATCH /api/reservations/{id}/status` to `CheckedIn` -> room becomes `Occupied`.

## 12. Git workflow

```
main        <- stable, tagged deliveries
develop     <- integration
feature/*   <- one feature per branch
```

```bash
git checkout develop
git checkout -b feature/wpf-employees
# work...
git add . && git commit -m "feat(wpf): employees CRUD"
git push -u origin feature/wpf-employees
```

Then open a Pull Request into `develop`. Never push directly to `main`.

## 13. Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| `A network-related error ... SQL Server` | DB not started/healthy | `docker compose up -d db`, wait for healthy |
| `Login failed for user 'sa'` | password in `.env` differs from the one used when the volume was created | change `.env` back or `docker compose down -v` (deletes data) |
| `Jwt:Secret is not configured` | missing config | set `Jwt__Secret` or edit appsettings |
| Emails not arriving | expected in dev | open Mailpit http://localhost:8025 |
| WPF cannot connect | API not running / wrong URL | start Web, check `RIADNOVA_API_URL` |
| `The type or namespace 'Application' ...` in WPF | namespace clash | use `System.Windows.Application` (already fixed in App.xaml.cs) |
| Port 5080 busy | another process | `dotnet run --urls http://localhost:5090` and update WPF URL |
| `dotnet ef` not found | tool not installed | `dotnet tool install --global dotnet-ef --version "10.*"`, add `~/.dotnet/tools` to PATH |

## 14. Before delivering

```bash
dotnet build
dotnet test
docker compose up -d --build
```

- [ ] Website works: register, book, email, PDF.
- [ ] WPF works: login, dashboard loads.
- [ ] Swagger lists every endpoint.
- [ ] `.env` is not committed; `.env.example` is.
- [ ] `logs/` and `bin/obj` are ignored.
- [ ] README screenshots updated.
