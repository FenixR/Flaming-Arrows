# Test Results — FlamingArrow

Last updated: `2026-12-28` (`dev` post-merge of `feature/handbook-guide-page` @ `b0f5645`)

## Automated Checks

| Check | Command / Tool | Result |
| :--- | :--- | :--- |
| Unit tests | `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` | **72/72 passed** (0 failed, 0 skipped, 172 ms) |
| Release build | `dotnet build FlamingArrow.csproj -c Release` | **0 warnings, 0 errors** (`1.22.7`) |
| Mod validation | `vs_validate_mod` (`pre123` & `stable122`, post-handbook) | **PASS** (`Files: 148`, `Errors: 0`, `Warnings: 0`) |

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

## Left for Manual Verification (`ManualTesting.md`)

- Knife-harvesting the dead drifter corpse to pop `game:arrowhead-iron` into inventory.
- Opening the `Flaming Arrows` handbook entry body text and checking formatting/lang strings.
- First-/third-person visual check of held particles, glow, sound, and fire spread feel.
