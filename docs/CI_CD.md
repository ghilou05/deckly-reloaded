# CI/CD and Deployment

## Overview

Every push to `main` triggers a GitHub Actions pipeline that builds, tests, and deploys the API and front end to Azure automatically. No manual deployments.

---

## Pipeline Walkthrough

The pipeline consists of two yaml files, both located in .github\workflows:

| File | Purpose |
|---|---|---|
| deploy.yml | Builds and deploys the back end (i.e. Deckly.API, Deckly.Infrastructure, Deckly.Tests) |
| azure-static-web-apps... .yml | Auto generated yaml file by Azure, builds and deploys the front end (i.e. client/) |

### Trigger

```yaml
on:
  push:
    branches:
      - main
```

Only pushes to `main` trigger a deployment. Development work happens on `dev` and is merged to `main` when ready.

### Steps deploy.yml executes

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
