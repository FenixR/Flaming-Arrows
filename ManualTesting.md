# Manual Testing Checklist — FlamingArrow

Last updated: `2026-12-28` (`dev` post-merge of `feature/handbook-guide-page`)

Launch command:

```powershell
.\runmoddedgame.ps1
```

> **Note on sandbox worlds:** The LLM `vs_debug_session` runs (`dbg_20261228_042242_1c4fd5`, `dbg_20261228_042906_96971b`) used `keepWorld: false` (ephemeral), so those worlds were deleted automatically when stopped. `runmoddedgame.ps1` uses the same sandbox client data folder (`%LOCALAPPDATA%\VSModToolkit\sandbox\client-data`) and loads this repo's built mod via `--addModPath`. Create or reuse a world from the in-game menu.

## Setup Commands (In-Game Chat)

```text
/gamemode creative
/weather setprecip 0
/giveitem game:bow-simple 1
/giveitem flamingarrow:arrow-resin-unlit-iron 16
/giveitem flamingarrow:arrow-linen-lit-iron 8
/giveitem flamingarrow:arrow-straw-lit-iron 8
```

## Checklist

| #   | Check                             | LLM Status                                         | Manual Verify                                                                                                                                                  |
| :-- | :-------------------------------- | :------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1   | **Handbook Guide Page**           | Entry visible (`Flaming Arrows`)                   | [ X] Open Handbook (`H`), click **Flaming Arrows**, confirm full body text renders cleanly with no missing lang keys.                                          |
| 2   | **Held Lit Arrow Particles**      | Fixed in `e8b8040`                                 | [X ] Hold `arrow-resin-lit-iron` in right hand (and offhand) — confirm flame/smoke particles align with the actual arrow tip in first- and third-person views. |
| 3   | **Lit Shape Glow & Fuel Tiers**   | Pass (`straw`/`linen`/`resin`)                     | [ X] Compare `straw`, `linen`, and `resin` lit vs unlit icons and glowing tips at night (`24h`/`48h`/`96h` burn countdown tooltips).                           |
| 4   | **Bow-Draw Auto-Ignition**        | Pass (`dbg_20261228_042242_1c4fd5`)                | [ X] Draw `bow-simple` near a lit torch or campfire — confirm arrow lights and fires with bow release sound. Away from fire, confirm it fires unlit.           |
| 5   | **Flammable Block Ignition**      | Pass (`game:tallgrass-tall-free`)                  | [ X] Shoot tallgrass / dry wood inside an allowed area — confirm `game:fire` spawns and spreads. Confirm blocked inside claims / with `allowFireSpread=false`. |
| 6   | **Mob Sticking & Fire DoT**       | Pass (`drifter 233`)                               | [x ] Shoot a live mob (`drifter` / wolf / chicken) — confirm arrow damages, ignites mob, does **not** spawn a recoverable full arrow, and DoT kills it.        |
| 7   | **Knife-Harvest Arrowhead Drop**  | Registered (`flamingarrowEmbeddedHeads: ["iron"]`) | [x ] Harvest the dead drifter corpse with a knife — confirm `game:arrowhead-iron` drops into inventory (no full arrow).                                        |
| 8   | **Charred Arrowhead Stub**        | Pass                                               | [ X] Let a stuck lit arrow burn out — confirm it turns into permanent charred half-shaft stub (`flamingarrow:charredarrow-iron`).                              |
| 9   | **Water & Light Rain Extinguish** | Pass                                               | [X ] Drop a lit arrow in water — confirm visual swap to unlit immediately. Check light rain extinguishes exposed arrows while roofed arrows stay lit.          |
| 10  | **1.22.7 Regression (optional)**  | Validated (`vs_validate_mod` + unit tests)         | [X ] If shipping a release zip, quick-check loading in `1.22.7` (`-GameExe "L:\Vintage Story\Vintagestory1.22\Vintagestory.exe"`).                             |

## Sign-off

- Tester: FNXR
- Date: 28 12 2026
- Version / Commit: 1.0.2 (re-verified post manual-test fixes)
- Notes / Issues found:
