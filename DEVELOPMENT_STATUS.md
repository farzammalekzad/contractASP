# Development status

Last reviewed: **2026-12-18**, source baseline `33d93e2`. Scope: repository audit, no-restore build, JavaScript syntax check, and Markdown updates. No application source/configuration, migrations, business rules, database schema/data, dependencies, commits or pushes were changed. See [CODE_REVIEW_REPORT.md](backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md) for all 29 findings and exact file/line evidence.

## Evidence and verification ledger

| Evidence | Status and limits |
| --- | --- |
| Current source inspection | First-party module structure, controllers/services/contracts, models/DTOs, EF/migration metadata, settings, Razor interactions and custom payment JS reviewed. Source presence is not end-to-end proof. |
| Current build | `dotnet build ContractInvoice.Api.csproj --no-restore` from `backend/ContractInvoice.Api`: **exit 0, 0 errors, 25 warnings**, elapsed 7.40 seconds reported by dotnet. First sandbox attempt failed before process creation (`helper_unknown_error: setup refresh had errors`); approved retry outside sandbox succeeded. No package restore/install or code changes. |
| Current JavaScript check | `node --check wwwroot/js/payment-document.js`: passed, no syntax diagnostics. No browser functionality test. |
| Current automated tests | No test project, test SDK or test pipeline found; `dotnet test` not run. TestController is a greeting endpoint, not a suite. |
| Current database/runtime checks | No SQL query, migration generation/application, application launch, browser smoke test, or competing-session test performed. |
| Earlier reported build | Historical Phase 4B build: 0 errors/8 warnings; superseded for current compile evidence by the build above. |
| Earlier reported Development deployment | Prior documentation records a **user report** that `20261030175050_ReplacePaymentsWithPaymentDocumentsAndAllocations` was applied successfully in Development. Not independently rechecked; no evidence here establishes application of later migrations. |
| Earlier reported manual operation | Prior documentation records **user-reported** successful Development operation/manual testing. No scenario matrix; not proof of every edge case or this checkout. |
| Working tree | Initially clean; build left no tracked implementation changes. Final Markdown/diff verification is recorded below. |

### Current build warnings

Three package advisories: NU1903 for Microsoft.OpenApi 2.3.0 ([advisory](https://github.com/advisories/GHSA-v5pm-xwqc-g5wc)); NU1902 and NU1903 for System.Security.Cryptography.Pkcs 9.0.11 ([moderate](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), [high](https://github.com/advisories/GHSA-846f-f764-76mx)). Advisory pages were checked during this audit; application exploitability was not demonstrated. No exhaustive fresh dependency audit/restore was performed.

Twenty-two compiler warnings: 11 CS8601, 9 CS8604, 2 CS8602. Locations: ContractsController 120/121/124/125/128/129; ProgressPaymentsController 208/209/210; PaymentsController 246/285; PaymentDocumentService 28/438/468. Several lines have multiple warnings. These concern nullable entity-to-input/display mappings and possibly null allocation collections. The review report records exact per-line counts. They are pre-existing source warnings; no source was changed to suppress them.

## Payment module

The document redesign is implemented, with later direction and contract-allocation additions. Deployment of the original replacement is historically user-reported; deployment of later changes is unverified.

- PaymentDocument has reference, Jalali date, direction/type, total, optional description, RowVersion, invoice allocations and direct contract allocations.
- Invoice allocation rows carry Full/Partial amount plus VatReceivable, RadiationAllowance and ForeignMission. Direct contract rows carry GoodPerformance, InsuranceDeposit and ObligationsDeposit.
- Current document totals include the three direct contract amounts; invoice balances use only AllocatedAmount. Contract-only documents are accepted if aggregate checks pass. Receipt/payment direction restricts target contract types to INCOME/COST respectively, excluding INTERNAL.
- Full review/confirmation, stale RowVersion rejection, unchanged Full preservation, explicit aggregate transactions, document-first/sorted invoice locking, refreshed previews and recoverable persistence results remain present.
- Invoice edits reject approval reductions/clearing below allocations and allocated invoice identity changes/deletion. Contract deletion checks invoices/related contract references but misses the newer direct-allocation guard; the FK still blocks deletion.
- Legacy PaymentService/IPaymentService, entity/DTOs, DbSet and navigation remain inactive/unregistered/ignored.

**Open requirements conflicts (R03/R04):** the approved payment specification requires decimal(18,2) and all six independent financial fields on invoice allocations, excluded from totals. Current model uses decimal(19,0), and newer contract-level allocations change that structure and calculation. No superseding approval was found. Approved requirements were preserved, not redefined. Runtime model, snapshot and validators also disagree independently of approval.

## Other modules: source-backed inventory

| Module | Verified implementation | Limits / open findings |
| --- | --- | --- |
| Contracts | MVC CRUD, active-principal selection, type/status rules, creator personnel code, related-contract rules, attachment display. Stored types INCOME/COST/INTERNAL map to Persian UI values. | Nullable runtime principal FK differs from required service/snapshot; no last-editor timestamp/version; type changes can invalidate financial/reference assumptions. |
| ProgressPayments | CRUD, four Persian types, advance number zero, approval-derived status, creator/editor codes and UTC timestamps, allocation guards. | No stale-form version; monetary and duplicated-number limits disagree; date validation/display consistency gaps. |
| Principals | List/create/edit, active state, duplicate-name prechecks. | No delete or permission UI; missing endpoint authorization; entity-graph binding and concurrent uniqueness risks. |
| Attachments | Upload/download, SQL metadata, filesystem storage, 20 MB configured maximum, extension checks, generated names and path containment. | No module authorization or dedicated delete; failed-copy/contract-delete orphan risks; content safety/durability unverified. |
| Contract API | GET list/by-ID, POST, PUT, DELETE. Many input fields mapped; expected delete conflicts caught. | Missing PrincipalId mapping, unawaited async Add, cyclic entity JSON, no module authorization. It is not MVC-equivalent. |
| Home/diagnostics | Navigation landing page, authenticated TestPermission action, Development Swagger, static api/health and api/Test. | No real financial dashboard, database readiness or operational monitoring suite. |
| Authentication/authorization | Negotiate with middleware; Module:Contracts, Module:ProgressPayments and Module:Payments; external personnel view and UserPermissions lookup. | No fallback protection; alternate endpoints uncovered; no administration/provisioning workflow; view/table absent from migration provisioning. |
| Audit | Invoice creator/editor metadata, contract creator, attachment upload timestamp. | No comprehensive audit event trail; payment/principal attribution absent. Approved development hard deletion remains unchanged. |

## Checked-in migration chain

Source-file sequence only; not a queried database history:

1. `20261025191908_InitialContractInvoiceSchema`
2. `20261027185901_AddPrincipalsAndContractRelationship`
3. `20261029083324_AddContractAttachments`
4. `20261030061925_RenameProgressPaymentsToInvoice`
5. `20261030121948_AddPaymentFinancialFields`
6. `20261030175050_ReplacePaymentsWithPaymentDocumentsAndAllocations`
7. `20261101185952_StandardizeProgressPaymentApprovalAndAudit`
8. `20261106083816_AddPaymentDocumentType`
9. `20261115192627_AddPaymentContractAllocations`
10. `20261209094951_UpdateHeaderTable`

The snapshot includes dbo.Header and contract decimal(19,0), but retains decimal(18,2) for invoice/payment money and has no current identity/permission entities. Runtime PrincipalId/CreatedAt nullability also differs. The personnel view is an external dependency without checked-in DDL. See [DATABASE.md](docs/DATABASE.md) for data impact; do not generate or execute changes merely to reconcile this list.

## Remaining verification and hardening

Priorities correspond to the review report:

1. Close endpoint authorization and principal graph-binding gaps; define provisioning and endpoint access expectations.
2. Reconcile runtime EF model, snapshot, target database and approved money/accounting rules. Inspect destructive migration impact and historical data before an approved forward plan.
3. Correct API async/mapping/serialization and direct-allocation deletion/type transitions.
4. Establish real SQL Server regression/concurrency tests: competing Full/Partial allocations, overlap, stale versions, approval races, duplicate references, rollback, migrations, null/legacy data, auth denials and file failure cleanup.
5. Assess dependency advisories; handle nullable contracts rather than suppressing warnings. Improve validation recovery, precise advisory totals, errors/diagnostics and audit coverage after requirements decisions.
6. Verify hosting/Negotiate/TLS, SQL privileges/isolation, view ownership, permission data, Data Protection persistence/sharing, file ACLs/backups and representative-volume performance in an explicitly authorized target.

These are recommendations, not implementation authorization. No production-readiness or concurrency-test pass is claimed.

## Documentation discrepancy register

| Document | Resolution in this audit |
| --- | --- |
| README.md | Corrected document/allocation model, Windows authentication, partial permission coverage, setup dependencies and build/test evidence. |
| SYSTEM_ARCHITECTURE.md | Updated composition, identity, contracts/Header, direct allocations, audit fields, model drift, query limitations and configuration. Existing architectural organization retained. |
| docs/ARCHITECTURE.md | Replaced obsolete active legacy Payment and three-field API descriptions; retained concise layer/UI guide. |
| docs/DOMAIN.md | Replaced obsolete ContractCode/English invoice types/legacy overpayment descriptions with current entities and explicit requirements conflicts. |
| docs/DATABASE.md | Replaced nonexistent October 8-15 chain with actual ten migrations; documented drift and data-impact concerns instead of asserting an obsolete duplicate-index defect. |
| docs/AI_CONTEXT.md | Updated handoff facts and safe boundaries; removed claims that overpayment is generally unrestricted and authentication absent. |
| docs/ROADMAP.md | Separated implemented features from approval/verification backlog; did not reopen approved payment rules. |
| PAYMENT_MODULE_ANALYSIS.md | Added dated implementation/conflict notice; original approved rules and historical analysis remain intact. Historical future-tense observations are not current status. |
| AGENTS.md | Corrected stale authentication/stack/current-model observations while retaining approval, database and approved-rule safeguards. |
| backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md | New report with all requested 13 sections, severity/status table, detailed evidence, recommendations, confidence and verification results. |

The short legacy guides required substantial factual replacement because their central entities and migration IDs no longer existed. Their headings and useful safety conventions were retained. No separate PROJECT_DOCUMENTATION.md was added because SYSTEM_ARCHITECTURE.md already provides comprehensive project documentation.

## Final documentation verification

Final checks: git diff --check passed with no whitespace errors (Git emitted LF-to-CRLF conversion notices for Markdown files). All 11 documentation files were checked: zero broken local links, 13 required review sections, 29 issue-detail entries, and matching severity totals (10 High, 15 Medium, 3 Low, 1 Improvement; no Critical). The original payment specification body from section 1 onward was compared with HEAD and is unchanged apart from newline normalization; only the dated notice was added. Git inspection confirmed ten modified existing Markdown files plus the new backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md, with no tracked non-Markdown changes. No implementation fixes are part of this audit.
