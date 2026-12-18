# Architecture

Reviewed 2026-12-18. This is a concise guide; [SYSTEM_ARCHITECTURE.md](../SYSTEM_ARCHITECTURE.md) owns the comprehensive architecture and [the review report](../backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md) records defects and uncertainty.

## Application shape

One .NET 10 MVC/Razor project, with EF Core SQL Server, scoped application services, Data Protection, Negotiate authentication and dynamic module authorization. No SPA or separate frontend build. Swagger is Development-only. No application global exception handler or automatic migration execution is configured.

```text
HTTP -> routing/authentication/declared authorization -> controller -> input validation
     -> service -> EF Core -> SQL Server -> view/display model, redirect or JSON
Attachments -> controller/metadata context + storage service/filesystem
```

MVC controllers are Home, Contracts, Principals, ProgressPayments, Payments and ContractAttachments. Contract and Test are secondary attribute-routed APIs; api/health is static liveness. Main MVC mutations use antiforgery. ContractAttachments accesses EF directly; it is an existing boundary, not a reason to introduce a repository layer incidentally.

## Services, data, and validation

ContractService, PrincipalService, storage, IProgressPaymentService and IPaymentDocumentService are scoped. Payment/invoice mutation methods use fresh contexts and explicit transactions. PaymentService/IPaymentService remain inactive. PaymentPersistence coordinates ordered invoice/header locks, validates money and classifies expected SQL failures. DTOs and payment display records are separate from entities in the main workflows; Principal create binds an entity graph directly, an identified risk.

CurrentUserService maps Windows Identity.Name to the keyless personnel view. PermissionService queries UserPermissions; ModulePermissionPolicyProvider/Handler enforce Module:Contracts, Module:ProgressPayments and Module:Payments. There is no fallback policy, role UI or permission administrator. Principals, ContractAttachments and Contract API lack module enforcement.

AppDbContext maps principals, dbo.Header contracts, dbo.invoice statements, attachments, PaymentDocuments, PaymentAllocations, PaymentContractAllocations, the personnel view and UserPermissions. Runtime monetary precision/nullability and identity entities differ from the migration snapshot. Approved payment precision remains decimal(18,2); current zero-scale mappings are a conflict, not a new approved standard.

## MVC versus API mapping

MVC contract create awaits the asynchronous service and maps PrincipalId. API POST returns the Task without awaiting it and uses Task.Id as its route ID; API POST/PUT omit PrincipalId despite service validation requiring an active principal. API GET by ID returns the tracked entity/attachment graph, risking JSON cycles. API DELETE catches expected InvalidOperationException but not the newer direct-allocation FK failure. Review these as specific defects, not an intentional three-field API contract.

## UI conventions and delete flow

The shared layout preserves Persian RTL, local Bootstrap/icons/font/custom CSS and Jalali datepicker; shared jQuery validation loads from CDNs. Sidebar visibility is not permission enforcement. Lists/details/forms use existing cards, compact sections and validation feedback. Contract/invoice deletes normally use modal POSTs and TempData; payments use a full aggregate review page with confirmation and RowVersion.

Payment partials cover header, invoice rows, contract rows and document display. Support endpoints return decimal strings, while saved totals are recalculated on the server. New contract advisory sums use Number in JavaScript and can disagree with decimal save validation. Payment lists are paged but filters are page-local; other module lists are mostly unbounded. See the report for invalid-input preservation, precision and query concerns.

## Audit and diagnostics

Invoices record server-derived creator/editor personnel codes and UTC timestamps; contracts only creator code; attachments only upload time. There is no full audit history. Payment persistence logs warnings and returns structured failures; other exception paths are inconsistent. Authentication, schema provisioning, TLS/proxy configuration, storage durability and concurrency remain deployment/test concerns, not proven by a successful build.
