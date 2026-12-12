# Engineering rules

How this repository is maintained. These apply to **code and docs in this repo**, not to every consumer of the `canon/` datasets.

## 1. Canon is the product; apps are consumers

The JSON under [`canon/`](../canon/) is the published demo universe. Hugo and the Blazor export app embed and project that data. Other projects may read `canon/` directly without using this solution.

Channel responsibilities for the bundled consumers: [product-surfaces.md](./product-surfaces.md).

## 2. Test boundary changes

When you change canon validation, CSV export, the Hugo content generator, or export HTTP endpoints, add or update automated tests. Prefer contract or integration coverage at those boundaries.

Testing stack: xUnit v3, NSubstitute — see [README](../README.md) and [`.cursor/rules/testing.mdc`](../.cursor/rules/testing.mdc).

## 3. Explicit errors at API boundaries

Export and validation endpoints must not swallow failures. Use RFC 7807 Problem Details for API errors. When `Export:PublicApiEnabled` is `false`, endpoints are not registered (404).

See [export-api.md](./export-api.md) and the README security note.

## 4. Docs and schemas match code

If behaviour changes, update the living doc or schema in the same change (or revert the code). Stale docs are worse than none.

Authoritative artefacts:

| Concern | Location |
|---------|----------|
| Dataset files | `canon/*.json` |
| JSON Schema | `canon/schema/canon-schema.json` |
| CRM CSV columns | `canon/schema/crm-export-schema.json` |
| Join graph | [entity-relationships.md](./entity-relationships.md) |
| Validation codes | [validation-rules.md](./validation-rules.md) + `CanonValidator.cs` |
| HTTP export | [export-api.md](./export-api.md) |
| Past decisions | [adr/](../adr/) |

## 5. Issues and pull requests

File work with the GitHub issue forms under [`.github/ISSUE_TEMPLATE/`](../.github/ISSUE_TEMPLATE/) (story, bug, chore). Blank issues remain allowed. The issue is the input for Cursor Plan mode, then Agent mode.

Labels use the same taxonomy as other solo-dev-board repos: `type/*`, `priority/*`, `status/*`, `size/*`. Forms apply a type, `status/todo`, and a default priority; adjust size and priority on the issue after filing. Dependabot PRs use `type/chore`.

Pull requests use [`.github/pull_request_template.md`](../.github/pull_request_template.md) and should close the issue they implement.

## What we dropped

This repo no longer uses GitHub Spec Kit. There is no requirement for a feature spec, plan, or tasks file before implementation. Use GitHub issues and the docs above for intent.

Historical Spec Kit packs live under [`archive/specs/`](../archive/specs/) (frozen, not maintained).

## 6. Agent and editor tooling

Cursor rules under [`.cursor/rules/`](../.cursor/rules/) and the agent guide in [`AGENTS.md`](../AGENTS.md) define how assistants and contributors using Cursor should work in this repository. Project skills live in [`.agents/skills/`](../.agents/skills/); Aspire and .NET workflow skills load from Cursor plugin bundles configured in [`.cursor/settings.json`](../.cursor/settings.json).

When you change dev container features, test conventions, skill routing, or Hugo/Playwright bootstrap scripts, update `AGENTS.md`, the relevant `.cursor/rules/*.mdc` files, and this section if maintenance expectations shift.

## 7. Dependency and toolchain pins

| Concern | Location | Who updates it |
| --- | --- | --- |
| NuGet (central versions) | [`Directory.Packages.props`](../Directory.Packages.props) | Dependabot (grouped PRs) or explicit maintainer/agent work |
| Aspire CLI config and AppHost SDK alignment | [`aspire.config.json`](../aspire.config.json) and related generated or CLI-managed files | Maintainer via **`aspire update`** (not by hand-matching NuGet versions) |
| .NET SDK selection | [`global.json`](../global.json) | Deliberate migration only |
| Dev container tools | [`.devcontainer/devcontainer.json`](../.devcontainer/devcontainer.json) features and [`.devcontainer/devcontainer-lock.json`](../.devcontainer/devcontainer-lock.json) | Dev container or feature bumps |

**Aspire hosting** — `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet` sit on the Aspire 17 line ([ADR-0015](../adr/adr-0015-aspire-17-apphost-sdk.md)). Dependabot may bump those package versions in `Directory.Packages.props`; that is expected. Finishing the upgrade is a **manual** step: run `aspire update` from the repo root, review its changes, then build and test. Do **not** edit `aspire.config.json` (for example `sdk.version`) only to match the new NuGet versions; that can skip or fight what `aspire update` is meant to apply. Semver-major `Aspire.*` moves remain a deliberate migration (ADR, dev container CLI, skills), not routine Dependabot churn.

**Dev container restore** — `postCreateCommand` runs [`.devcontainer/post-create.sh`](../.devcontainer/post-create.sh), which restores `Turpinverse.slnx`; do not duplicate restore in other lifecycle hooks unless a feature change requires it.

**Agents** — Use [`update-dependencies`](../.agents/skills/update-dependencies/SKILL.md) for in-scope NuGet and toolchain work per [`AGENTS.md`](../AGENTS.md). When a change set includes `Aspire.Hosting.*` version bumps without a maintainer-run `aspire update`, note that Aspire config alignment is still outstanding; do not "fix" it by syncing `aspire.config.json` to the package versions.
