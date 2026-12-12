# Tech stack

Short reference for Turpinverse technology choices. The demo datasets live in [`canon/`](../canon/). Channel intent (Hugo vs Blazor) lives in [product-surfaces.md](./product-surfaces.md). Rationale for major choices: [adr/](../adr/).

| Layer | Technology |
|-------|------------|
| Runtime | .NET 10 / C# |
| Web app | ASP.NET Core Blazor Server |
| Orchestration | .NET Aspire (AppHost + ServiceDefaults) |
| Public site | Hugo Extended (PaperMod theme) |
| Styling (Blazor) | BlazorBlueprint v4 |
| Charts (Blazor) | BlazorBlueprint charts (ECharts) |
| CSV export | CsvHelper |
| Data | File-based JSON canon in [`canon/`](../canon/) |
| Tests | xUnit v3, NSubstitute, bUnit |

See [README.md](../README.md) for quickstart commands and testing standards.

Contributor and Cursor agent setup (skills, rules, dev container, dependency policy): [`AGENTS.md`](../AGENTS.md), [engineering.md](./engineering.md#6-agent-and-editor-tooling), and [dependency and toolchain pins](./engineering.md#7-dependency-and-toolchain-pins).
