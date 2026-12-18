# Database

Reviewed 2026-12-18. This guide describes checked-in source, not a queried SQL Server instance. See [the report](../backend/ContractInvoice.Api/CODE_REVIEW_REPORT.md) for precise evidence and [status](../DEVELOPMENT_STATUS.md) for deployment limits.

## Schema

AppDbContext uses SQL Server. Active entity tables are Principals, dbo.Header (Contract), dbo.invoice (ProgressPayment), ContractAttachments, PaymentDocuments, PaymentAllocations, PaymentContractAllocations and runtime UserPermissions. PersonalInfo is a keyless view mapping to VpersonalTehranBushehr. Legacy Payment is explicitly ignored even though its DbSet/navigation declarations remain.

| Parent | Dependent / FK | Runtime delete behavior |
| --- | --- | --- |
| Principals | Header.PrincipalId | Restrict; current runtime FK nullable, service requires active principal, snapshot required. |
| Header | invoice.ContractId | Restrict |
| Header | ContractAttachments.ContractId | Cascade metadata only |
| PaymentDocuments | PaymentAllocations.PaymentDocumentId | Restrict |
| invoice | PaymentAllocations.ProgressPaymentId | Restrict |
| PaymentDocuments | PaymentContractAllocations.PaymentDocumentId | Restrict |
| Header | PaymentContractAllocations.ContractId | Restrict |

Unique indexes cover ContractNo, PaymentReferenceNo, invoice ContractId/No, invoice-allocation document/invoice pair, and contract-allocation document/contract pair. Target-FK indexes support balances/relationships. Principal name and permission personnel/module pair have no unique index. Related-contract numbers have no self-FK.

Payment checks require positive header/invoice-allocation amounts, valid Full/Partial enum values and nonnegative financial fields. Aggregate balances, minimum row count and approval limits are service rules; SQL row checks do not prove cross-row invariants. PaymentDocument has SQL rowversion. No rowversion exists on contracts, principals or invoices.

Invoices retain explicit legacy mappings: No, Type, InvoiceStartDte, InvoiceEndDte, OceRequestLetterNo/Date, PrincipalApprovedLetterNo/Date, RequestPrice, ApprovedPrice and Header_ContractNo. ContractNo allows 50 characters while Header_ContractNo allows 30. Business dates are strings; payment dates are validated as Jalali, not stored as Gregorian DateTime.

### Runtime model versus snapshot

| Concern | Current source | Latest migration/snapshot |
| --- | --- | --- |
| Contract table and amounts | dbo.Header; decimal(19,0) | Matches December table/amount change. |
| Invoice/payment amounts | decimal(19,0) | Snapshot retains decimal(18,2); no corresponding forward migration found. |
| Money validation / approved rule | PaymentPersistence permits decimal(18,2); approved specification requires it | Runtime zero scale conflicts; fractional conversion/data impact untested. |
| PrincipalId | Nullable entity/FK; service requires valid active principal | Required int in snapshot. |
| Invoice CreatedAt | Nullable DateTime in entity | Required in snapshot; original audit migration also supplies SYSUTCDATETIME default, not represented by current configuration. |
| Invoice schema | Explicit dbo | Snapshot uses unqualified invoice. |
| UserPermissions | DbSet and convention table | No entity in snapshot or provisioning migration. |
| Personnel view | Keyless VpersonalTehranBushehr | No checked-in view DDL or provisioning instructions. |

These are confirmed source discrepancies, not a claim that the deployed database lacks manually provisioned objects. Inspect the authorized target before planning any reconciliation. Do not generate a broad migration or apply changes during an audit.

## Checked-in migration history

| ID | Name | Effect and data considerations |
| --- | --- | --- |
| 20261025191908 | InitialContractInvoiceSchema | Initial contracts, progress payments and legacy payments. |
| 20261027185901 | AddPrincipalsAndContractRelationship | Adds required PrincipalId and Principals/FK; no populated-contract backfill. |
| 20261029083324 | AddContractAttachments | Adds attachment metadata and cascading contract FK. |
| 20261030061925 | RenameProgressPaymentsToInvoice | Renames statement table/legacy columns and relationship/index names. |
| 20261030121948 | AddPaymentFinancialFields | Adds six legacy payment fields and removes reference column. |
| 20261030175050 | ReplacePaymentsWithPaymentDocumentsAndAllocations | Drops legacy Payments; creates documents/allocations, checks, unique indexes, restrictive FKs and rowversion. Historical Development application is user-reported. |
| 20261101185952 | StandardizeProgressPaymentApprovalAndAudit | Adds invoice creator/editor metadata and normalizes approval status via SQL. |
| 20261106083816 | AddPaymentDocumentType | Adds required Type with empty default; preexisting documents need a valid direction before editing under current service rules. |
| 20261115192627 | AddPaymentContractAllocations | Drops three invoice-allocation financial columns and creates contract allocation table; no value transfer/backfill. |
| 20261209094951 | UpdateHeaderTable | Renames Contracts to dbo.Header, recreates FKs/index names and changes contract monetary columns to decimal(19,0). |

Each migration has a generated designer. Historical designers describe that migration's target, not the current runtime model. The latest snapshot omits later identity/permission source additions and other changes. The older documentation's October 8-15 migration IDs and duplicate ContractCode-index finding do not describe this checked-in chain.

### Historical migration risk

- Adding a required principal FK without a backfill can fail on a populated pre-principal database; a successful empty install would not establish safe upgrade behavior.
- The original payment replacement intentionally discards legacy development payments under its specific approved scope. It is not permission to discard newer allocation data.
- The contract-allocation migration drops three financial fields before creating an empty replacement table. Existing nonzero values would be lost if applied without another documented transfer. Down cannot restore them.
- Empty Type defaults are incompatible with the current allowed direction values. Existing documents may require a reviewed data classification; mixed INCOME/COST historical documents need a decision, not an arbitrary label.
- Scale reduction in the Header migration cannot preserve fractional values. Current runtime zero-scale payment/invoice mappings introduce a further mismatch even where SQL columns remain two-decimal.
- Source migration history is not proof of actual applied history, backups, collation, external objects or data quality. No database verification was performed.

## Safety rules

Treat applied migrations as immutable. For approved schema changes, inspect the target environment/history/data and prepare a targeted forward migration with reviewed migration/designer/snapshot changes. Generation and application are separate approvals. Never drop/recreate/reset a database or discard data merely to make the current model run.

Preserve unique indexes, restricted financial relationships, string-date storage, transaction/locking protocol, and approved decimal(18,2) no-rounding rules until explicitly changed. Runtime conflicts are findings to resolve, not permission to normalize requirements silently. Real SQL Server tests are required to establish locking, rowversion, precision, rollback and constraint behavior; in-memory tests cannot do so.
