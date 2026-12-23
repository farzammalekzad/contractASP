# Code Review Report

Audit date: **2026-12-18**. Source baseline: commit `33d93e2` (working tree initially clean). Scope: static repository audit and Markdown changes only. Paths in findings are relative to `backend/ContractInvoice.Api/` unless explicitly prefixed with `../../`. Line numbers refer to the unchanged source at this baseline.

Follow-up status for R02 is recorded below. The original audit observations remain as historical evidence; follow-up validation does not establish production deployment status.

## 1. Executive Summary

The application is a single .NET 10 MVC/Razor application with SQL Server persistence and a Persian RTL interface. Windows Authentication **is implemented** through Negotiate, with database-backed module permissions on three MVC controllers. The older documentation's statement that authentication is absent is incorrect for this checkout.

The payment workflow has useful transactional, locking, preview-confirmation, and rowversion protections. However, authorization is incomplete across alternate endpoints, the runtime EF model differs from the migration snapshot, and current monetary mappings conflict with the approved two-decimal policy. New contract-level allocations also change the approved six-field accounting semantics. These conflicts require explicit resolution, not silent documentation approval of changed requirements.

This report records **29 findings: 0 Critical, 10 High, 15 Medium, 3 Low, and 1 Improvement**. Severity reflects consequence and exposure, not coding style. No compromise, production data loss, or deployment-wide anonymity was demonstrated. The no-restore build succeeded after an approved retry outside the failing sandbox: **0 errors and 25 warnings**. No automated test pass is claimed.

## 2. Project Overview

The application manages principals, contracts, attachments, progress-payment statements, payment documents, and two allocation collections. Authentication maps a Windows username to personnel data in `VpersonalTehranBushehr`; authorization queries `UserPermissions`. There is no Identity account system, role editor, permission administration screen, or general audit-event store in the inspected source.

See [System architecture](../../SYSTEM_ARCHITECTURE.md), [Development status](../../DEVELOPMENT_STATUS.md), and the [approved payment specification](../../PAYMENT_MODULE_ANALYSIS.md). Existing comprehensive architecture documentation is retained and updated; a duplicate `PROJECT_DOCUMENTATION.md` is unnecessary.

## 3. Current Architecture

Requests normally follow controller -> DTO/model validation -> service -> EF Core -> SQL Server. These are logical layers in one assembly. Attachment metadata is accessed directly by its controller, while file storage is delegated to a storage service. Contract and principal services use the request-scoped context; payment and progress-payment writes create a fresh context and transaction.

Startup registers Negotiate, a dynamic `Module:` policy provider, a permission handler, current-user and permission services, business services, SQL Server, Data Protection, MVC, and Swagger. Authentication and authorization middleware are ordered after routing. There is no fallback authorization policy, automatic migration execution, configured global exception handler, or application HTTPS redirection/HSTS. Hosting controls remain unverified.

Payment transactions use ReadCommitted, parameterized `UPDLOCK, HOLDLOCK` reads, document-first locking for edits/deletes, ascending invoice locks, and header rowversion checks. Full previews are protected for 30 minutes and bound to the invoice, amount, and edit document/version. These mechanisms were reviewed statically, not proven under competing SQL Server sessions.

## 4. Solution and Project Structure

| Location | Responsibility |
| --- | --- |
| `ContractInvoice.Api.csproj`, `Program.cs` | Single net10.0 web project and composition root; no solution file or second application project found. |
| `Controllers/` | Eight controllers: Home, Contracts, Contract API, Principals, ProgressPayments, Payments, ContractAttachments, Test. |
| `Services/`, `Interfaces/` | Business rules, persistence, Windows-personnel mapping, permission policies, storage, and retained inactive payment service. |
| `Model/`, `DTOs/`, `ViewModels/` | EF entities, form/API inputs, payment display contracts. |
| `Data/`, `Migrations/` | Runtime EF model, ten migration classes, designers, snapshot. |
| `Views/`, `wwwroot/` | Razor forms/lists/details, shared RTL layout, plain payment JavaScript, CSS, vendored UI assets. |
| `appsettings*.json`, `Properties/launchSettings.json` | Logging, SQL connection, file storage, HTTP Development launch profile. Connection values are not reproduced. |
| Repository root, `docs/` | Ten existing first-party Markdown documents, package manifest/lock; no established npm application scripts or CI test pipeline. |

Inventory and review covered all first-party module folders, controller/service contracts, entities, input contracts, startup/configuration, migration operations and model metadata, Razor binding/validation/navigation, and custom payment JavaScript. Generated designers were inspected for schema metadata; vendored/minified libraries, fonts, generated build outputs, and dependency internals were not subjected to a line-by-line security audit. No database or running browser session was inspected.

## 5. Key Implemented Features

- Contract MVC CRUD, active-principal selection, immutable contract numbers, Persian/display-to-English/storage contract types, related-contract rules, and server-derived creator personnel code.
- Principal list/create/edit; no principal deletion workflow.
- Attachment upload/download with 20 MB configured maximum, extension allowlist, generated filenames, containment checks, SQL metadata, and filesystem storage.
- Progress-payment CRUD, four Persian types, advance number zero, approval-based status, creator/editor timestamps and personnel codes, and allocation-aware mutation/deletion guards.
- Payment document CRUD with unique references, Jalali date validation, Full/Partial allocations, independent invoice ancillary fields, direct contract allocations, transactional deletion, previews, confirmation, and stale-version rejection.
- Paged payment lists, allocation history, server decimal calculations, and JSON support endpoints.
- Negotiate authentication and module policies for Contracts, ProgressPayments, and Payments; permission enforcement is not universal.

## 6. Strengths of the Current Implementation

The MVC/service structure is understandable and avoids unnecessary infrastructure. Main workflows explicitly map inputs. MVC mutations use antiforgery validation. Payment SQL is parameterized, aggregate changes are transactional, uniqueness has database enforcement, and financial relationships use restricted deletes. Full amounts are recalculated only through the review flow, while unchanged Full allocations preserve saved amounts. Payment failures return structured recoverable results. Payment views encode normal text, and embedded option JSON uses the default JSON encoder. Attachment storage uses generated names and serves downloads as attachments with an octet-stream content type.

## 7. Identified Issues and Risks

**Confirmed defect** means a source-established inconsistency or failing conditional path; it does not mean the path was reproduced in a deployed application. **Risk** means an observed implementation has a consequence dependent on data, hosting, concurrency, or binding behavior requiring verification. **Improvement** means a recommended capability or maintenance change without asserting a present functional failure. Confidence is High or Medium; deployment-dependent outcomes are explicitly limited.

Critical is reserved for demonstrated severe unrestricted compromise or similarly immediate impact; none is established here. High findings should be resolved or explicitly accepted before release. Medium findings affect integrity, reliability, security assumptions, or scalability. Low findings affect usability or maintenance. Recommendations are proposals only; no fixes were implemented.

## 8. Issue Summary Table

| ID | Issue | Severity | Affected File | Status |
| --- | --- | --- | --- | --- |
| R01 | Alternative endpoints bypass module authorization | High | `Controllers/ContractController.cs:8`; `Controllers/ContractAttachmentsController.cs:9`; `Controllers/PrincipalsController.cs:6` | Confirmed gap; host exposure conditional |
| R02 | Runtime model and migration baseline diverge | High | `Data/AppDbContext.cs:11`; `Migrations/AppDbContextModelSnapshot.cs:165` | Runtime model/snapshot divergence resolved; database/deployment risks open (see follow-up) |
| R03 | Two-decimal validation versus zero-scale persistence | High | `Data/AppDbContext.cs:79`; `Services/PaymentPersistence.cs:51` | Confirmed defect |
| R04 | Contract allocations conflict with approved accounting rules | High | `Services/PaymentDocumentService.cs:321` | Confirmed requirements conflict |
| R05 | Allocation migration drops financial values without transfer | High | `Migrations/20261115192627_AddPaymentContractAllocations.cs:25` | Risk; data impact unverified |
| R06 | Contract API does not await asynchronous creation | High | `Controllers/ContractController.cs:53` | Not Applicable – Legacy API |
| R07 | Contract API omits required principal mapping | Medium | `Controllers/ContractController.cs:119` | Not Applicable – Legacy API |
| R08 | API returns cyclic EF entity graphs | Medium | `Controllers/ContractController.cs:37` | Not Applicable – Legacy API |
| R09 | Contract deletion omits direct allocation guard | Medium | `Services/ContractService.cs:166` | Implemented – Build Passed – SQL Integration Pending |
| R10 | Principal creation accepts a persistence graph | High | `Controllers/PrincipalsController.cs:31` | Implemented – Code Review Passed – Runtime Testing Pending |
| R11 | Contract type edits can invalidate financial/reference rules | Medium | `Services/ContractService.cs:97` | Implemented – Code Review Passed – SQL Integration Pending |
| R12 | Stale non-document edits can overwrite newer changes | Medium | `Services/ProgressPaymentService.cs:54` | Risk; concurrency untested |
| R13 | Attachment lifecycle leaves orphaned files | Medium | `Services/ContractAttachmentStorageService.cs:86` | Confirmed conditional defect |
| R14 | Validation differs across DTOs, services, and schema | Medium | `DTOs/ContractFieldsDto.cs:18`; `Data/AppDbContext.cs:81` | Confirmed defect |
| R15 | Principal uniqueness is only a precheck | Medium | `Services/PrincipalService.cs:35` | Risk; race untested |
| R16 | Personnel identity and permission keys are ambiguous | Medium | `Services/CurrentUserService.cs:30`; `Model/UserPermission.cs:5` | Risk; directory data unverified |
| R17 | Audit coverage is partial | Medium | `Model/PaymentDocument.cs:5`; `Services/ContractService.cs:111` | Improvement; requirements decision |
| R18 | Inconsistent exception handling and diagnostics | Medium | `Program.cs:39`; `Controllers/ContractAttachmentsController.cs:87` | Confirmed gap / operational risk |
| R19 | Query shape and synchronous unbounded reads limit scale | Medium | `Services/PaymentDocumentService.cs:528`; `Controllers/PaymentsController.cs:238` | Risk; performance unmeasured |
| R20 | Advisory financial totals use JavaScript floating point | Medium | `wwwroot/js/payment-document.js:133` | Confirmed defect |
| R21 | Contract-allocation inputs lose invalid submitted values | Medium | `Views/Payments/_ContractAllocation.cshtml:31` | Confirmed conditional defect |
| R22 | No automated regression or SQL concurrency suite | High | `ContractInvoice.Api.csproj:9`; repository inventory | Confirmed verification gap |
| R23 | Principal migration has no populated-data backfill | High | `Migrations/20261027185901_AddPrincipalsAndContractRelationship.cs:13` | Risk; target data unverified |
| R24 | Deployment security and durability are unverified | Medium | `Program.cs:28`; `Properties/launchSettings.json:8` | Risk; hosting uninspected |
| R25 | Inactive legacy code and duplicated forms remain | Improvement | `Services/PaymentService.cs:6`; `Views/ProgressPayments/_Form.cshtml:6` | Improvement |
| R26 | Precision/localization is inconsistent in presentation | Low | `Views/ProgressPayments/Index.cshtml:166` | Confirmed defect |
| R27 | Payment search filters only the loaded page | Low | `Views/Payments/Index.cshtml:218` | Confirmed limitation |
| R28 | Build reports vulnerable transitive dependencies | High | `ContractInvoice.Api.csproj:9`; resolved build dependencies | Confirmed advisory exposure; exploitability unverified |
| R29 | Contract creator input appears editable but is ignored | Low | `Views/Contracts/Edit.cshtml:192` | Confirmed UI inconsistency |

## 9. Detailed Issue Analysis

### R01 — Missing authorization on alternative endpoints

**High; confirmed authorization gap with conditional exposure; confidence High in the application policy gap, Medium in external exposure.** The 12 actions below have no application authorization requirement. The singular contract API and attachment routes bypass the `Module:Contracts` policy applied to Contracts MVC. Actual anonymous reachability depends on uninspected host authentication settings. Even if the host requires Windows login, an authenticated Windows user without the module grant is not stopped by these actions. This focused review used source inspection only; no runtime requests, database queries, or application changes were made.

#### Authorization boundary traced

`Program.cs:10-19` registers authorization, Negotiate authentication, the dynamic policy provider, and handler. `Program.cs:53-61` runs authentication and authorization middleware and maps conventional/attribute routes. `AddAuthentication(...).AddNegotiate()` authenticates credentials presented to the application; it does **not** make every endpoint require authentication. `AddAuthorization()` has no configured fallback policy here, and the affected endpoints have no `[Authorize]` or `RequireAuthorization` metadata. Hosting may independently challenge requests, which cannot be inferred from this repository.

`Services/Authorization/ModulePermissionPolicyProvider.cs:15-34` creates a `Module:<name>` policy only when an endpoint asks for one. `Services/Authorization/ModulePermissionHandler.cs:17-27` asks `PermissionService` for that module. `Services/PermissionService.cs:18-29` maps the current Windows identity to a personnel code, then looks for a matching `UserPermissions` row with `IsAllowed == true`. `Services/CurrentUserService.cs:19-37` obtains the Windows account name and queries the personnel view. `Model/UserPermission.cs:5-17` defines personnel code, module name, and allow flag; `Data/AppDbContext.cs:11-12,26-30` maps the permission set and external personnel view. No service called by the three controllers invokes the permission service or authorization handler. A failed/missing personnel mapping denies **policy-protected** endpoints, but has no such effect on these unprotected actions.

`Controllers/ContractsController.cs:7` applies `Module:Contracts` to its MVC reads and writes. `Controllers/ProgressPaymentsController.cs:8` and `Controllers/PaymentsController.cs:9` similarly protect their modules. The singular `ContractController` uses the same `ContractService` as the protected contracts MVC controller, but has no policy. `Views/Contracts/Details.cshtml:162-165,228-231` renders attachment upload/download links from a protected contract page; following those links is a separate request to an unprotected controller. The protected source page does not transfer authorization to the linked action. `PrincipalsController` is a distinct MVC module in the sidebar (`Views/Shared/_Layout.cshtml:93-101`), and no `Module:Principals` policy use was found. Whether principals should have their own grant or share a contract grant is an access-design decision; no such permission is enforced today.

#### Action inventory

“None in app” means the endpoint has no application authentication requirement. A Negotiate principal may be populated, and an external host may require Windows login; neither fact was verified at runtime. “None” under module authorization means no controller/action policy and no equivalent service check. The listed paths are the action declarations and key data operations.

| Controller | Action / HTTP Method | Authentication Required | Module Authorization | Data Access | Risk |
| --- | --- | --- | --- | --- | --- |
| `ContractController` | `Get` / GET `/api/Contract` (`Controllers/ContractController.cs:20-23`) | None in app; host unknown | None; bypasses `Module:Contracts` | `ContractService.GetAll` -> all contract rows (`Services/ContractService.cs:20-22`), including business/financial/personnel fields serialized from entities | **Confirmed module bypass**, contract disclosure; anonymous reachability conditional on host. |
| `ContractController` | `GetById` / GET `/api/Contract/{id}` (`Controllers/ContractController.cs:27-37`) | None in app; host unknown | None; bypasses `Module:Contracts` | `ContractService.GetById` -> contract plus attachment metadata (`Services/ContractService.cs:69-73`) | **Confirmed module bypass**; contract/attachment metadata disclosure if serialization succeeds. EF navigation cycles may separately cause a response failure for contracts with attachments. |
| `ContractController` | `Post` / POST `/api/Contract` (`Controllers/ContractController.cs:41-58`) | No endpoint requirement; successful `ContractService.Add` asks for a personnel code | None; bypasses `Module:Contracts` | Attempts contract creation through `ContractService.Add` (`Services/ContractService.cs:25-66`) | **Confirmed missing policy; successful write conditional.** API omits PrincipalId (`Controllers/ContractController.cs:119-160`) and does not await Add (`:53`); ordinary input is expected to fail service validation, so successful creation was not established. A personnel lookup is not a module permission check. |
| `ContractController` | `Update` / PUT `/api/Contract/{id}` (`Controllers/ContractController.cs:67-89`) | None in app; host unknown | None; bypasses `Module:Contracts` | Attempts contract update through `ContractService.Update` (`Services/ContractService.cs:76-163`) | **Confirmed missing policy; successful write conditional.** Missing PrincipalId mapping appears to fail active-principal validation; the path still reaches service reads before that check. No identity/module check exists. |
| `ContractController` | `Delete` / DELETE `/api/Contract/{id}` (`Controllers/ContractController.cs:98-114`) | None in app; host unknown | None; bypasses `Module:Contracts` | `ContractService.DeleteById` -> deletes a contract when child/related guards permit (`Services/ContractService.cs:166-201`); attachment metadata can cascade (`Data/AppDbContext.cs:210-213`) | **Confirmed effective module bypass** for deletable contracts; potential unauthorized deletion and attachment-metadata loss. Child/FK guards are data integrity checks, not permission checks. |
| `PrincipalsController` | `Index` / conventional route, normally GET (`Controllers/PrincipalsController.cs:16-18`) | None in app; host unknown | None; no established principal policy | `PrincipalService.GetAll` -> all principal records (`Services/PrincipalService.cs:16-20`) | **Confirmed unprotected read.** Exposure beyond the intended principal audience is conditional on the access design/host. The action has no HTTP verb attribute, so the route itself is not restricted to GET. |
| `PrincipalsController` | `Create` form / GET (`Controllers/PrincipalsController.cs:22-25`) | None in app; host unknown | None | Returns empty principal form | **Confirmed unprotected form**; no database read, but it enables navigation to an unprotected mutation path. |
| `PrincipalsController` | `Create` submit / POST (`Controllers/PrincipalsController.cs:29-45`) | None in app; host unknown | None | `PrincipalService.Add` -> checks name, inserts principal (`Services/PrincipalService.cs:28-45`) | **Confirmed unprotected mutation** for a valid antiforgery request; potential unauthorized principal creation. Antiforgery protects request origin, not user permission. Entity-graph binding is a separate risk not proven by this audit. |
| `PrincipalsController` | `Edit` form / GET (`Controllers/PrincipalsController.cs:55-65`) | None in app; host unknown | None | `PrincipalService.GetById` -> principal details (`Services/PrincipalService.cs:23-25`) | **Confirmed unprotected record read**; no per-record or module check. |
| `PrincipalsController` | `Edit` submit / POST (`Controllers/PrincipalsController.cs:69-90`) | None in app; host unknown | None | `PrincipalService.Update` -> loads and changes principal fields (`Services/PrincipalService.cs:48-80`) | **Confirmed unprotected mutation** for a valid antiforgery request; potential unauthorized changes to principal identity/status/contact data. ID equality and validation are not authorization. |
| `ContractAttachmentsController` | `Upload` / POST (`Controllers/ContractAttachmentsController.cs:22-85`) | None in app; host unknown | None; bypasses protected contract details | Checks only whether `contractId` exists (`:30-37`), saves file, inserts attachment metadata (`:67-83`) | **Confirmed effective contract-module bypass** for valid uploads. Antiforgery, allowed document types, file checks, and contract existence do not verify the caller's right to that contract. |
| `ContractAttachmentsController` | `Download` / GET (`Controllers/ContractAttachmentsController.cs:112-133`) | None in app; host unknown | None; bypasses protected contract details | Loads attachment by ID, derives its contract ID, checks file existence, serves file (`:117-133`) | **Confirmed effective contract-module bypass**; direct ID requests can retrieve stored files where file and metadata exist. No `Contracts/Details` request or contract permission check occurs. |

There is **no HTTP attachment deletion action** in `ContractAttachmentsController.cs:9-136` or the contract details view. The only `File.Delete` call (`Controllers/ContractAttachmentsController.cs:89-102`) is best-effort cleanup after failed upload, not a user-facing deletion endpoint. Contract deletion may cascade attachment **metadata** through `Data/AppDbContext.cs:210-213`; it does not delete the physical file. Its authorization gap is represented by the contract API DELETE row.

#### Confirmed issues, conditional exposure, and policy ownership

1. **Contract API bypass — confirmed, High.** `Controllers/ContractController.cs:8-10,20-114` has no authorization metadata while `Controllers/ContractsController.cs:7` protects equivalent contract functions. Service calls at `ContractController.cs:23,30,53,81,103` do not invoke `IPermissionService`. The list read and eligible contract deletion provide concrete sensitive operations despite the API create/update defects. **Recommended policy:** require `Module:Contracts` on every API action; add an explicit authenticated-user requirement as part of the policy design, and separately decide if read/write rights should differ. This is the same business resource as Contracts MVC.
2. **Attachment bypass — confirmed, High.** `Controllers/ContractAttachmentsController.cs:22-37,67-83,112-133` uses contract existence and attachment ID, with no authorization. `ContractAttachmentStorageService` validates file/path properties (`Services/ContractAttachmentStorageService.cs:50-126`); it has no user or permission dependency. A user can invoke upload/download directly without visiting the protected `Contracts/Details` page. **Recommended policy:** require `Module:Contracts` for both actions because attachments are children of contracts, then add a contract-record authorization check only if the product intends per-contract ownership or assignment restrictions. For download, load the attachment's ContractId and authorize that contract **before** reading/serving the file. For upload, authorize the requested contract before writing file bytes. Module permission alone would match current Contracts MVC scope; it would not create per-record restrictions that MVC currently lacks.
3. **Principal endpoints — confirmed missing authorization; intended grant unresolved.** `Controllers/PrincipalsController.cs:6-98` and `Services/PrincipalService.cs:16-80` contain no user/permission checks. Principal records are separately listed in navigation and are used by contracts, so principal management is a distinct data operation. **Recommended policy:** define whether `Module:Principals` is a separate grant. If it is, protect list/forms/create/edit with that policy and provision its `UserPermissions` entries; if product policy intentionally grants principal management to all Contracts users, document that choice and consistently use `Module:Contracts`. Do not assume that contract edit permission automatically includes changing the master principal list. No principal deletion endpoint exists.
4. **Authentication versus authorization — confirmed application distinction; external exposure conditional.** `Program.cs:10-13,53-61` configures Negotiate but no global requirement. `ModulePermissionPolicyProvider.cs:26-29` builds a policy with only the module requirement; its handler relies on a personnel lookup, and `PermissionService.cs:22-29` denies missing codes only when the policy runs. An authenticated Windows principal without an allowed module row can still call unprotected actions. Anonymous success depends on host authentication settings and endpoint needs: contract API GET/DELETE, principal reads/writes, and attachment reads/writes have no application authentication gate; the API POST additionally needs a personnel code for a successful service save. The audit did not test host challenges, SQL permissions, or actual identities. **Recommended policy:** make authenticated identity an explicit prerequisite for business endpoints and apply the chosen module policies. Keep any intentionally public health/landing endpoints explicit rather than assuming Negotiate automatically protects them.

#### Proposed correction plan (not implemented)

1. Approve an endpoint access matrix: `Module:Contracts` for the singular contract API and contract attachments; decide a separate `Module:Principals` versus a documented shared contract grant. Decide whether reads and writes or individual contracts need narrower rights. Preserve the current module names for existing MVC endpoints unless a deliberate migration is planned.
2. Apply authorization metadata to the owning controllers/actions and require an authenticated principal in the policy. For attachments, authorize the associated ContractId before file access; if record-specific access is intended, use one consistent resource check in contract MVC, API, and attachment routes.
3. Treat service validation, Windows identity mapping, antiforgery, UI navigation, and SQL FK/constraint checks as separate controls. Resolve the API create/update defects under their own findings; they should not be relied on as a security boundary.
4. In an approved test environment, verify anonymous requests and authenticated principals with and without each module grant against every row above. Assert that forbidden requests cause no SQL or filesystem mutation; include attachment IDs from another contract and contract API DELETE. Verify host Windows-auth behavior separately from application authorization. No such runtime tests were run in this audit.

### R02 — Runtime model and migration baseline diverge

**High; confirmed defect; confidence High.** `Data/AppDbContext.cs:11,26,79,103,119,159` adds personnel/permission entities and zero-scale monetary mappings. The latest snapshot has no `PersonalInfo` or `UserPermission`, retains decimal(18,2) outside contract amounts (`Migrations/AppDbContextModelSnapshot.cs:165,229,294,373`), and retains required `PrincipalId`/`CreatedAt` (`:70,380`) while current entities make them nullable (`Model/ContractModel.cs:21`, `Model/ProgressPayment.cs:22`). Current invoice mapping explicitly specifies dbo; the snapshot does not. No checked-in DDL provisions the personnel view or permission table. A database built solely from migrations cannot supply the entire current application dependency set. Actual deployment might have manual objects; that was not checked. Compare the approved target's schema/history with the model, document externally owned view provisioning, and prepare only approved forward migrations. Do not rewrite applied history.

**Follow-up resolution (2026-12-22; runtime model versus snapshot only).** The existing `UserPermissions` table is now represented in the snapshot. Runtime configuration and snapshot agree on `IsAllowed` defaulting to false and a unique `(PersonalCode, ModuleName)` index named `UQ_UserPermissions`. The snapshot now matches the runtime model for nullable `Header.PrincipalId` and its optional relationship; nullable `Header.ContractNo` as `nvarchar(250)`; the ten approved invoice, payment-document, and allocation monetary properties as `decimal(19,0)`; nullable `Contract.Topic`, `ProjectCode`, `PrincipalName`, `Type`, `ProgressPayment.Title`, and `ProgressPayment.CreatedAt`; and the explicit `dbo.invoice` table mapping. The snapshot's unique `IX_Header_ContractNo` index now carries the SQL Server nullable-column filter `[ContractNo] IS NOT NULL`. The keyless `PersonalInfo` mapping to the externally owned `VpersonalTehranBushehr` view remains read-only and outside application-managed migrations. These changes do not approve a change to financial business rules or resolve R03.

**Verification and open deployment risk.** `dotnet build ContractInvoice.Api.csproj --no-restore` succeeded with 0 errors and 25 warnings; `dotnet ef migrations has-pending-model-changes --no-build --project ContractInvoice.Api.csproj` reported **no pending model changes**; `git diff --check` passed. Only the previously approved `Data/AppDbContext.cs` and `Migrations/AppDbContextModelSnapshot.cs` application files were changed for this reconciliation. No migration was generated or applied, no database object was modified, and nothing was committed or published. R01 authorization changes remain intact. The inspected local `Contract` database lacks `dbo.__EFMigrationsHistory`, and its objects and indexes still differ from the EF model. Production schema and migration history have not been verified. A clean model comparison is not evidence that the actual database schema or migration baseline is reconciled; database changes require a separate reviewed plan and authorization.

### R03 — Two-decimal validation versus zero-scale persistence

**High; confirmed defect; confidence High.** `Services/PaymentPersistence.cs:51` permits two decimals and rejects precision beyond decimal(18,2), while `Data/AppDbContext.cs:79,80,103,119,121,159` configures decimal(19,0) for invoice/payment money. Contract columns also use zero scale (`:43`), and the December migration changes those physical columns (`Migrations/20261209094951_UpdateHeaderTable.cs:53`). Fractional values accepted by services cannot round-trip under a zero-scale mapping; exact runtime conversion behavior and existing data loss were not tested. Validation, EF parameter metadata, snapshot, deployed schema, and approved precision must agree. Resolve the discrepancy with the owner and test fractional boundaries using SQL Server before changing mappings or converting data. Two-decimal approval remains authoritative until explicitly changed.

### R04 — Contract allocations conflict with approved accounting rules

**High; confirmed requirements conflict; confidence High.** `Model/PaymentContractAllocation.cs:4`, `Services/PaymentDocumentService.cs:321,420,468`, and `Controllers/PaymentsController.cs:260` move GoodPerformance, InsuranceDeposit, and ObligationsDeposit to contract rows, include them in document allocation totals, and allow contract-only documents. The approved specification (`../../PAYMENT_MODULE_ANALYSIS.md`, sections 6, 8, 9) places all six fields independently on invoice allocations and excludes all six from totals. Document type checks also add INCOME/COST eligibility and exclude INTERNAL (`Services/PaymentDocumentService.cs:222,253`). No superseding approved specification was found. Obtain the missing approved change record or a decision on reconciliation; document the current implementation separately from intended rules. Do not silently restore or endorse either behavior during this audit.

### R05 — Allocation migration drops financial values without transfer

**High; risk; confidence High in the operation, deployment impact unknown.** `Migrations/20261115192627_AddPaymentContractAllocations.cs:25` drops three populated-capable financial columns, then creates the replacement table at `:37`; no data-copy/aggregation step exists. Down recreates zero-valued columns rather than restoring old values. Applying it to nonempty financial data would discard those values. This is separate from the specifically approved historical disposal of legacy development Payments. Verify whether it was applied and whether nonzero values existed; inspect backups and obtain a retention/conversion decision. Prepare any approved recovery or forward remediation without editing applied migrations.

A related upgrade gap is `Migrations/20261106083816_AddPaymentDocumentType.cs:13`: existing documents receive an empty Type default, which current service validation rejects (`Services/PaymentDocumentService.cs:411`). Determine an approved direction/backfill for historical documents, including any mixed contract types, instead of assuming they are immediately editable after the migration.

### R06 — Contract API does not await asynchronous creation

**High; status: Not Applicable – Legacy API; confidence High.** This finding refers to `Controllers/ContractController.cs:53`, an API endpoint retained from the original ASP.NET Core Web API and React architecture. The application has transitioned to ASP.NET Core MVC with Razor Views, Entity Framework Core, and SQL Server. This old API endpoint is not part of the intended application workflow, so no code correction is required as part of the current review. Physical removal of the legacy controller is deferred to the broader legacy-code review under R25.

### R07 — Contract API omits required principal mapping

**Medium; status: Not Applicable – Legacy API; confidence High.** This finding concerns the same legacy Contract API at `Controllers/ContractController.cs:119`. The current MVC/Razor contract workflow is the intended implementation. No correction to the legacy API principal mapping is currently required. The controller's eventual removal will be considered under R25.

### R08 — API returns cyclic EF entity graphs

**Medium; status: Not Applicable – Legacy API; confidence High.** The original finding remains a real conditional risk in the retained legacy `GET /api/Contract/{id}` endpoint. `Services/ContractService.cs:71` includes attachments using a tracked query, allowing EF relationship fixup to set each attachment's `Contract` navigation. `Controllers/ContractController.cs:37` returns the tracked `Contract` entity directly through `Ok(contract)`; `Program.cs:24` configures no cycle handling. The bidirectional `Contract.Attachments` and `ContractAttachment.Contract` navigation properties can therefore form a JSON serialization cycle when attachments exist, causing the legacy API request to fail instead of returning details. The original recommendation was to use an explicit response DTO/projection and verify attached versus unattached contracts, without exposing persistence/navigation graphs as a blanket serialization workaround. The intended current MVC/Razor workflow renders the contract and its attachments in Razor views or uses selected fields; it does not directly serialize this EF entity graph to JSON. R08 is therefore not applicable to that workflow. Consider removal of the legacy API controller under R25.

### R09 — Contract deletion omits direct allocation guard

**Medium; confirmed conditional defect; confidence High.** `Services/ContractService.cs:175,185` checks invoices and related contracts only, then calls SaveChanges at `:199`. Direct contract allocations are independently permitted (`Services/PaymentDocumentService.cs:420`) and have a restrictive FK (`Data/AppDbContext.cs:185`). A contract with direct allocations but no invoices reaches a database FK failure; MVC/API delete catches only InvalidOperationException. Financial records remain protected by the FK, but the user gets an unexpected failure. Add a matching business guard and translate concurrent constraint failures into a recoverable response.

**Follow-up status: Implemented – Build Passed – SQL Integration Pending.** `ContractService.DeleteById` now checks `PaymentContractAllocations` by `ContractId` before deletion and raises a recoverable Persian business message when allocations exist. The progress-payment and related-contract checks remain unchanged. `ContractsController.DeleteConfirmed` handles SQL Server error 547 only when the exception references `FK_invoice_Header_ContractId` or `FK_PaymentContractAllocations_Header_ContractId`, returning a safe Persian message through the existing index redirect. These names match the restrictive relationships in `Data/AppDbContext.cs` and the `20261209094951_UpdateHeaderTable` migration. The new catch does not handle unrelated database exceptions. Independent source review found no blocking issue. `dotnet build backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore` succeeded with 0 errors and 26 warnings, and `git diff --check` passed. SQL integration tests have not been performed against an authorized isolated database; the FK race-condition path and deployed constraint names remain to be verified.

**Low observation (pre-existing; separate review).** The MVC action catches every `InvalidOperationException`, so an unexpected exception of that type could be presented as a business error. This behavior predates the R09 fix and is not changed here; consider narrowing it in a separate focused review.

### R10 — Principal creation accepts a persistence graph

**High; risk; confidence Medium.** `Controllers/PrincipalsController.cs:31` binds a Principal entity, including its settable Contracts collection (`Model/PrincipalModel.cs:31`), and `Services/PrincipalService.cs:44` adds the supplied entity graph directly. Crafted form binding may insert related contracts while bypassing ContractService business/audit validation; this path also lacks module authorization (R01). The exact binder/validation payload was not exercised. Use a scalar input DTO and construct the principal explicitly; verify navigation overposting with an authorized integration test.

**Follow-up status: Implemented – Code Review Passed – Runtime Testing Pending.** `DTOs/CreatePrincipalDto.cs` now contains only Name, PrincipalCode, NationalId, EconomicCode, Address, Phone, and Active. The Principal Create POST binds this DTO instead of the EF entity, explicitly constructs a new Principal, and maps only those seven properties. `Views/Principals/Create.cshtml` uses the DTO with the same user-facing fields and validation markup. Module authorization, antiforgery, ModelState validation, PrincipalService validation and duplicate-name checks, and existing success/error workflows remain intact. Edit and other Principal workflows were not changed. The original observation about missing module authorization is historical; the current controller has `Module:Principals` authorization. Independent source review found no blocking issue. `dotnet build backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore -v:q` succeeded with 0 errors and 26 warnings, and `git diff --check` passed. Crafted HTTP binding and persistence tests have not been performed because no authorized isolated test environment was available.

### R11 — Contract type edits can invalidate financial/reference rules

**Medium; confirmed conditional defect; confidence High.** `Services/ContractService.cs:97` only protects changes away from referenced INCOME contracts, although related-contract validation accepts INTERNAL too (`:256`). It never checks payment documents before changing the contract type at `:137`. Existing receipt/disbursement allocations can become incompatible, and a referenced INTERNAL contract can become COST. Payment edit validation checks the union of old and proposed invoice IDs (`Services/PaymentDocumentService.cs:140,143`), which can even block removal of an incompatible old row. Define allowed type transitions with dependents, enforce them consistently and transactionally, and test removal/recovery paths. This report does not authorize changing business rules.

**Follow-up status: Implemented – Code Review Passed – SQL Integration Pending.** The approved R11 rule blocks a Contract Type change only when a `PaymentAllocation` exists through `PaymentAllocation.ProgressPayment.ContractId`. The new check does not block a change for a progress payment without a payment allocation, a `PaymentContractAllocation`, a payment document linked only through direct allocations, or an allocation belonging to another contract. `ContractService.Update` maps the submitted Type to its database value, compares it with the persisted Type, and runs an `Any` query through `ProgressPayment.ContractId` only when the Type changes. A matching allocation raises a Persian `ArgumentException`; `ContractsController.Edit` adds the message to ModelState and redisplays the Edit form. Existing update validation and the separate related-contract rule remain unchanged. Independent source review found no blocking issue, confirmed the implementation meets the approved rule, and found that the query adds no tracked entities. `dotnet build backend/ContractInvoice.Api/ContractInvoice.Api.csproj --no-restore -v:q` succeeded with 0 errors and 26 warnings; `git diff --check` passed. No SQL integration test was performed, so query translation and runtime behavior remain unverified.

**Medium concurrency limitation.** A concurrent allocation can still be committed between the existence check and the Contract Type update. This requires a separately approved coordination change and SQL Server competing-session tests; the current implementation does not guarantee race-condition protection.

### R12 — Stale non-document edits can overwrite newer changes

**Medium; risk; confidence High in missing protection.** Contracts, principals, and invoices have no edit rowversion token (`Model/ContractModel.cs:4`, `Model/PrincipalModel.cs:6`, `Model/ProgressPayment.cs:3`). `Services/ProgressPaymentService.cs:57` serializes writes but does not detect stale forms; `ContractService.Update` and `PrincipalService.Update` overwrite fields similarly. Two users can lose each other's changes even though invoice allocation limits remain protected. Agree on conflict behavior, then add an approved concurrency strategy and real overlapping-session tests.

### R13 — Attachment lifecycle leaves orphaned files

**Medium; confirmed conditional defect; confidence High.** Contract deletion removes database metadata through cascade (`Data/AppDbContext.cs:210`) but never deletes physical files (`Services/ContractService.cs:197`). In addition, `Services/ContractAttachmentStorageService.cs:86,94` creates a file before copying completes; if copying throws, the caller never receives storedFileName, so its cleanup block (`Controllers/ContractAttachmentsController.cs:89`) cannot remove that partial file. Orphans consume storage and retain documents outside database lifecycle tracking. Define retention requirements, clean failed copies inside the storage operation, and use a recoverable coordinated deletion/reconciliation mechanism. Extension validation alone does not establish file-content safety; assess scanning requirements for the actual deployment.

### R14 — Validation differs across DTOs, services, and schema

**Medium; confirmed defect; confidence High.** Contract DTOs accept 50-character contract numbers (`DTOs/ContractFieldsDto.cs:8`), but invoice Header_ContractNo is limited to 30 (`Data/AppDbContext.cs:81`) and copied directly (`Services/ProgressPaymentService.cs:154`), so invoices for valid longer contract numbers fail persistence. Contract monetary ranges use the CLR decimal maximum (`DTOs/ContractFieldsDto.cs:18,54,59`) with no matching service precision/range check. Contract/invoice dates have presence/length checks but no calendar/order validation; payment dates do have PersianCalendar validation (`Services/PaymentDocumentService.cs:504`). Align contractual field limits and monetary validation, validate Jalali dates without changing string storage, and decide date ordering rules explicitly. Test crafted inputs as well as picker selections.

### R15 — Principal uniqueness is only a precheck

**Medium; risk; confidence High.** `Services/PrincipalService.cs:35,64` rejects duplicate names through Any queries but neither `Model/PrincipalModel.cs` nor `Data/AppDbContext.cs` supplies a unique name index. Concurrent requests can both pass and save duplicate names. If uniqueness is intended as the service states, agree normalization/collation rules and enforce them in the database with recoverable duplicate handling. Existing duplicate data and concurrent behavior were not queried.

### R16 — Personnel identity and permission keys are ambiguous

**Medium; risk; confidence Medium.** `Services/CurrentUserService.cs:30,34` strips the domain and uses FirstOrDefault on NetworkUserName in a keyless external view. Two domains with the same account name or duplicate view records can map to the wrong personnel record. `Model/UserPermission.cs:5` has no unique personnel/module key, and `Services/PermissionService.cs:25` grants access if any matching row is allowed, even if another row denies it. There is no permission administration/provisioning workflow. Validate directory uniqueness, choose a stable domain-qualified identity or SID mapping, document grant/deny semantics, and add appropriate constraints only after inspecting existing data. The dynamic policy also lacks an explicit RequireAuthenticatedUser (`Services/Authorization/ModulePermissionPolicyProvider.cs:26`); today missing Identity.Name fails closed, but identity verification should be explicit in the future design.

### R17 — Audit coverage is partial

**Medium; improvement; confidence High.** Progress payments have server-assigned creator/editor personnel codes and UTC timestamps (`Controllers/ProgressPaymentsController.cs:87,145`; `Services/ProgressPaymentService.cs:45,81`). Contracts record creator code on create only (`Services/ContractService.cs:37`); payments, allocations, and principals lack creator/editor metadata, attachments record only upload time, and no append-only event history exists. This limits attribution but is not evidence that the explicitly approved development hard-delete policy is wrong. Decide the required audit scope and retention, preserve server-derived identity, and design any additional history under a separate approved task.

### R18 — Inconsistent exception handling and diagnostics

**Medium; confirmed gap / operational risk; confidence High.** `Program.cs:39` has no application global exception handler. Personnel lookup failures and UnauthorizedAccessException are not handled by create/edit catches (`Controllers/ProgressPaymentsController.cs:81,140`); principal persistence can throw uncaught errors. Contract write exceptions are flattened without logging (`Services/ContractService.cs:60,157`), progress-payment translation drops diagnostic context (`Services/ProgressPaymentService.cs:191`), and upload/cleanup exceptions are swallowed (`Controllers/ContractAttachmentsController.cs:87,99`). Payment persistence does log warnings safely to server diagnostics (`Services/PaymentDocumentService.cs:551`), but Display can throw on inconsistent stored totals (`Controllers/PaymentsController.cs:272`). Establish consistent recoverable error results, centralized unexpected-error responses, and structured server diagnostics without exposing SQL details or tokens to users.

### R19 — Query shape and synchronous unbounded reads limit scale

**Medium; risk; confidence High in query shapes, performance impact unmeasured.** Contract, principal, personnel, and invoice lists materialize entire datasets (`Services/ContractService.cs:22`, `PrincipalService.cs:20`, `CurrentUserService.cs:67`, `ProgressPaymentService.cs:19`). Payment lists are paged but load two sibling collections (`PaymentDocumentService.cs:528`), risking join row multiplication. Edit/form rendering performs history and locked preview calls per row (`Controllers/PaymentsController.cs:101,238`), each with fresh context/queries. Most DB work is synchronous. Measure representative query plans, row counts, locks, and latency; use bounded SQL projections, batched summaries, and appropriate async/cancellation or split-query strategies based on evidence. Do not add a repository layer as a presumed remedy.

### R20 — Advisory financial totals use JavaScript floating point

**Medium; confirmed defect; confidence High.** `wwwroot/js/payment-document.js:133` sums three contract fields with Number before sending them to the server. For example, 0.1 plus 0.2 can become 0.30000000000000004 and fail the server's two-decimal validator; large supported values also lose precision. Zero contract sums are omitted from this preview, while final save validates each row sum as positive (`Services/PaymentDocumentService.cs:321,381`). Final save recalculates from original decimal fields, so this is not evidence of client-authoritative persisted accounting. Send individual decimal strings for server summation and align advisory validation with save behavior.

### R21 — Contract-allocation inputs lose invalid submitted values

**Medium; confirmed conditional defect; confidence High.** `Views/Payments/_ContractAllocation.cshtml:31,39,47` renders values directly from decimal model properties instead of ModelState-aware helpers. A malformed submitted decimal produces a binding error and a default/model value; the returned form replaces the user's invalid text, unlike `_Allocation.cshtml` which uses Html.TextBox. Use ModelState-aware inputs and field-level messages and verify all rows survive invalid binding and service failures. No browser scenario was run.

### R22 — No automated regression or SQL concurrency suite

**High; confirmed verification gap; confidence High.** Inventory found one web csproj, no test project, no test SDK, and no automated test pipeline. `Controllers/TestController.cs:8` is only a greeting endpoint. Locking, rowversion, money storage, API/MVC behavior, authorization, migrations, and rollback therefore have no checked-in automated proof. Prioritize a separately approved SQL Server test environment, competing-session financial tests, endpoint-policy tests, and regression tests for R03/R06/R07/R09. A build, in-memory provider, or historical manual success cannot establish these properties.

### R23 — Principal migration has no populated-data backfill

**High; risk; confidence High.** `Migrations/20261027185901_AddPrincipalsAndContractRelationship.cs:13` adds a required PrincipalId before creating an empty Principals table and adding the FK at `:44`, with no backfill mapping. An upgrade from a populated pre-principal schema is unsafe and may fail, even if an empty fresh database succeeds. Inspect authorized target data/history, map old contracts to valid principals, and prepare a reviewed upgrade/recovery path without rewriting an applied migration. No target database was accessed.

### R24 — Deployment security and durability are unverified

**Medium; risk; confidence High in source facts, Medium in deployment consequences.** `Properties/launchSettings.json:8` defines HTTP Development only. `Program.cs` does not configure HTTPS/HSTS, durable/shared Data Protection keys, centralized exception handling, or readiness checks; `/api/health` is static liveness. `appsettings.json:13` assumes a machine-local attachment path. Proxy/IIS Windows-auth configuration, domain trust, SPNs, TLS, key storage, file ACLs/backups, SQL privileges, and scale-out storage are not supplied as verified deployment evidence. Document and verify these controls in the actual hosting environment; do not assume their absence in source means they are absent at the host.

### R25 — Inactive legacy code and duplicated forms remain

**Improvement; confidence High.** PaymentService/IPaymentService, legacy Payment DTOs/model/DbSet, and navigation remain but are unregistered/ignored. `Views/ProgressPayments/_Form.cshtml:6` contains obsolete English types and is not referenced by active create/edit views. Create/edit forms and mapping code repeat some logic. These increase maintenance confusion but do not prove active legacy payments or invalid active type options. Remove or clearly quarantine dead code and consolidate only behaviorally identical pieces in a focused approved cleanup.

### R26 — Precision/localization is inconsistent in presentation

**Low; confirmed defect; confidence High.** Invoice list/delete displays use N0 (`Views/ProgressPayments/Index.cshtml:166,170`; `Delete.cshtml:54`) while details/payment screens use N2. Fractional approved values can be hidden from users even though accepted by current validators. Expected service errors are often English in Persian forms. Payment dates normalize Persian/Arabic digits (`Services/PaymentDocumentService.cs:507`), but no comparable custom money normalization/localization setup was found. Align display precision with approved rules, localize recoverable messages, and test decimal binding under supported host cultures/digit formats; do not change monetary units implicitly.

### R27 — Payment search filters only the loaded page

**Low; confirmed limitation; confidence High.** `Views/Payments/Index.cshtml:218` filters DOM rows while `Controllers/PaymentsController.cs:13` fetches only the requested page. A matching document on another page is not found, and filters are not carried by paging links (`Views/Payments/Index.cshtml:195,205`). Label filters as page-local or implement server filtering before paging with preserved query state.

### R28 — Build reports vulnerable transitive dependencies

**High; confirmed advisory exposure, exploitability unverified; confidence High.** The executed build reports Microsoft.OpenApi 2.3.0 with NU1903 and System.Security.Cryptography.Pkcs 9.0.11 with NU1902/NU1903. The linked advisories were checked during this audit: [OpenAPI circular-reference denial of service](https://github.com/advisories/GHSA-v5pm-xwqc-g5wc), [PKCS moderate denial of service](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), and [PKCS high denial of service](https://github.com/advisories/GHSA-846f-f764-76mx). Package presence does not establish an exploitable application path; Swagger is Development-only, and no attack was tested. Trace transitive dependency origins and affected API reachability, then perform an approved compatible upgrade and regression run. No packages were changed or restored.

Related maintenance improvements: root package.json declares `git` without application scripts; shared validation uses remote CDN scripts without integrity attributes (`Views/Shared/_ValidationScriptsPartial.cshtml:1`). Establish a deliberate dependency/asset delivery policy and inspect the npm dependency's necessity before removal.

### R29 — Contract creator input appears editable but is ignored

**Low; confirmed UI inconsistency; confidence High.** `Views/Contracts/Edit.cshtml:192` renders an editable LogSavePersonalCode input. `Controllers/ContractsController.cs:279` does not map it and ContractService.Update does not alter it. The creator cannot be changed through this MVC field, which is correct for server-derived attribution, but the interface misleadingly invites an edit. Show creator information as display-only and distinguish it from any future last-editor metadata.

## 10. Recommended Improvements and Priorities

1. **Before release:** close alternate authorization paths (R01/R10), resolve model/schema/precision and approved-rule conflicts (R02-R04), inspect migration data exposure (R05/R23), correct API async behavior (R06/R07), and assess/remediate vulnerable dependencies (R28).
2. **Before relying on financial concurrency:** establish SQL Server integration tests (R22), verify actual schema, test stale edits/overlapping allocations/rollback, and cover type-change and direct-allocation deletion paths (R09/R11/R12).
3. **Next reliability pass:** explicit API projections, validation alignment, recoverable errors, attachment cleanup, identity/permission keys, decimal previews, and form recovery (R08/R13-R16/R18/R20/R21).
4. **Measured hardening:** decide audit scope, document hosting controls, measure query cost, and then address UI/dependency/legacy maintenance (R17/R19/R24-R29).

## 11. Items Requiring Developer Decisions

- Is there a later approved specification for document direction, contract-level allocations, and integer money? Preserve the existing approved rules until that evidence or a new explicit decision exists.
- Which endpoints/modules may be public, and is access module-wide or action/record-specific? How are personnel and permission records provisioned and administered?
- Who owns the external personnel view and its domain uniqueness guarantees? Is UserPermissions externally managed or application-migrated?
- Which migration IDs were applied in each environment, and did financial values exist before destructive/scale-changing migrations? What backups and retention requirements apply?
- Which audit fields/events are required beyond the current invoice metadata? Approved development hard deletion is not automatically revoked by a proposed audit trail.
- What are the deployment topology, TLS/Windows-auth setup, key persistence, shared file storage, recovery targets, and expected data volume?

## 12. Build and Test Results

| Command/check | Actual result |
| --- | --- |
| `git status --short` and repository inventory | Read-only execution outside the failing sandbox succeeded; initial tree was clean. |
| `git log -1 --format='%h %s'` | Baseline `33d93e2`, “Implementing Created At and Updated At based on Active Directory in Database”. |
| `dotnet build ContractInvoice.Api.csproj --no-restore` from the application directory | First attempt blocked before process creation: `helper_unknown_error: setup refresh had errors`. Approved retry outside the sandbox **succeeded**, exit 0, **25 warnings, 0 errors**, reported elapsed 7.40 seconds. No restore/install or source changes. |
| `node --check wwwroot/js/payment-document.js` | **Passed**, no syntax diagnostics. This is not a browser or functional test. |
| `dotnet test` | **Not run**: no test project/suite found. Running the web project with dotnet test would not prove tests exist or pass. |
| SQL Server integration, migration application, browser/manual runtime tests | **Not run**. No database access, application launch, package installation, restore, or configuration changes performed. |

The shell setup failure was an audit-environment limitation; the approved build retry resolved verification without changing application source or installing dependencies. Earlier DEVELOPMENT_STATUS records a historical build with 0 errors/8 warnings and reported Development smoke testing; these remain historical evidence. The build produced ordinary ignored bin/obj outputs; subsequent git status showed no tracked application changes. Final documentation-only diff/whitespace checks are recorded in DEVELOPMENT_STATUS.

The **25 warnings** comprise three package advisory warnings (R28) and 22 nullable-reference warnings:

- CS8601: `Controllers/ContractsController.cs` lines 120, 121, 124, 125, 128, 129; `Controllers/ProgressPaymentsController.cs` line 208 (one), 209 (three), 210 (one).
- CS8604: `Controllers/PaymentsController.cs` lines 246 and 285 (three each); `Services/PaymentDocumentService.cs` line 28 (three).
- CS8602: `Services/PaymentDocumentService.cs` lines 438 and 468.

These warnings predate this Markdown-only change. Nullable entities are mapped into nonnullable inputs/display records, and CopyAndValidate checks collection counts conditionally then enumerates potentially null collections. MVC normalizes payment collections, but other service callers would need the same guarantee. Review actual null-handling contracts and test legacy/null data instead of suppressing warnings. Compiler warnings alone do not prove every indicated path fails at runtime.

## 13. Overall Project Assessment

The project has a workable MVC foundation and more substantial payment integrity controls than its old documentation indicated. Windows authentication and personnel-based permissions exist, but their endpoint coverage and provisioning are incomplete. Model drift, precision conflicts, migration data handling, and API defects prevent a defensible production-readiness conclusion from this source review alone.

No C#, Razor, JavaScript, configuration, migration, schema, data, package, or business-rule changes were made. No commit or push was performed. Findings are bounded by source inspection and the stated build/syntax checks; deployed authentication behavior, actual SQL data/schema, concurrency, browser behavior, performance, dependency exploitability, and full dependency audit coverage remain unverified.
