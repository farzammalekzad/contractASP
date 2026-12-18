# AI coding-agent handoff

Reviewed 2026-12-18. Read [AGENTS.md](../AGENTS.md), [SYSTEM_ARCHITECTURE.md](../SYSTEM_ARCHITECTURE.md), [DEVELOPMENT_STATUS.md](../DEVELOPMENT_STATUS.md), and the [review report](../backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md). Payment requirements are owned by [PAYMENT_MODULE_ANALYSIS.md](../PAYMENT_MODULE_ANALYSIS.md); original baseline observations in that specification are historical.

## Current state to preserve

One .NET 10 MVC/Razor application, Persian RTL, SQL Server, Bootstrap, Jalali datepicker and plain JavaScript. Contracts map to dbo.Header, statements to dbo.invoice. Payments use documents with invoice allocations and newer direct contract allocations; legacy Payment source is ignored/unregistered.

Negotiate Windows Authentication and database-backed Module:Contracts, Module:ProgressPayments and Module:Payments policies are implemented. CurrentUserService maps Windows account name to personnel code using VpersonalTehranBushehr. No Identity/role-management system or permission UI is present. Alternate API/principal/attachment endpoints are not covered by module policies; no fallback policy exists.

Preserve payment Full-preview tokens/confirmation, unchanged Full amount semantics, header rowversion, ordered locking, transactions, server decimal authority and recoverable failures. Contract/invoice deletion guards and restricted FKs remain; the newer direct-allocation deletion path has a missing friendly guard. Invoice creator/editor metadata is server-derived. No broad audit history exists.

## Current technical debt / limitations

- Runtime money mappings use decimal(19,0), while validators/approved rules require decimal(18,2); snapshot and runtime model also disagree on nullability and identity entities.
- New direct contract allocations move three fields and include their sum in totals, conflicting with approved independent-field rules. Seek an approved change record; do not silently change code or the specification.
- Contract API lacks PrincipalId mapping, does not await asynchronous creation, returns entity graphs and lacks module authorization.
- Principal entity-graph binding, incomplete endpoint authorization and identity/provisioning assumptions need attention.
- Migration risks include missing principal backfill, dropped financial fields without transfer, empty document direction defaults and monetary scale conversion.
- No automated tests or SQL concurrency evidence; source has financial protections, so do not claim unrestricted overpayment simply because legacy PaymentService remains.
- Error handling/logging, file lifecycle, date/length/precision validation, nullable contracts, advisory JS totals and form recovery are uneven. Lists/query shapes need performance measurement.
- Build succeeds with 25 warnings (three dependency advisories, 22 nullable warnings). Syntax check passes. Neither establishes runtime/database correctness.

## Working conventions

Inspect the current tree/source before changes and preserve unrelated work. Keep explicit DTO mapping, service validation, antiforgery, existing UI conventions and database integrity. Use actual current mappings rather than old ContractCode/Title/Amount documentation. Return invalid forms with input/selection data intact. Inspect both MVC and API paths before assuming parity.

Do not change approved business rules, run migrations, edit applied migrations, alter schemas/data, commit or push without applicable explicit approval. Documentation recommendations do not authorize fixes. The 2026-12-18 audit changed Markdown only, with ordinary ignored build outputs. Production schema, hosting/Negotiate, permission data, concurrency, storage durability and browser acceptance remain unverified.
