# Exclusive E-Commerce Platform

A full-stack E-Commerce platform built with **ASP.NET Core 9 Web API** (Clean Architecture) and **Angular 17** (Standalone Components).

## Repository Structure

```text
Ecommerce/
├── APIs/      # ASP.NET Core 9 Backend (Clean Architecture, EF Core, JWT, Stripe, SignalR, Cloudinary)
└── Client/    # Angular 17 Customer Storefront (Standalone Components, RxJS, i18n, Stripe Elements)
```

| Folder | Description | Documentation |
|---|---|---|
| [`APIs/`](./APIs) | .NET 9 Web API (`EcommerceApi.sln`: Domain, Application, Infrastructure, Api) | [Solution](./APIs/EcommerceApi.sln) |
| [`Client/`](./Client) | Angular 17 frontend storefront deployed on Netlify | [Client README](./Client/README.md) |

---

## Quick Start

### 1. Backend (`APIs/`)

Prerequisites: **.NET 9 SDK**, **SQL Server**.

```bash
cd APIs
dotnet restore
```

Configure sensitive settings using **.NET User Secrets** (never commit real secrets to `appsettings.json`):

```bash
cd EcommerceApi.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\mssqllocaldb;Database=EcommerceDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "JwtSettings:SecretKey" "YOUR_32_PLUS_CHAR_SECRET_KEY"
dotnet user-secrets set "Email:SmtpUser" "YOUR_SMTP_EMAIL"
dotnet user-secrets set "Email:SmtpPassword" "YOUR_SMTP_APP_PASSWORD"
dotnet user-secrets set "Email:FromEmail" "YOUR_FROM_EMAIL"
dotnet user-secrets set "StripeSettings:PublishableKey" "pk_test_..."
dotnet user-secrets set "StripeSettings:SecretKey" "sk_test_..."
dotnet user-secrets set "Cloudinary:CloudName" "YOUR_CLOUD_NAME"
dotnet user-secrets set "Cloudinary:ApiKey" "YOUR_API_KEY"
dotnet user-secrets set "Cloudinary:ApiSecret" "YOUR_API_SECRET"
dotnet user-secrets set "GoogleAuth:ClientId" "YOUR_GOOGLE_CLIENT_ID"
```

Run the API:

```bash
dotnet run
```

- Swagger UI: `/swagger`
- Scalar API Reference (Development): `/scalar/v1`

### 2. Frontend (`Client/`)

Prerequisites: **Node.js ≥ 18**, **Angular CLI ≥ 17**.

```bash
cd Client
npm install
npm start
```

See [`Client/README.md`](./Client/README.md) for full frontend documentation, architecture, and deployment details.

