# FreeAgent payroll playbook (reference only)

Turpinverse does **not** ship payslip JSON. FreeAgent creates pay periods and payslips in the product UI; the public API does not support upserting payslips from external fixtures.

Use this playbook when configuring a **UK company** sandbox for [FreeAgent.NET](https://github.com/markheydon/freeagent-dotnet) liability and payslip read samples.

## Company

- Jurisdiction: United Kingdom.
- At least **two completed pay periods** with payslips visible in the UI.

## Liability payment timing

Between the **previous** and **latest** pay period:

- Record one **unpaid** payroll liability payment (so `liability paid` / `liability unpaid` samples both have a realistic target).
- Optionally record a **paid** liability in an earlier period for contrast.

## What consumers should do

1. Load Turpinverse canon for contacts, projects, and commercial documents only.
2. Complete payroll setup in the FreeAgent UI per steps above.
3. Map FreeAgent payroll IDs in the consumer; do not expect matching rows in `canon/`.

## Related

- [canon/README.md](../canon/README.md#freeagentnet-seedable-vs-reference-only) — seedable vs reference-only datasets.
- [product-surfaces.md](./product-surfaces.md) — Hugo/Blazor vs canon-only channel split.
- Issue [turpinverse#115](https://github.com/markheydon/turpinverse/issues/115) — accounting fixtures scope.
- FreeAgent.NET console smoke harness: [freeagent-dotnet#222](https://github.com/markheydon/freeagent-dotnet/issues/222).