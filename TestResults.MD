# Test Results — FlamingArrow

Last updated: `2026-12-27` (`dev` @ `e8fbe8a`)

## Automated Checks

| Check | Command / Tool | Result |
| :--- | :--- | :--- |
| Unit tests | `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` | **72/72 passed** (0 failed, 0 skipped, 172 ms) |
| Release build | `dotnet build FlamingArrow.csproj -c Release` | **0 warnings, 0 errors** (`1.22.7`) |

## Live In-Game Testing (`vs_debug_session`, Vintage Story `1.23.0-pre.3`)

| Session | Mode | Crashes | Target Errors | Background Errors |
| :--- | :--- | :---: | :---: | :---: |
| `dbg_20261227_234225_66163e` | `client` | `0` | `0` | `0` |
| `dbg_20261227_234514_6ed765` | `multiplayer` | `0` | `0` | `0` |
| `dbg_20261227_235728_950bdc` | `multiplayer` (post-fix) | `0` | `0` | `0` |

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
| Embedded arrowhead registration | Pass w/ note | Unowned `/entity spawn` on player added `"flamingarrowEmbeddedHeads": ["steel"]` |

## Not Automated in This Run

- Bow-draw auto-ignition with offhand torch (`vs_debug_session` `held_interact` only fires `OnHeldInteractStart`).
- Flammable block ignition (`game:fire`) requires a non-null shooter player claim (`BR-11`).
- Enemy mob DoT & harvest/death arrowhead drop collection (needs a live bow hit against a valid mob).
