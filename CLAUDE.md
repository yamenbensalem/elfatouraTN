# CLAUDE.md

> **Commun** (rules `socle-*`, skills et agents communs, `stack/`, `LESSONS.md`, décisions transverses) : `../Claude_Agents/`, chargé automatiquement (décision 0003). Ce projet ne contient que son spécifique ; ici, `stack/…` désigne `../Claude_Agents/stack/…`.

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository shape

This is a **monorepo of independent projects**, not a single application. Each top-level
directory is its own codebase with its own stack, its own build, and (in most cases) its own
`CLAUDE.md`. There is no shared build system and no shared package manager workspace — treat
each one in isolation and `cd` into it before running any command.

**One exception to that isolation:** `Web_GestCom` and `GestCom_Desktop` both reference
`GestCommercial/Web_GestCom.Core` (entities, `AppDbContext`, services, registered through
`AddGestComServices`). Any change to Core requires running both test suites.

Before working in a sub-project, check whether it has its own `CLAUDE.md` and read that first —
it is more specific and takes precedence over the generic notes below.

| Path | Stack | Status | Own CLAUDE.md? |
|---|---|---|---|
| `GestCommercial/Web_GestCom/` | Blazor Server, .NET 8, EF Core, SQL Server | **Active** — deployed to `https://gestioncom.tijaraflow.fr/` | ✅ [Web_GestCom/CLAUDE.md](GestCommercial/Web_GestCom/CLAUDE.md) |
| `GestCommercial/GestCom_Desktop/` | WinForms, .NET 8, EF Core, SQL Server | **Active** — licensed desktop app installed on customer PCs | ❌ (see [DEPLOY.md](GestCommercial/GestCom_Desktop/deploy/DEPLOY.md)) |
| `gestCom/` | ASP.NET Core Web API, .NET 8, Clean Architecture (Domain/Application/Infrastructure/WebAPI/Shared), MediatR/CQRS, Angular frontend | In-progress rewrite of the legacy WinForms app | ❌ (see `LEGACY_T4C_REWORK_PLAYBOOK.md`, `ARCHITECTURE_DIAGRAM.md` in that folder) |
| `ClaudePrjt/TunisianEInvoice/` | ASP.NET Core 9 Web API, Clean Architecture, EF Core + SQL Server, QuestPDF, QRCoder, TTN SOAP client | Tunisian e-invoice (El Fatoora / TTN) backend | ❌ (see root [README.md](README.md), [Schema.md](Schema.md)) |
| `ClaudePrjt/einvoice-frontend/` | Angular 20 | Frontend for `TunisianEInvoice` above | ❌ |
| `Compta/`, `InvoiceApp/`, `Paie/` | — | **Empty placeholders** for future modules (accounting, generic invoicing, payroll) | — |

`GestCommercial/CLAUDE.md` only orients within that folder. `GestCommercial/.claude/CLAUDE.md` is an
unfilled generic template (strict Clean Architecture) that does not describe this code — **ignore
it** and use [GestCommercial/Web_GestCom/CLAUDE.md](GestCommercial/Web_GestCom/CLAUDE.md).

The legacy WinForms original (raw ODBC/Access, no ORM, French UI) is not present in this repo,
but both `GestCommercial/Web_GestCom/` and `gestCom/` are rewrites of it — they model the
same commercial-management domain (clients, produits, factures, bons de livraison/réception,
devis, commandes) with different architectures. Don't assume changes in one apply to the other.

## Domain language (French)

All three commercial-management projects (`Web_GestCom`, `GestCom_Desktop`, `gestCom`) use French domain
terms throughout entities, UI, and DB:

| French | English |
|---|---|
| Facture | Invoice |
| Devis | Quote |
| Bon de livraison | Delivery note |
| Bon de réception | Receiving note |
| Commande (Vente/Achat) | Order (Sales/Purchase) |
| Fournisseur | Supplier |
| Client | Customer |
| Règlement | Payment |
| Retenue (à la source) | Tax withholding |
| TVA | VAT |
| Remise | Discount |
| Avoir | Credit note |
| Timbre fiscal | Fiscal stamp |

## Build & run per sub-project

### GestCommercial/Web_GestCom (active Blazor app)
```bash
cd GestCommercial/Web_GestCom
dotnet restore Web_GestCom.sln
dotnet run --project Web_GestCom.csproj --launch-profile http   # http://localhost:5087
dotnet test ../Web_GestCom.Tests
```
Default login: `admin` / `admin123` at `/compte/connexion`. Full architecture details, document
numbering conventions, stock/payment logic, and testing conventions are in its own
[CLAUDE.md](GestCommercial/Web_GestCom/CLAUDE.md) — read that before making changes here.

Docker/VPS deployment for this app lives in `GestCommercial/Web_GestCom/deploy/prod/` (see
`DEPLOY.md` there) and follows the shared OVH VPS Docker conventions in the user's global
instructions (nginx-proxy + acme-companion already running on the VPS; never redefine them,
always declare networks as `external: true` except in `docker-compose.infra.yml`).

### GestCommercial/GestCom_Desktop (WinForms, Windows only)
```bash
cd GestCommercial
dotnet build GestCom_Desktop.sln
dotnet test GestCom_Desktop.Tests
dotnet test GestCom_Desktop.Tests --filter "FullyQualifiedName~ClassName"   # single class
```
- `LicenseGate` runs before `AppHost.Initialize()`: without a valid licence, no database or login.
- `Session/` replaces the web app's claims-based user/tenant services; forms open one DI scope per
  operation (`AppHost.CreateScope()`).
- The customer database schema comes from Web_GestCom's own startup migrations: after a schema
  change, rerun `GestCom_Desktop/deploy/sql/prepare-template-database.ps1`.
- `GestCom_Desktop/deploy/keys/` (licence private key) and `deploy/mapping-archive/` must never be
  committed or shipped to a customer.

### gestCom (Clean Architecture rewrite, WebAPI + Angular)
```bash
cd gestCom
dotnet build GestCom.sln
dotnet run --project src/GestCom.WebAPI   # http://localhost:5000, Swagger at root in development
cd frontend && npm install && npm start
```
Projects: `GestCom.Domain`, `GestCom.Application`, `GestCom.Infrastructure`, `GestCom.WebAPI`,
`GestCom.Shared` (dependencies flow inward: WebAPI → Application → Domain, Infrastructure
implements Domain interfaces). See `gestCom/ARCHITECTURE_DIAGRAM.md` and
`gestCom/LEGACY_T4C_REWORK_PLAYBOOK.md` for the rationale and migration plan from the legacy app.
The API applies EF migrations at startup. Tenancy is a query filter on `CodeEntreprise`, which is
skipped when no tenant is set. There is no .NET test project.

### ClaudePrjt/TunisianEInvoice (e-invoice backend)
```bash
cd ClaudePrjt/TunisianEInvoice
dotnet restore TunisianEInvoice.sln
dotnet run --project src/TunisianEInvoice.API   # http://localhost:5230
dotnet test tests/TunisianEInvoice.UnitTests
dotnet test tests/TunisianEInvoice.IntegrationTests
```
Projects: `TunisianEInvoice.Domain`, `.Application`, `.Infrastructure`, `.API`. Key pieces:
`QrCodeService` (El Fatoora QR format `MF|NumFac|Date|TotalTTC`), `PdfGeneratorService`
(QuestPDF), `TtnService` (SOAP client for TTN invoice submission/validation), `EInvoiceDbContext`
(EF Core / SQL Server). See root [README.md](README.md) for the API surface and
[Schema.md](Schema.md) for the entity relationships (Enterprises → Users/Products,
Clients → InvoiceRecords). Both test projects contain only an empty template test: a passing run
proves nothing.

### ClaudePrjt/einvoice-frontend (Angular 20)
```bash
cd ClaudePrjt/einvoice-frontend
npm install
npm start   # http://localhost:4200
```

## VPS deployment conventions (applies to any Dockerized sub-project)

When generating deployment scripts, Dockerfiles, or docker-compose files targeting the shared
OVH VPS (`vps-bf0b3440.vps.ovh.net`), follow the global rules already codified in the user's
`~/.claude/CLAUDE.md`: `nginx-proxy` + `nginx-letsencrypt` are pre-existing global containers
owning ports 80/443 — never recreate them; app-level compose files declare their network as
`external: true`; only `docker-compose.infra.yml` defines the network itself; in
vhosts use `proxy_set_header Upgrade $http_upgrade;` with the literal
`proxy_set_header Connection "upgrade";` (never `$connection_upgrade` or `$http_upgrade` as the
`Connection` value: SignalR would break or silently fall back to long-polling); inject vhost files via
`docker cp` + `docker kill --signal=HUP nginx-proxy`. `GestCommercial/Web_GestCom/deploy/prod/`
is the reference implementation of these conventions in this repo.
