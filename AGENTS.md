# FlamingArrow — Project Instructions

## Identity & Scope
- **Mod Name:** Flaming Arrow | **Mod ID:** `flamingarrow` | **Namespace:** `FlamingArrow`
- **Architecture:** Approach A (`flamingarrow:arrow-*` items, `EntityFlamingArrow`, `EntityCharredArrow`, 1 Harmony postfix on `ItemBow.OnHeldInteractStep`).
- **Single Source of Truth:** [SPECS.md](SPECS.md) | **Implementation Plan:** [docs/superpowers/plans/2026-12-21-flaming-arrow.md](docs/superpowers/plans/2026-12-21-flaming-arrow.md)

## Tech Stack & Paths
- **Target:** Vintage Story `1.22.7` (`stable122`, `L:\Vintage Story\Vintagestory1.22`), `.NET 10.0` (`net10.0`), `0Harmony`, `xUnit`.
- **Portability Target:** `1.23.0`-ready (`pre123`, `L:\Vintage Story\VintagestoryPre1.23.0`).
- **Planned Layout:** `src/` (C# mod), `assets/flamingarrow/` (JSON/shapes/lang), `tests/FlamingArrow.Tests/` (pure-logic & asset-contract tests).

## Project Gotchas & Invariants
- **DLL References:** All Vintage Story / Harmony `<Reference>` entries in `FlamingArrow.csproj` MUST set `<Private>false</Private>`.
- **1.23 Side Isolation (`BR-05`):** ZERO `Vintagestory.API.Client`, `Cairo`, or `OpenTK` references in `FlamingArrowModSystem` or any server-reachable universal type. Put client particles/visuals only in `FlamingArrowClientModSystem` (`ShouldLoad(EnumAppSide.Client)`).
- **Explicit Domains & Tags:** Prefix all cross-domain asset codes with `game:` or `flamingarrow:`. Arrow item codes MUST start with `arrow-` (`1.22.7` `ItemBow.GetNextArrow`) AND declare `tags: ["arrow"]` (`1.23`).
- **Harmony Cleanup:** `Dispose()` MUST call `harmony?.UnpatchAll(Mod.Info.ModID)` — never parameterless `UnpatchAll()`.
- **No `despawn` on Mod Projectiles:** Never attach `despawn` behavior to `charredarrow.json` (permanent marker) or `flamingarrow.json` (C#-managed 600s despawn only when extinguished).
- **World Protections:** Always check `world.Claims.TryAccess` and `World.Config.GetBool("allowFireSpread", true)` before igniting blocks or `IIgnitable`s.
- **Total Fire DPS:** Vanilla `Entity.IsOnFire` deals `0.5` DPS for `12s`. `FireDotSystem` treats configured DPS (`1.0`/`1.5`/`2.25`) as **total** fire DPS and refreshes `IsOnFire` past 12s for `resin` (`14s`).
- **No Guessing Vanilla Assets/APIs:** Inspect live assets/APIs with `vsmodtoolkit` (`vs_search_assets`, `vs_read_asset`, `vs_search_api`, `vs_decompile_type`).

## Verification Commands
- `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
- `dotnet build FlamingArrow.csproj`
- `vs_validate_mod` (`version: "stable122"`, `buildCode: true`)
- `vs_run_smoke_test` (`version: "stable122"`, `mode: "server"`, `buildCode: true`)

## Serena Memories
- `project_overview`, `design_requirements`, `architecture_decisions`
