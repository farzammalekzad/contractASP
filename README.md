# Contract Management MVP

An ASP.NET Core MVC application for principals, contracts, attachments, progress-payment statements and payment documents. The primary interface is Persian RTL Razor. Source reviewed on **2026-12-18**; deployment behavior is not independently verified.

## Stack

- .NET 10, ASP.NET Core MVC/Razor; nullable reference types enabled.
- EF Core SQL Server/Design 10.0.12; Negotiate Windows Authentication 10.0.16.
- Bootstrap RTL, Bootstrap Icons, Vazirmatn, Jalali datepicker and plain JavaScript.
- Swashbuckle 10.1.0; Swagger enabled in Development only.
- One project: `backend/ContractInvoice.Api/ContractInvoice.Api.csproj`; no SPA, solution file or automated test project found.

## Run locally

With the .NET 10 SDK and restored dependencies, from repository root:

```powershell
dotnet build backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore
dotnet run --project backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore
```

A separate `dotnet restore backend/ContractInvoice.Api/ContractInvoice.Api.csproj` is needed for a new checkout without packages; this audit did not restore/install packages. The HTTP launch profile uses `http://localhost:5266` and Development.

Configure `ConnectionStrings__DefaultConnection`, `FileStorage__ContractAttachmentsPath`, and `FileStorage__MaxFileSizeMB` for an approved environment. The checked-in upload maximum is 20 MB. Do not commit credentials or assume a checked-in connection/storage path is appropriate for another machine.

Protected screens also require working host/domain Negotiate authentication, the external `VpersonalTehranBushehr` personnel view, and UserPermissions data. No permission-management UI or provisioning migration for these objects was found. **The runtime EF model and migration snapshot differ**; do not assume applying the chain alone supplies a usable database, and never apply migrations without separate explicit target approval.

## Modules and behavior

- Contracts, invoices and payment documents have MVC CRUD. Principals have list/create/edit; attachments have upload/download.
- A payment document contains invoice allocations and/or direct contract allocations. It can span contracts. Legacy Payment is ignored by EF and its service is unregistered.
- Invoice allocation balances use approved amounts. Full previews require confirmation; edits/deletes reject stale document rowversions. Document aggregate writes are transactional.
- Contract deletion checks invoices/related contracts; invoice deletion checks allocations. A newer direct contract-allocation FK also blocks deletion, but the service lacks a friendly guard for that case.
- Payment deletion requires review and confirmation of the entire document. MVC writes use antiforgery validation.
- Dates are Jalali strings; money is IRR. Current zero-scale EF mappings and contract-allocation totals conflict with the approved two-decimal/six-independent-field specification; see the report before making changes.

## Authentication and permissions

Windows Authentication is implemented through Negotiate. The current Windows username is mapped to a personnel code through the SQL view; UserPermissions grants module access. Contracts, ProgressPayments and Payments MVC controllers have module policies. The Contract API, Principals and ContractAttachments do not; no fallback policy exists. Host login requirements are unverified and do not replace module permissions. No ASP.NET Identity/role-management system is implemented.

## Routes

Default route: `{controller=Home}/{action=Index}/{id?}`. Main areas: `/Contracts`, `/Principals`, `/ProgressPayments`, `/Payments`, and attachment actions. Secondary routes: `/api/Contract`, `/api/Test`, `/api/health`. Health is liveness only. The Contract API has known async, principal-mapping, authorization and serialization defects; it is not equivalent to MVC CRUD.

## Database and migrations

Contracts map to `dbo.Header`, invoices to `dbo.invoice`; payment document/allocation tables are active. Unique identifiers, row checks, restricted financial FKs and metadata cascade behavior are configured. [DATABASE.md](docs/DATABASE.md) records all ten migrations and their limitations. Applied migrations are immutable; database changes, data conversion and migration application require an approved plan.

## Development notes

Preserve MVC/Razor, Persian RTL, Jalali storage, explicit mapping, antiforgery and approved business rules. Audit metadata is partial: invoice creator/editor codes and timestamps, contract creator, attachment upload time; there is no comprehensive audit-event history.

The audit build **succeeded with 0 errors and 25 warnings**; JavaScript syntax check passed. No automated test suite was found or run, and no SQL/browser/concurrency verification was performed. Warnings include dependency advisories and nullable mappings; see [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md) for exact evidence.

Start with [SYSTEM_ARCHITECTURE.md](SYSTEM_ARCHITECTURE.md) for comprehensive documentation and [CODE_REVIEW_REPORT.md](backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md) for 29 prioritized findings. [PAYMENT_MODULE_ANALYSIS.md](PAYMENT_MODULE_ANALYSIS.md) remains the approved payment specification; its baseline descriptions are historical. Concise guides remain under [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [DOMAIN.md](docs/DOMAIN.md), [AI_CONTEXT.md](docs/AI_CONTEXT.md) and [ROADMAP.md](docs/ROADMAP.md).
