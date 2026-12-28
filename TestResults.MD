# Test Results — FlamingArrow

Last updated: `2026-12-28` (`v1.0.2` released on `main @ 655ccc0`, PR #3)

## Automated Checks

| Check | Command / Tool | Result |
| :--- | :--- | :--- |
| Unit tests | `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` | **84/84 passed** (0 failed, 0 skipped, 45 ms) |
| Debug build | `dotnet build FlamingArrow.csproj -c Debug` | **0 warnings, 0 errors** |
| Release build | `dotnet build FlamingArrow.csproj -c Release` | **0 warnings, 0 errors** (`1.22.7`) |
| Mod validation | `vs_validate_mod` (`pre123` & `stable122`, `v1.0.2`) | **PASS** (`0` errors; `3` `MOD-STRAY-SCRIPT` dev launcher warnings, excluded from zip) |
| Zip smoke test (`1.22.7`) | `vs_run_smoke_test` on `Releases/flamingarrow_1.0.2.zip` (`stable122`) | **PASS** (`0` target errors, `0` target warnings, `0` background errors, `0` crashes) |
| Zip smoke test (`1.23.0-pre.3`) | `vs_run_smoke_test` on `Releases/flamingarrow_1.0.2.zip` (`pre123`) | **PASS** (`0` target errors, `0` target warnings, `0` background errors, `68` vanilla warnings, `0` crashes) |
| UB-mode (`dryer` / `crapper` / `mutator`) | Sequential run on `EntityFlamingArrow.cs`, `FireDotSystem.cs`, `IgnitionSourceDetector.cs`, `FlamingArrowClientModSystem.cs` | `dryer`: **0 duplicates**; `crapper`/`mutator`: 0% / `Uncovered` (no `.sln` with `coverlet.collector` yet) |

## Live In-Game Testing (`vs_debug_session`, Vintage Story `1.23.0-pre.3`)

| Session | Mode | Crashes | Target Errors | Background Errors |
| :--- | :--- | :---: | :---: | :---: |
| `dbg_20261227_234225_66163e` | `client` | `0` | `0` | `0` |
| `dbg_20261227_234514_6ed765` | `multiplayer` | `0` | `0` | `0` |
| `dbg_20261227_235728_950bdc` | `multiplayer` (post-fix) | `0` | `0` | `0` |
| `dbg_20261228_042242_1c4fd5` | `multiplayer` (`held_interact` fixed) | `0` | `0` | `0` |
| `dbg_20261228_042906_96971b` | `multiplayer` (locked-mob direct hit) | `0` | `0` | `0` |

| Feature | Result | Notes |
| :--- | :--- | :--- |
| Items & recipes | Pass | 60 arrow variants, 30 grid recipes, all tagged `arrow` |
| Tooltips & `1.23` hover | Pass | `straw` (`24h`, HSV `4,4,8`, `1` DPS / `4s`), `linen` (`48h`, HSV `4,4,10`, `1.5` DPS / `8s`), `resin` (`96h`, HSV `4,4,11`, `2.25` DPS / `14s`); no `MissingFieldException` |
| Burn countdown | Pass | `transitionstate` ticks in inventory and on ground under roof |
| Held lit arrow particles | Pass (fixed in `e8b8040`) | Fixed `Yaw ± GameMath.PIHALF` sign so right-hand particles render on the right side |
| Water extinguishing | Pass | `game:water-still-7` swaps `lit` → `unlit` visually via `MarkPathDirty("itemstack")` |
| Rain extinguish & shelter | Pass | Extinguished in open-sky rain (`0.25`); stayed lit under canopy/roof |
| Charred arrowhead stub | Pass | `flamingarrow:charredarrow-iron` sticks permanently (`stuck: true`) as charcoal half-shaft |
| Fuel-tier visual showcase | Pass | `straw`, `linen`, `resin` lit vs unlit + charred stub clearly distinct at midnight |
| Bow-draw auto-ignition & firing | Pass (`dbg_20261228_042242_1c4fd5`) | `held_interact` (`gameDriven: true`, `serverSynced: true`) decremented bow durability `240 -> 235` and arrows `10 -> 8`; fired `flamingarrow:flamingarrow-resin-iron` (`isLit: true` near torch, `isLit: false` away from torch) |
| Flammable block ignition | Pass (`dbg_20261228_042242_1c4fd5`) | `game:tallgrass-tall-free` burned to `game:air`; `(511976, 114, 511992)` became `game:fire` (`isBurning: true`, `startedByPlayerUid: "A7uZQLUoOhUS/h3HhkIlFRP2"`) |
| Direct mob hit & fire DoT kill | Pass (`dbg_20261228_042906_96971b`) | Locked `game:drifter-normal` (`233`) killed by fire DoT (`alive: false`, `onHurtCounter: 9`, `deathDamageType: 1`, `deathReason: 7`, `deathByPlayer: "FNXR"`); no recoverable arrow spawned in pen |
| Embedded arrowhead registration | Pass (`dbg_20261228_042906_96971b`) | `"flamingarrowEmbeddedHeads": ["iron"]` attached to `drifter 233` for `IHarvestableDrops` (`game:arrowhead-iron`) |
| Survival Handbook guide page | Pass (`dbg_20261228_042242_1c4fd5`) | `Flaming Arrows` (`flamingarrow:guide-flamingarrows`) appears at the top of `GuiDialogSurvivalHandbook` (`Everything` tab) |

## Manual Verification (`ManualTesting.md`)

- Signed off by **FNXR** on `2026-12-28` — **10/10** checklist items passed across `1.22.7` and `1.23.0-pre.3`.
- Bugs found and fixed during manual testing (all re-verified in game):
  1. `runmoddedgame.ps1` `--addModPath` pointed directly at `bin\Debug` -> fixed by staging into `temp\dev-mods\flamingarrow`; added `runmoddedgame122.ps1` & `runmoddedgame123.ps1`.
  2. In-flight lit arrows passing through water failed to extinguish -> fixed via exact 3D Amanatides-Woo DDA sweep across persistent `_lastX/_lastY/_lastZ` -> `Pos` in `EntityFlamingArrow`.
  3. Cold firepits falsely triggered bow-draw auto-ignition -> tightened `IgnitionSourceDetector.IsWorldFireBlock` to exact `"fire"`.
  4. Consecutive lit arrow hits dealt 0 standard arrow damage while burning -> preserved/restored `ActivityTimers["invulnerable"]` in `FireDotSystem.ApplyTick`.
