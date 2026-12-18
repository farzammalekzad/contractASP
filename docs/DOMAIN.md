# Domain model

Reviewed 2026-12-18. These are current source facts. Approved payment rules remain in [PAYMENT_MODULE_ANALYSIS.md](../PAYMENT_MODULE_ANALYSIS.md); discrepancies below require explicit resolution.

## Contract

Contract maps to dbo.Header. Fields include ContractNo (required database value, unique, maximum 50), Topic, ProjectCode, Price, AdvancePaymentAmount, date strings, manager/sponsor personnel codes, ContractYear, Status/Active, PrincipalId/PrincipalName, letter metadata, Type, related contract number, OutSourcePrice and LogSavePersonalCode. Many entity fields are nullable while DTOs/services require selected values. PrincipalId is nullable in the runtime entity but service-required and still required in the snapshot.

Persian types درآمدی، هزینه‌ای، داخلی map to stored INCOME/COST/INTERNAL. Active is derived from status جاری. ContractNo cannot change on edit. Only cost contracts may reference an INCOME/INTERNAL contract by number; that reference has no database self-FK. Creator code is derived from the current Windows personnel mapping. No contract last-editor/timestamp/concurrency metadata is implemented.

## Progress payment

ProgressPayment belongs to a contract and maps to dbo.invoice with legacy column names. It includes PaymentNo, Title, PaymentType, period/request/approval correspondence dates/numbers, ProposedAmount, nullable ApprovedAmount, derived Status and denormalized Header_ContractNo. Types are موقت، قطعی، تعدیل، پیش پرداخت. Advances normalize number to zero; other numbers are positive. ContractId/PaymentNo is unique.

Positive approval needs approval correspondence; approval cannot exceed proposed amount. Status is NotApproved, PartiallyApproved or FullyApproved. Allocated invoices cannot change contract/number/type, lose approval, reduce approval below allocations or be deleted. Creator/editor personnel codes and UTC timestamps exist. No stale-form rowversion exists on invoices.

## Payment

The active aggregate is PaymentDocument, not legacy Payment. Header: unique required reference (100), Jalali date (20), direction/type (30), positive TotalAmount, optional Description (500), RowVersion and two detail collections.

| Detail | Link and fields | Current calculation |
| --- | --- | --- |
| PaymentAllocation | One invoice/document, Full or Partial, positive AllocatedAmount; VatReceivable, RadiationAllowance, ForeignMission | AllocatedAmount reduces invoice approval balance; the three ancillary fields do not. |
| PaymentContractAllocation | One contract/document; GoodPerformance, InsuranceDeposit, ObligationsDeposit | The three-field sum consumes document total. |

Both collections have unique document/target pairs. A document needs at least one row across the two collections. Contract-only documents are allowed by current code. Receipt from principal requires INCOME; payment to contractor requires COST; INTERNAL is rejected. Invoice selection otherwise requires positive approval and remaining balance, without status filters. Full amounts require protected review/confirmation and fresh validation; unchanged Full values are retained. Partial may equal the full available amount.

**Requirements conflict:** the approved model keeps all six fields independent per invoice allocation and excludes all six from totals. The new direct rows, changed totals and zero-scale storage were not supported by a superseding approved document in this checkout. Current validators still permit two decimal IRR values; do not reinterpret implementation drift as approval.

## Principals, attachments and identity

Principals store name, codes/contact data and Active, with list/create/edit but no delete. Name uniqueness is checked by service only. Contract attachments store original/generated names, content type, size, document type and UTC upload time; bytes live outside SQL. No uploader code is stored.

PersonalInfo is a keyless projection of VpersonalTehranBushehr. NetworkUserName maps to HrmPersonelCode after domain stripping. UserPermission stores PersonalCode, ModuleName and IsAllowed; any allowed matching row grants the module. Neither a role hierarchy nor permission-management UI is implemented. No EF relationship/unique key is configured between these identity records.

## Relationships and deletion

```text
Principal -> Contracts -> Invoices -> Invoice allocations <- PaymentDocuments
                       -> Attachments
             Contracts -> Contract allocations          <- PaymentDocuments
```

Invoice/allocation relationships restrict deletion. The service explicitly removes both allocation collections and the document in one confirmed, version-checked transaction. Contract deletion checks invoices and related contract numbers; direct allocations are blocked by a restrictive FK but lack a friendly service guard. Attachment metadata cascades with contract deletion, while file cleanup does not. No blanket financial cascade or automatic redistribution is implemented.

Dates remain Jalali strings; technical timestamps use UTC. No duration field or financial reporting/export subsystem was established by this review. A complete audit-event history is absent; the approved development payment hard-delete policy is unchanged.
