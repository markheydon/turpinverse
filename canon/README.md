# Turpinverse canon datasets

Fictional Dick Turpin universe demo data: personas, organisations, deals, cases, timeline, career, articles, and more. **This folder is the product.** The Hugo site and Blazor export app in this repository are optional consumers; you can use these JSON files from any other project.

## Quick start

1. Clone or submodule this repository (or copy this `canon/` folder).
2. Read `canon.json` for the dataset version.
3. Load the entity files listed below. Property names are **camelCase** JSON. Dataset version in `canon.json` is currently `1.10.0`.
4. Validate against [`schema/canon-schema.json`](schema/canon-schema.json) if your toolchain supports JSON Schema.
5. For CRM-shaped CSV columns (optional), see [`schema/crm-export-schema.json`](schema/crm-export-schema.json).

Example (relative path from another repo):

```text
../turpinverse/canon/personas.json
../turpinverse/canon/organisations.json
```

## Files

| File | Contents |
|------|----------|
| `canon.json` | Dataset version |
| `personas.json` | Characters (CRM: contacts source) |
| `organisations.json` | Accounts source; includes `registeredOffice` and optional `roles[]` |
| `products.json` | Product/service catalogue (price book) |
| `leads.json` | Pre-contact CRM prospects and qualification pipeline |
| `activities.json` | CRM interaction history (calls, emails, meetings, tasks, notes) |
| `expenses.json` | Employee out-of-pocket costs (billable markup, optional `hasReceipt` / `receiptFile`) |
| `fixtures/receipt.png` | Shared receipt bytes for expenses with `hasReceipt: true` |
| `project-tasks.json` | Delivery tasks under projects |
| `timeslips.json` | Hours logged against tasks |
| `quotes.json` | Sales quotes and estimates with nested line items |
| `sales-orders.json` | Sales orders with nested line items (optional `quoteId` on lines) |
| `invoices.json` | Sales invoices (accounts receivable) with nested line items |
| `bills.json` | Supplier bills (accounts payable) with nested line items |
| `payments.json` | Payments settling invoices or bills (`invoiceId` XOR `billId`) — not bank explanations |
| `notes.json` | Accounting notes on contacts or projects (distinct from CRM activities) |
| `bank-accounts.json` | Logical bank accounts (id and name only) |
| `bank-transaction-explanations.json` | Bank line explanations after a matching transaction exists |
| `credit-note-reconciliations.json` | Credit note allocations against invoices |
| `price-list-items.json` | FreeAgent-style price list rows (not `products.json`) |
| `stock-items.json` | Stock opening quantities and balances **(reference-only)** |
| `recurring-invoices.json` | Recurring invoice templates **(reference-only)** |
| `capital-assets.json` | Capital asset register (purchase and disposal dates) |
| `credit-notes.json` | AR credit notes with nested line items |
| `tax-rates.json` | UK VAT reference rates |
| `events.json` | Timeline |
| `aliases.json` | Alternate identities |
| `deals.json` | Pipeline opportunities |
| `cases.json` | Support tickets |
| `projects.json` | Project catalog |
| `experience.json` | Career history groupings |
| `education.json` | Education records |
| `achievements.json` | Achievement catalog |
| `articles.json` | In-universe articles |
| `galleries.json` | Image galleries |
| `professional-extras.json` | Intro, about, skills, contact, socials |
| `tone-guidelines.json` | Humour rules and forbidden patterns |
| `schema/canon-schema.json` | JSON Schema for all record types |
| `schema/crm-export-schema.json` | CSV column contract for CRM import |

## FreeAgent.NET: seedable vs reference-only

[FreeAgent.NET](https://github.com/markheydon/freeagent-dotnet) maps Turpinverse ids; it does not own canon. Use this table when building sandbox seeders ([issue #115](https://github.com/markheydon/turpinverse/issues/115)).

When the seeder creates **one contact per organisation**, read [One contact per organisation (seeders)](../docs/entity-relationships.md#one-contact-per-organisation-seeders) for expected persona splits on linked rows and how to resolve `note-001`.

| Dataset | Typical consumer use |
|---------|---------------------|
| Expenses (with `receiptFile`), bills (rebill, hire purchase), notes, bank explanations, credit reconciliations, price list items, capital assets | **Seedable** — POST via public API where supported |
| `stock-items.json`, `recurring-invoices.json` | **Reference-only** — stock and recurring invoice create are read-only in the FreeAgent API today |
| Payroll | **Doc only** — [freeagent-payroll-playbook.md](../docs/freeagent-payroll-playbook.md); no payslip JSON |

Console smoke harness changes stay in [freeagent-dotnet#222](https://github.com/markheydon/freeagent-dotnet/issues/222).

## How records join

Membership, deals, cases, projects, and export behaviour are documented in human-readable form:

- [docs/entity-relationships.md](../docs/entity-relationships.md) — join graph (Mermaid)
- [docs/validation-rules.md](../docs/validation-rules.md) — automated rule codes (VR-001 through VR-116)

**Contact export rule:** one CSV row per `(persona, organisation)` membership when using this repo's Blazor exporter — not one row per person.

## Voice and tone

Copy conventions (modern names, euphemism, legend-first humour): [docs/universe-voice.md](../docs/universe-voice.md).

## CSV instead of JSON

This repository's Blazor app can filter and download CRM CSV. HTTP contract: [docs/export-api.md](../docs/export-api.md). Run locally via `dotnet run --project src/Turpinverse.AppHost` (see root [README](../README.md)).

## Human-readable showcase

The public site at [turpinverse.uk](https://turpinverse.uk) is generated from this canon. Channel split: [docs/product-surfaces.md](../docs/product-surfaces.md).

## Not current

Historical Spec Kit feature packs under [`archive/specs/`](../archive/specs/) are frozen and **not** the source of truth. Use this folder and `docs/` instead.

## Licence

MIT — see [LICENSE](../LICENSE).
