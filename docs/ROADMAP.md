# Roadmap

Reviewed 2026-12-18. This is a prioritized proposal, not implementation or deployment authorization. See [status/evidence](../DEVELOPMENT_STATUS.md) and [the review report](../backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md).

## Completed MVP

Implemented in source; not a claim of exhaustive acceptance testing:

- Contract, invoice and payment-document MVC CRUD with Persian RTL lists/details/forms.
- Principal list/create/edit and contract attachment upload/download.
- Contract type/display mapping, active principal validation, related-contract rules and creator personnel attribution.
- Invoice approval status, creator/editor timestamps/codes and allocation-aware protections.
- Transactional payment document aggregates, Full/Partial modes, protected previews/confirmation, ordered SQL locks and document rowversion.
- Document direction and direct contract allocations, with unresolved conflicts against the older approved payment specification.
- Negotiate Windows Authentication and three MVC module permission policies, with incomplete alternate-endpoint coverage.
- Payment pagination and local page filtering; Development Swagger and basic liveness.
- Updated source-backed documentation and a successful no-restore build with warnings; no automated suite yet.

## Remaining hardening and next phases

1. **Release priority:** define/enforce complete endpoint authorization, constrain principal input binding, and verify personnel/permission provisioning. Authentication already exists; the task is coverage and correctness.
2. **Financial/data priority:** resolve runtime/snapshot/schema precision and nullability drift, identify approval for direct contract allocation rules, and assess migration data effects. Do not reopen already approved rules as if none existed.
3. **Correctness priority:** repair Contract API async/mapping/serialization, direct-allocation delete errors, contract-type transition invariants, validation recovery and exact decimal previews under an approved task.
4. **Verification priority:** establish real SQL Server tests for financial races, stale forms, rollback, migrations, constraints and fractional money; add authorization/API/MVC regression and attachment-failure cases. Preserve historical deployment reports without treating them as current proof.
5. **Dependency priority:** assess the build's OpenAPI/PKCS advisories and plan compatible approved updates. Review nullable contracts rather than suppressing warnings.
6. **Operational priority:** centralized unexpected errors, useful safe diagnostics, explicit audit requirements, file lifecycle/durability, TLS/Windows-auth host configuration, Data Protection persistence and database readiness.
7. **Measured scaling and maintenance:** SQL projections/paging/search, batched payment queries, async/cancellation where useful, consistent precision/localization, and focused removal of inactive legacy/duplicated forms.

No obsolete duplicate ContractCode-index remediation is proposed: those migration IDs are absent from this chain. Financial audit/voiding or reversal requirements must be separately approved; the existing development hard-delete policy has not been revoked. Retain MVC/Razor and Persian RTL unless an explicit architecture decision changes them.
