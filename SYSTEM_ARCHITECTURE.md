# System architecture

Source review date: **2026-12-18**, baseline `33d93e2`. This document describes the inspected implementation, not an independently inspected deployment. See [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md) for build/deployment evidence, [AGENTS.md](AGENTS.md) for development instructions, [CODE_REVIEW_REPORT.md](backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md) for findings with source lines, and [PAYMENT_MODULE_ANALYSIS.md](PAYMENT_MODULE_ANALYSIS.md) for approved payment rules. Where source conflicts with those rules, this document describes the conflict without approving a rule change.

## Application and solution structure

The application is a single .NET 10 ASP.NET Core Web project at `backend/ContractInvoice.Api/ContractInvoice.Api.csproj`. No solution file, separate domain/data assemblies, SPA, or frontend application project was found. Despite its Api name, the primary experience is server-rendered Persian RTL MVC/Razor.

| Location | Responsibility |
| --- | --- |
| `Program.cs` | DI, SQL Server, Negotiate authentication, module authorization, Data Protection, routing, static files, Development Swagger, liveness. |
| `Controllers/` | HTTP binding, explicit mapping, validation responses, view selection, redirects, support JSON and secondary APIs. |
| `DTOs/` | Form/API input contracts; payment inputs include both allocation collections, review state and concurrency values. |
| `ViewModels/` | Payment form/list/details/delete and invoice history display contracts. |
| `Model/` | Business entities, personnel/permission records, AllocationType, retained inactive Payment source. |
| `Services/`, `Interfaces/` | Business validation/persistence, storage, current-user lookup, authorization policies; some interface namespaces differ from folder location. |
| `Data/AppDbContext.cs` | Runtime model, mappings, indexes, precision, checks, relationships and delete behavior. |
| `Migrations/` | Ten migrations, generated designers, snapshot; these do not fully match the runtime model. |
| `Views/`, `wwwroot/` | Razor forms/partials/layout; Bootstrap RTL, icons, fonts, Jalali datepicker, custom CSS and plain JavaScript. |
| Settings and `Properties/` | Environment configuration and local HTTP launch profile. |
| Root documents, `docs/` | Current architecture/status, approved specification, concise module guides and review report. |

Direct NuGet references: Negotiate 10.0.16, EF Core SQL Server/Design 10.0.12, Swashbuckle SwaggerGen/SwaggerUI 10.1.0. Nullable references and implicit usings are enabled. Root package.json declares a git package but no frontend build/test scripts. Shared validation scripts load from CDNs; most other UI assets are local. These version statements describe checked-in references, not an assertion that dependencies are current or safe.

## Layers, dependencies, and request flow

```text
Browser -> routing -> Negotiate -> endpoint authorization (where declared)
        -> MVC/API input binding and validation -> service -> EF Core -> SQL Server
        <- Razor/display model, redirect, structured result, or JSON
Attachments: controller -> EF metadata + storage service -> filesystem
```

Layers are logical boundaries within one assembly. Controllers primarily use services. ContractAttachmentsController directly accesses AppDbContext and delegates files to ContractAttachmentStorageService. Payment query services return some display records. No repository layer, messaging bus, background processor, or distributed cache is established.

DI uses scoped AppDbContext, ContractService, PrincipalService, storage service, IProgressPaymentService, IPaymentDocumentService, ICurrentUserService, IPermissionService and authorization handler; the dynamic policy provider is singleton. Payment operations and invoice writes create fresh contexts from the configured DbContextOptions. Legacy IPaymentService/PaymentService is not registered, and EF ignores Payment and the old invoice navigation.

The default route is `{controller=Home}/{action=Index}/{id?}`. Attribute-routed `/api/Contract` is a secondary contract API, `/api/Test` is a greeting, and `/api/health` is static liveness. Swagger is enabled only in Development. No startup migration application occurs.

## Domain and persistence

| Parent | Dependent | Current runtime mapping and deletion |
| --- | --- | --- |
| Principal | Contract | Nullable PrincipalId in current entity; service requires an active principal; restricted FK. Snapshot still has required PrincipalId. |
| Contract (`dbo.Header`) | ProgressPayment (`dbo.invoice`) | Required ContractId; restricted deletion. |
| Contract | ContractAttachment | Required ContractId; metadata cascades; physical files do not. |
| PaymentDocument | PaymentAllocation | Required document FK; restricted deletion; service deletes aggregate explicitly. |
| ProgressPayment | PaymentAllocation | Required invoice FK; restricted deletion. |
| PaymentDocument | PaymentContractAllocation | Required document FK; restricted deletion. |
| Contract | PaymentContractAllocation | Required contract FK; restricted deletion. |

```mermaid
erDiagram
    Principal o|--o{ Contract : "runtime optional FK; service required"
    Contract ||--o{ ProgressPayment : contains
    Contract ||--o{ ContractAttachment : has
    ProgressPayment ||--o{ PaymentAllocation : receives
    PaymentDocument ||--o{ PaymentAllocation : contains
    PaymentDocument ||--o{ PaymentContractAllocation : contains
    Contract ||--o{ PaymentContractAllocation : receives
```

A saved document must have at least one invoice or contract allocation in the current service. The diagram does not encode that either/or aggregate rule. This differs from the original approved invoice-allocation-only design.

ContractNo and PaymentReferenceNo have unique indexes. Invoice `(ContractId, PaymentNo)`, invoice allocation `(PaymentDocumentId, ProgressPaymentId)`, and direct allocation `(PaymentDocumentId, ContractId)` are unique. Principal-name uniqueness is checked only in the service. Related contract numbers are service-validated strings, not a configured self-FK. Contract PrincipalName and invoice Header_ContractNo are denormalized display/reference fields.

Invoices retain explicit legacy columns: No, Type, InvoiceStartDte, InvoiceEndDte, OceRequestLetterNo/Date, PrincipalApprovedLetterNo/Date, RequestPrice, ApprovedPrice and Header_ContractNo. Contract numbers permit 50 characters but the duplicated invoice field permits only 30, an identified mismatch.

**Money conflict:** current AppDbContext configures decimal(19,0) for contract, invoice and payment amounts. PaymentPersistence still validates decimal(18,2), the approved specification requires two decimals without rounding, and the snapshot retains decimal(18,2) outside contract amounts. Do not treat integer storage as an approved rule or assume the deployed schema matches either source representation. Payment amounts are IRR, never implicitly Toman.

Business dates remain Jalali strings. PaymentDocumentService validates them with PersianCalendar and normalizes Persian/Arabic digits. Contract/invoice date validation is less complete. Technical upload and invoice audit timestamps use UTC DateTime.

## Payment persistence and concurrency architecture

PaymentDocumentService owns aggregate create/edit/delete and PaymentServiceResult errors. PaymentPersistence centralizes money checks, grouped invoice allocation totals, SQL failure classification and parameterized locks. Transactions use ReadCommitted. Document edit/delete locks the header and checks the submitted rowversion before locking affected invoices in ascending ID order. Edits lock the union of old/proposed invoice targets. Invoice writes lock the invoice without later taking document locks. Header updates advance rowversion even for detail-only edits.

Full previews use purpose-specific Data Protection, a 30-minute expiry, invoice identity, amount, and edit document/version binding. Saving a new/reselected Full amount requires explicit confirmation and matching fresh available balance. Unchanged Full rows preserve their saved amounts. Partial values must be positive and no greater than availability. Approval cannot be cleared/reduced below allocated totals, and invoice identity/deletion is protected while allocations exist. These controls need real SQL Server concurrency verification.

Current payment documents have two directions: receipt from principal (`دریافت از کارفرما`) requires INCOME contracts; payment to contractor (`پرداخت به پیمانکار`) requires COST contracts. INTERNAL contracts are rejected. Invoice rows carry VatReceivable, RadiationAllowance and ForeignMission, excluded from invoice balance. Contract rows carry GoodPerformance, InsuranceDeposit and ObligationsDeposit; their sum consumes document total. Current totals are:

```text
Invoice remaining = ApprovedAmount - sum(invoice AllocatedAmount)
Document allocated = sum(invoice AllocatedAmount)
                   + sum(contract GoodPerformance + InsuranceDeposit + ObligationsDeposit)
Document unallocated = TotalAmount - Document allocated
```

The direct-contract structure, changed totals and contract-only documents conflict with the approved payment specification; no superseding approval was found. The audit does not resolve that conflict. Stored balances are not duplicated as summary columns.

## Frontend architecture

The shared layout uses `lang="fa" dir="rtl"`, Bootstrap RTL, icons, Vazirmatn/custom CSS, navigation and Jalali datepicker with Latin-digit date output. No SPA runtime exists. Contract and invoice lists use confirmation modals; payment deletion uses a full document review with explicit confirmation and rowversion.

Payment forms use Input-prefixed DTOs, `_Form`, `_Allocation`, `_ContractAllocation` and `_Document` partials. JavaScript manages row identities, filtering, previews, confirmation resets, duplicate invoice selection and advisory totals. Server responses format money as decimal strings and final persistence recalculates using C# decimal. However, the newer contract-row advisory total uses JavaScript Number, causing precision/preview discrepancies; it is not the final saved authority. Invalid contract-row number inputs are not fully ModelState-aware.

Payment lists are paged (100 default, maximum 200), but their search only filters the loaded DOM page. Other lists largely load all records. Payment forms issue per-row history/preview queries; the detail query includes two sibling collections. These are scalability risks pending measurement. Some invoice list/delete displays still use N0 while payment/detail views use N2.

## Authentication, authorization, validation, and diagnostics

Windows Authentication is implemented through `AddAuthentication(...).AddNegotiate()`, UseAuthentication and UseAuthorization. CurrentUserService strips the domain from Identity.Name and looks up NetworkUserName in the keyless `VpersonalTehranBushehr` SQL view, returning HrmPersonelCode/FullName. PermissionService requires a personnel code and an allowed UserPermissions row for the requested module. No Identity membership system or role hierarchy is present.

| Endpoint group | Application authorization |
| --- | --- |
| Contracts MVC | `Module:Contracts` |
| ProgressPayments MVC | `Module:ProgressPayments` |
| Payments MVC, including JSON helpers | `Module:Payments` |
| Home/TestPermission | Authenticated user; probes Contracts permission |
| Contract API, Principals, ContractAttachments | No authorization attribute/fallback enforcement |
| Home/Index, api/Test, api/health, static assets | No declared endpoint access restriction |

A host may additionally require login, but that was not verified and does not replace module permissions. No permission-management UI, seed/bootstrap mechanism, or checked-in personnel-view DDL exists. Current runtime UserPermissions is absent from migrations/snapshot. Identity uniqueness, grant/deny semantics, provisioning and endpoint coverage need review. Antiforgery and Data Protection are not access control.

Most main MVC writes map DTOs explicitly and validate antiforgery tokens. Principal create binds an entity graph directly. The secondary contract API omits PrincipalId and does not await asynchronous creation, so it is not equivalent to MVC CRUD. Its entity responses may contain attachment cycles.

Invoice create/edit derives audit identity on the server and writes timestamps. Contracts record creator personnel code only; payments/principals have no comparable audit metadata. Uploads record time but not user. No comprehensive immutable audit trail exists. This does not revoke the approved development payment hard-delete policy.

Payment failures log warnings and return safe structured errors. Other modules use ModelState/TempData and expected exceptions, with uneven unexpected-error handling/logging. No global exception middleware/error page is configured. Liveness does not verify SQL, permissions or storage readiness.

## Migration and deployment boundaries

The checked-in chain runs from `20261025191908_InitialContractInvoiceSchema` through `20261209094951_UpdateHeaderTable`. See [database guide](docs/DATABASE.md) for all ten migrations and data-impact concerns. The chain does not provision every current runtime dependency; model/snapshot drift is an open finding, not proof of actual database drift.

Applied migrations remain immutable. Generate/review targeted forward migrations only for approved changes; application requires separate explicit target approval. The legacy payment replacement drops Payments, the contract-allocation migration drops three financial columns without transfer, and the Header migration changes contract money scale. A Down operation cannot recover discarded values. No migration/database command was executed by this audit.

Historical Development deployment/manual-success reports are preserved in DEVELOPMENT_STATUS and do not verify newer migrations, Windows-auth deployment, production schema, SQL isolation, external view ownership, backups, TLS/proxy configuration, file durability or Data Protection key sharing.

## Configuration, build and execution

From repository root, with the .NET 10 SDK and existing restored packages:

```powershell
dotnet build backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore
node --check backend/ContractInvoice.Api/wwwroot/js/payment-document.js
dotnet run --project backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore
```

If dependencies are missing, restore is a separate setup operation. The audit installed/restored nothing. Configure `ConnectionStrings__DefaultConnection`, `FileStorage__ContractAttachmentsPath`, and a positive `FileStorage__MaxFileSizeMB` through approved environment settings; checked-in maximum is 20 MB. The HTTP profile uses localhost:5266 and Development. Running authenticated modules also needs host/domain Negotiate support, the personnel view, permission table/grants and a compatible schema. Do not publish connection values or credentials, and do not automatically apply migrations to make startup succeed.

## Future work versus current architecture

The current build succeeds with warnings; there is no automated test suite. Priority work is endpoint authorization, schema/precision/rule reconciliation, safe migration review, API corrections, dependency remediation and real SQL Server tests. Audit design, error handling, storage lifecycle, validation consistency, performance measurement and operational hardening remain separate approved tasks. See the review report for severity, confidence and exact source references; no fixes were implemented in this documentation pass.
