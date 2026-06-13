# Deckly

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | .NET 9 Web API |
| Database | Azure SQL (SQL Server) |
| ORM | Entity Framework Core 9 |
| Auth | JWT (JSON Web Tokens) |
| Frontend | React, TypeScript, Tailwind CSS |
| Hosting (API) | Azure App Service |
| Hosting (Frontend) | Azure Static Web Apps |
| CI/CD | GitHub Actions |
| Testing | xUnit, Moq, EF Core InMemory |

---

## Project Structure

```
deckly-reloaded/
├── Deckly.API/                  # ASP.NET Core Web API
│   ├── Controllers/             # HTTP request handlers
│   ├── DTOs/                    # Data Transfer Objects
│   └── Program.cs               # App config, DI registration, middleware
│
├── Deckly.Infrastructure/       # Data access and business logic
│   ├── Data/                    # EF Core DbContext
│   ├── Interfaces/              # Repository and service interfaces
│   ├── Migrations/              # EF Core database migrations
│   ├── Models/                  # Database entity models
│   ├── Repositories/            # EF Core repository implementations
│   └── Services/                # NaiveBayesService, TranslationService
│
├── Deckly.Tests/                # xUnit test project
│   ├── Repositories/            # Repository tests (EF InMemory)
│   └── Services/                # Service tests (Moq)
│
├── client/                      # React TypeScript frontend
│   ├── src/
│   │   ├── components/          # Reusable UI components
│   │   ├── pages/               # Page-level components
│   │   └── services/            # Axios API calls
│
├── docs/                        # Further documentation
│   ├── ARCHITECTURE.md          # Architectural decisions and patterns
│   ├── CI_CD.md                 # Pipeline and deployment documentation
│   └── BACKGROUND.md            # Project background and future plans
│
└── .github/
    └── workflows/
        └── deploy.yml           # CI/CD pipeline
```

---

## Git Flow

This project follows a simple two-branch workflow:

- **`main`** — production branch. Every push triggers the CI/CD pipeline, which builds, tests, and deploys to Azure automatically. Never push broken code directly to `main`.
- **`dev`** — development branch. All feature work happens here. When a feature is complete and tested locally, it is merged into `main` via a pull request.

### Typical workflow

```bash
# Start working on a feature
git checkout dev
git pull origin dev

# Make changes, commit regularly
git add .
git commit -m "Add card deletion endpoint"

# When ready to deploy
git checkout main
git merge dev
git push origin main
# CI/CD pipeline fires automatically
```

---

## Getting Started Locally

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)
- [SQL Server LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb) (comes with Visual Studio)
- [EF Core CLI tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet): `dotnet tool install --global dotnet-ef`

### 1. Clone the repo

```bash
git clone https://github.com/your-username/deckly-reloaded.git
cd deckly-reloaded
```

### 2. Set up environment variables

Create `Deckly.API/appsettings.Development.json` (this file is gitignored):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=Deckly;Trusted_Connection=True;"
  },
  "Jwt": {
    "Key": "your-secret-key-minimum-33-characters-long",
    "Issuer": "deckly-api",
    "Audience": "deckly-client",
    "ExpiryHours": 24
  }
}
```

> The JWT key must be at least 33 characters long.

### 3. Run database migrations

```bash
dotnet ef database update --project Deckly.Infrastructure --startup-project Deckly.API
```

### 4. Run the API

```bash
dotnet run --project Deckly.API/Deckly.API.csproj
```

The API will be available at `http://localhost:5240`.

### 5. Run the frontend

```bash
cd client
npm install
npm run dev
```

The frontend will be available at `http://localhost:5173`.

---

## Environment Variables

| Variable | Description |
|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Key` | Secret key for signing JWT tokens (min 33 chars) |
| `Jwt__Issuer` | JWT issuer identifier (e.g. `deckly-api`) |
| `Jwt__Audience` | JWT audience identifier (e.g. `deckly-client`) |
| `Jwt__ExpiryHours` | How long tokens are valid for (e.g. `24`) |

In production, these are set as Azure App Service Application Settings using double underscore `__` notation to map to nested JSON config keys.

---

## Running Tests

```bash
dotnet test
```

Repository tests use an EF Core InMemory database — no real database required. Controller tests use Moq to mock dependencies.

---

## Database Migrations

### Apply existing migrations

```bash
dotnet ef database update --project Deckly.Infrastructure --startup-project Deckly.API
```

### Add a new migration

```bash
dotnet ef migrations add MigrationName --project Deckly.Infrastructure --startup-project Deckly.API
```

### Drop the database (local dev only)

```bash
dotnet ef database drop --project Deckly.Infrastructure --startup-project Deckly.API
```
