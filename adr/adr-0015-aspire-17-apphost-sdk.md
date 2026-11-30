---
title: "ADR-0015: Aspire 17 AppHost packaging"
status: "Accepted"
date: "2026-11-30"
authors: "Turpinverse maintainers"
tags: ["aspire", "orchestration"]
supersedes: "adr-0014-aspire-project-v2"
superseded_by: ""
---

# ADR-0015: Aspire 17 AppHost packaging

## Status

**Accepted**

## Context

Turpinverse ran Aspire CLI 17 with NuGet packages and `Aspire.AppHost.Sdk` still on 13.6.x (see [ADR-0014](adr-0014-aspire-project-v2.md)). Aspire 17 obsoletes `Aspire.AppHost.Sdk` (diagnostic ASPIRE012) in favour of `Microsoft.NET.Sdk` with explicit `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet` package references. The web resource already uses `AddDotnetProject`; the obsolete AppHost SDK still pulled in a `ProjectReference` to `Turpinverse.Web` for generated `Projects.*` metadata.

## Decision

- Pin Aspire hosting packages to **17.0.0** in central package management (`Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`).
- Change `Turpinverse.AppHost` to `Microsoft.NET.Sdk`, reference those packages, and remove the `Turpinverse.Web` project reference from the AppHost (launch remains via `AddDotnetProject` only).
- Drop `ASPIREDOTNETPROJECT001` suppressions (removed in Aspire 13.6+).
- Use repository-root [`aspire.config.json`](../aspire.config.json) as the sole CLI config; remove the duplicate under `src/Turpinverse.AppHost/`.

## Consequences

### Positive

- Aligns CLI, NuGet, and AppHost build with Aspire 17
- Stable `Aspire.Hosting.Dotnet` pin replaces the 13.6 preview package from ADR-0014
- Clearer AppHost graph without redundant project references

### Negative

- Contributors need Aspire CLI 17+ for orchestration features the bundle expects
- Future Aspire major upgrades remain deliberate (Dependabot ignores `Aspire.*` semver-major)

## Alternatives Considered

**Bump SDK to 17.0.0 but keep `Aspire.AppHost.Sdk`** — rejected; would retain ASPIRE012 and defer the documented migration.

**Staged upgrade (packages first, SDK later)** — rejected; the AppHost surface is small enough to complete ASPIRE012 in one pass.