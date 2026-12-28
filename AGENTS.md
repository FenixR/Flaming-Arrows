# FlamingArrow — Project Instructions

Last update-context: 26-12-28 01:35

## Identity & Scope
- **Mod Name:** Flaming Arrow | **Mod ID:** `flamingarrow` | **Namespace:** `FlamingArrow` | **Release:** `v1.0.2` (pending tag/PR on `main`; previous `v1.0.1` at `1516e23`)
- **Repository & License:** [FenixR/Flaming-Arrows](https://github.com/FenixR/Flaming-Arrows) | Split license: **GNU LGPL v3** (code) / **CC BY-NC-SA 4.0** (assets)
- **Architecture:** Approach A (`flamingarrow:arrow-*` items, `EntityFlamingArrow`, `EntityCharredArrow`, `EntityBehaviorEmbeddedArrowheads`, 1 Harmony postfix on `ItemBow.OnHeldInteractStep`).
- **Single Source of Truth:** [SPECS.md](SPECS.md) (`Status: Approved`) | **Docs:** [README.md](README.md), [moddb-page.html](moddb-page.html), [ManualTesting.md](ManualTesting.md), [TestResults.MD](TestResults.MD)

## Tech Stack & Paths
- **Target:** Vintage Story `1.22.7` (`stable122`, `L:\Vintage Story\Vintagestory1.22`), `.NET 10.0` (`net10.0`), `0Harmony`, `xUnit`.
- **Portability:** `1.23.0-pre.3` (`pre123`, `L:\Vintage Story\VintagestoryPre1.23.0`) verified clean (`vs_validate_mod` + `vs_run_smoke_test`).
- **Layout:** `src/` (`Config/`, `Domain/`, `Items/`, `Entities/`, `Systems/`), `assets/flamingarrow/` (`config/handbook/`, `itemtypes/`, `entities/`, `shapes/`, `recipes/`, `lang/`), `tests/FlamingArrow.Tests/` (84 tests), `runmoddedgame.ps1`, `runmoddedgame122.ps1`, `runmoddedgame123.ps1`.
- **Discovery Tools:** Repowise (`.repowise/`) & Graphify (`graphify-out/graph.json`) initialized with git hooks.

## Project Gotchas & Invariants
- **DLL References:** All Vintage Story / Harmony / Newtonsoft `<Reference>` entries in [FlamingArrow.csproj](FlamingArrow.csproj) MUST set `<Private>false</Private>`.
- **1.23 Side Isolation (`BR-05`):** ZERO `Vintagestory.API.Client`, `Cairo`, or `OpenTK` references in `FlamingArrowModSystem` or any server-reachable universal type. Put client particles/visuals only in `FlamingArrowClientModSystem` (`ShouldLoad(EnumAppSide.Client)`), and keep `Dispose()` free of client-only types.
- **Explicit Domains & Tags:** Prefix all cross-domain asset codes with `game:` or `flamingarrow:`. Arrow item codes MUST start with `arrow-` (`1.22.7` `ItemBow.GetNextArrow`) AND declare `tags: ["arrow"]` (`1.23`).
- **Harmony Patching & Cleanup:** Patch only `ItemBow.OnHeldInteractStep` explicitly (never `PatchAll(assembly)`), and `Dispose()` MUST call `_harmony?.UnpatchAll(modId)`.
- **No `despawn` on Mod Projectiles:** Never attach `despawn` behavior to `charredarrow.json` (permanent half-shaft marker) or `flamingarrow.json` (C#-managed 600s despawn only when extinguished).
- **Lit Item Visuals & Particles:** `*-lit-*` items use glowing `flamingarrow-lit-*` shapes (`glow: 255`) and client-ticked flame/smoke particles when held or dropped; `HeldLightHsv` never counts as an open-fire ignition source. In `FlamingArrowClientModSystem.SpawnPlayerHeldArrowParticles`, right hand uses `player.Pos.Yaw + GameMath.PIHALF` and left hand uses `player.Pos.Yaw - GameMath.PIHALF`.
- **Mob Sticking & Loot Pool:** Hit arrows embed into mobs (`Collectible = false`) and register `game:arrowhead-{material}` via `EntityBehaviorEmbeddedArrowheads` (`IHarvestableDrops` + `OnEntityDeath` fallback).
- **World Protections & Ignition:** Require non-null player claims (`world.Claims.TryAccess`) and `World.Config.GetBool("allowFireSpread", true)`; check `GetCombustibleProperties` + `ICombustible` and allow `game:fire` on air or `Replaceable >= 6000` plants.
- **Config Sync & Total Fire DPS:** Server publishes `flamingarrow.json` to `World.Config` (`flamingarrow.config`) for clients. `FireDotSystem` treats configured DPS (`1.0`/`1.5`/`2.25`) as **total** fire DPS and refreshes `IsOnFire` past 12s for `resin` (`14s`).
- **1.22 ↔ 1.23 Single-DLL `TransitionableProperties`:** Never assign `TransitionableProperties.FreshHours`/`TransitionHours` directly in C# (`NatFloat` in `1.22.7` vs `INatFloat` in `1.23.0-pre.3` causes runtime `MissingFieldException`); use `ItemFlamingArrow.CreateBurnTransitionProperties` (cached `FieldInfo.SetValue`).
- **`EntityItem` Sync & Rain Scale:** Always call `entityItem.WatchedAttributes.MarkPathDirty("itemstack")` after replacing `entityItem.Itemstack` in `OnGroundIdle`. `WeatherSystemBase.GetPrecipitation()` returns `0.0`–`0.5` (default `RainExtinguishThreshold = 0.1f`).
- **In-Flight Water Sweep:** `EntityBehaviorPassivePhysics` runs on the server's 60 Hz `AddPhysicsTickable` loop, not inside `EntityFlamingArrow.OnGameTick`; persist `_lastX/_lastY/_lastZ` across ticks and sweep via exact 3D DDA (`PathIntersectsNonLavaLiquid`) before `base.OnGameTick`, `IsColliding`, and `ImpactOnEntity`.
- **Open-Fire Block Matching:** `IgnitionSourceDetector.IsWorldFireBlock` must match exact `code.Path == "fire"` (never `PathStartsWith("fire")`, which falsely matches cold firepits, `fireclay`, and `firewood`).
- **Fire DoT & Invulnerability Frames:** `EntityBehaviorHealth` sets `invulnerable` for 500 ms whenever `damage > 0.05`. `FireDotSystem.ApplyTick` ticks every 500 ms and must snapshot/restore `entity.ActivityTimers["invulnerable"]` around `ReceiveDamage` so consecutive lit arrow hits still deal standard piercing damage.
- **Launcher Staging (`--addModPath`):** `--addModPath` expects a parent folder containing mod subfolders/zips; `runmoddedgame.ps1` stages `bin\Debug` into `temp\dev-mods\flamingarrow` (wrappers: `runmoddedgame122.ps1`, `runmoddedgame123.ps1`).
- **Author & Local Docs:** Always use `FNXR` (never `Daniel`) in public metadata (`modinfo.json`, `README.md`, `moddb-page.html`). Keep `docs/` local-only (gitignored) and `moddb-page.html` at repo root.
- **Git Push Policy:** Only push `main` and `dev` branches to GitHub (plus single release tags / GitHub Releases on `main`); everything else goes via PR.
- **No Guessing Vanilla Assets/APIs:** Inspect live assets/APIs with `vsmodtoolkit` (`vs_search_assets`, `vs_read_asset`, `vs_search_api`, `vs_decompile_type`).

## Verification Commands
- `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
- `dotnet build FlamingArrow.csproj -c Release`
- `vs_validate_mod` (`version: "stable122"` / `"pre123"`, `buildCode: true`)
- `vs_run_smoke_test` (`version: "stable122"` / `"pre123"`, `mode: "server"`, `buildCode: true`)
- `vs_debug_session` (`mode: "client"` / `"multiplayer"`, `version: "pre123"`, `buildCode: true`) for live in-game verification & screenshots

## Serena Memories
- `core`, `tech_stack`, `suggested_commands`, `conventions`, `task_completion`, `project_overview`, `design_requirements`, `architecture_decisions`
