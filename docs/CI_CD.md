# CI/CD and Deployment

## Overview

Every push to `main` triggers a GitHub Actions pipeline that builds, tests, and deploys the API to Azure automatically. No manual deployments.

---

## Pipeline Walkthrough

The pipeline is defined in `.github/workflows/deploy.yml`.

### Trigger

```yaml
on:
  push:
    branches:
      - main
```

Only pushes to `main` trigger a deployment. Development work happens on `dev` and is merged to `main` when ready.

### Steps

**1. Checkout** — pulls the latest code onto a fresh Ubuntu virtual machine provided by GitHub.

**2. Setup .NET 9** — installs the .NET 9 runtime on the VM.

**3. Restore** — downloads all NuGet package dependencies.

**4. Build** — compiles the solution in Release mode. Fails fast if there are any compilation errors.

**5. Test** — runs the full xUnit test suite. If any test fails, the pipeline stops here and the deployment never happens. Broken code cannot reach production.

**6. Publish** — produces a Linux-optimised release build targeting `linux-x64`.

**7. Zip** — packages the publish output into a zip file ready for deployment.

**8. Deploy** — pushes the zip to Azure App Service using the `azure/webapps-deploy` action, authenticated via a publish profile stored as a GitHub secret.

---

## Azure Infrastructure

| Resource | Name | Purpose |
|---|---|---|
| Resource Group | `deckly-rg` | Container for all Deckly resources |
| SQL Server | `deckly-sql-server` | Hosts the Azure SQL database |
| SQL Database | `deckly-db` | Application database |
| App Service | `deckly-api` | Hosts the .NET API |
| Static Web App | *(frontend)* | Hosts the React frontend |

---

## Secrets Management

No secrets are committed to the repository. The following are managed as Azure App Service Application Settings (set via the Azure Portal):

| Setting | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | Azure SQL connection string |
| `Jwt__Key` | JWT signing key |
| `Jwt__Issuer` | JWT issuer |
| `Jwt__Audience` | JWT audience |
| `Jwt__ExpiryHours` | Token expiry duration |

Azure App Service Application Settings override `appsettings.json` at runtime. The production JWT key is never in the codebase — only in Azure.

The GitHub Actions deployment credential is stored as a repository secret (`AZURE_PUBLISH_PROFILE`) containing the Azure publish profile. It is never logged or exposed.

---

## Setting Up Azure From Scratch

If you want to deploy your own instance:

### 1. Create a resource group

```bash
az group create --name deckly-rg --location westeurope
```

### 2. Create an Azure SQL server and database

Do this via the Azure Portal — search for SQL databases, create new, and create a new server at the same time. Use SQL authentication and note your admin username and password.

### 3. Set firewall rules

In the Azure Portal, go to your SQL server → Networking → enable public access and add your client IP. Also enable "Allow Azure services to access this server".

### 4. Run migrations against Azure SQL

Temporarily update `appsettings.Development.json` with the Azure connection string, then:

```bash
dotnet ef database update --project Deckly.Infrastructure --startup-project Deckly.API
```

Then revert to your local connection string.

### 5. Create an App Service

In the Azure Portal, create a Web App with:
- Runtime: .NET 9
- OS: Linux
- Pricing: Free F1 (for demo) or Basic B1 (for production)

### 6. Set Application Settings

In the App Service → Environment variables, add all the settings listed in the Secrets Management table above.

### 7. Download the publish profile

App Service → Overview → Download publish profile. Add the contents as a GitHub secret named `AZURE_PUBLISH_PROFILE`.

### 8. Push to main

The pipeline fires automatically and deploys to Azure.
