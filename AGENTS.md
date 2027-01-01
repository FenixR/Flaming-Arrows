# FlamingArrow — Project Instructions

Vintage Story mod (`flamingarrow`, namespace `FlamingArrow`, author `FNXR`) adding craftable fuel-wrapped flaming arrows (`straw`, `linen`, `resin`). Release: `v1.0.2` (`main @ 9e281eb`, PR #3).

Last update-context: 26-12-31 23:54

## Stack & Layout
- **Runtime:** Vintage Story `1.22.8` (`stable122`, `L:\Vintage Story\Vintagestory1.22`), `.NET 10.0` (`net10.0`), `0Harmony`, `xUnit` (`84` unit + `4` opt-in `InGame` tests). Single universal DLL verified on `1.23.0-rc.1` (`rc123`, `L:\Vintage Story\VintageStory1.23`).
- **License:** Split — GNU LGPL v3 (code) / CC BY-NC-SA 4.0 (assets). Repo: `FenixR/Flaming-Arrows`.
- **Folders:** `src/` (`Config/`, `Domain/`, `Items/`, `Entities/`, `Systems/`), `assets/flamingarrow/` (`config/handbook/`, `itemtypes/`, `entities/`, `shapes/`, `recipes/`, `lang/`), `tests/FlamingArrow.Tests/` (`InGame/` opt-in suite on `feature/ingame-xunit-tests`).
- **Launchers:** `runmoddedgame.ps1` (stages `bin\Debug` into `temp\dev-mods\flamingarrow`), `runmoddedgame122.ps1`, `runmoddedgame123.ps1`.
- **Discovery:** Repowise (`.repowise/`) & Graphify (`graphify-out/graph.json`) with git hooks.

## Gotchas
- **DLL References:** All VS / Harmony / Newtonsoft `<Reference>` entries in `FlamingArrow.csproj` MUST set `<Private>false</Private>`.
- **1.23 Side Isolation (`BR-05`):** Zero `Vintagestory.API.Client`, `Cairo`, or `OpenTK` refs outside `FlamingArrowClientModSystem` (`Dispose()` stays `ICoreAPI`-only).
- **Domains & Tags:** Prefix cross-domain codes with `game:`/`flamingarrow:`. Arrow items MUST start with `arrow-` (`1.22`) AND declare `tags: ["arrow"]` (`1.23`).
- **Harmony & Cleanup:** Patch only `ItemBow.OnHeldInteractStep` explicitly; `Dispose()` MUST call `_harmony?.UnpatchAll(modId)`.
- **No `despawn` on Projectiles:** Never attach `despawn` to `charredarrow.json` or `flamingarrow.json`.
- **TransitionableProperties:** Never assign `FreshHours`/`TransitionHours` directly (1.22 `NatFloat` vs 1.23 `INatFloat`); use cached `FieldInfo.SetValue` in `ItemFlamingArrow`.
- **Entity Sync & Rain:** Call `WatchedAttributes.MarkPathDirty("itemstack")` after replacing `entityItem.Itemstack`. `GetPrecipitation()` scales `0.0`–`0.5` (default `RainExtinguishThreshold = 0.1f`).
- **Water Sweep (`BR-17`):** Persist `_lastX/_lastY/_lastZ` and sweep via 3D DDA (`PathIntersectsNonLavaLiquid`) before `base.OnGameTick`, `IsColliding`, and `ImpactOnEntity`.
- **Fire Matching (`BR-16`):** Match exact `code.Path == "fire"` (never `PathStartsWith("fire")`).
- **Fire DoT (`BR-18`):** Snapshot/restore `entity.ActivityTimers["invulnerable"]` around bonus DoT `ReceiveDamage`.
- **Held Particles:** Right hand uses `Yaw + GameMath.PIHALF`; left hand uses `Yaw - GameMath.PIHALF`.
- **World Protections:** Require `world.Claims.TryAccess` and `World.Config.GetBool("allowFireSpread", true)`.
- **Author & Docs:** Always `FNXR` (never a personal real name) in public metadata. Keep `docs/` local-only (gitignored) and `moddb-page.html` at root.
- **Packaging:** Build `Releases/flamingarrow_<ver>.zip` cleanly from `bin\Release` (never raw `vs_package_mod` at repo root).
- **Git Push Policy:** Only push `main` and `dev` (plus single release tags/Releases on `main`); everything else via PR.
- **Vanilla APIs:** Inspect live with `vsmodtoolkit` (`vs_search_assets`, `vs_read_asset`, `vs_search_api`, `vs_decompile_type`).

## Commands
- `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` (set `VSMOD_RUN_INGAME_TESTS=1` for live `Category=InGame`)
- `dotnet build FlamingArrow.csproj -c Release`
- `vs_validate_mod` / `vs_run_smoke_test` (`version: "stable122"` / `"rc123"`, `buildCode: true`)
- `vs_debug_session` (`mode: "client"` / `"multiplayer"`, `version: "rc123"`, `buildCode: true`)

## References
- **Spec & Docs:** [SPECS.md](SPECS.md) (`Status: Approved`), [README.md](README.md), [moddb-page.html](moddb-page.html), [ManualTesting.md](ManualTesting.md), [TestResults.MD](TestResults.MD)
- **Serena Memories:** `core`, `tech_stack`, `suggested_commands`, `conventions`, `task_completion`, `project_overview`, `design_requirements`, `architecture_decisions`
