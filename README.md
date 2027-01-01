# Flaming Arrow

Craftable fuel-wrapped flaming arrows for **Vintage Story** with dynamic light, manual & bow-draw ignition, firepit/block ignition, fuel-scaled enemy fire DoT, embedded mob arrowheads, and permanent charred stubs.

- **Mod ID:** `flamingarrow`
- **Version:** `1.0.3`
- **Game Version:** Vintage Story `1.22.8` (`net10.0`) — verified compatible with `1.23.0-rc.1`
- **Side:** Universal (server + client; clean 1.23 side isolation)
- **Author:** FNXR

---

## Features

- **3 fuel tiers** wrapped onto any of the 10 vanilla flint/metal arrows (`flint`, `copper`, `tinbronze`, `bismuthbronze`, `blackbronze`, `gold`, `silver`, `iron`, `meteoriciron`, `steel`).
- **Two ways to ignite:**
  - Right-click any fire source (`IIgnitable` block such as a lit torch, firepit, or open fire) with an unlit wrapped arrow.
  - Draw a bow with an offhand lit torch/`has-open-fire` item or while standing near a fire source (auto-light radius: `2.5` blocks by default).
- **Dynamic light & visuals:**
  - Lit arrows glow in hand, when dropped, in flight, and while stuck in surfaces, emitting continuous flame/smoke/ember particles.
  - Held lit arrows shine dimmer than torches and never count as open-fire ignition sources.
- **Persistent burn timer & charred stubs:**
  - Burn timers use in-game calendar hours (anchored to the vanilla torch's 48h burn time) and persist across inventory/entity pickups and chunk unload/reload.
  - Stuck lit arrows never despawn while burning. When fuel runs out, they leave behind a permanent charred half-shaft stub (`flamingarrow:charredarrow-{material}`) that returns `1× game:arrowhead-{material}` when collected.
- **World & weather interactions:**
  - Water (including fast in-flight arrows passing through water) and sky-exposed rain (`precipitation >= 0.1`) extinguish lit arrows back to unlit (extinguished arrow entities use a 600s despawn timer).
  - Lit impacts ignite `IIgnitable` blocks (firepits, pit kilns, campfires) and flammable world blocks (wood, logs, planks, leaves, plants, tallgrass, `ICombustible`), respecting server land claims (`Use` / `BuildOrBreak`) and `allowFireSpread`.
  - Stuck arrows fall under gravity if their supporting block is broken.
- **In-game Survival Handbook:**
  - Includes a **Flaming Arrows** guide page (`flamingarrow:guide-flamingarrows`) covering recipes, fuel tiers, ignition, extinguishing, and mob looting.
- **Combat & mob loot pool:**
  - Full vanilla piercing damage, velocity, gravity, and `breakChanceOnImpact` are preserved.
  - Hit enemies catch fire for fuel-scaled **total** fire DPS and duration.
  - Arrows that survive impact embed visually into the mob (non-recoverable as full arrows) and add `game:arrowhead-{material}` to its harvest/death loot pool.

---

## Fuel Tiers & Crafting Recipes

All recipes are **shapeless** in the crafting grid.

| Fuel Tier | Recipe | Output | Burn Time | Light (Stuck / Held) | Enemy Fire DoT |
| :--- | :--- | :--- | ---: | :--- | :--- |
| **Straw** | `1× arrow-{mat}` + `1× drygrass` | `1× straw-wrapped arrow` | `24 h` (0.5× torch) | `[4, 4, 12]` / `[4, 4, 8]` | `1.0` DPS for `4 s` |
| **Oiled Linen** | `4× arrow-{mat}` + `1× cloth-*` + `1× fat` | `4× oiled-linen arrow` | `48 h` (1.0× torch) | `[4, 4, 14]` / `[4, 4, 10]` | `1.5` DPS for `8 s` |
| **Resin** | `1× arrow-{mat}` + `1× resin` | `1× resin-pitched arrow` | `96 h` (2.0× torch) | `[4, 4, 15]` / `[4, 4, 11]` | `2.25` DPS for `14 s` |

*Supported materials:* `flint`, `copper`, `tinbronze`, `bismuthbronze`, `blackbronze`, `gold`, `silver`, `iron`, `meteoriciron`, `steel`.
*(Excluded: `crude`, `erel`, `bone`, `obsidian`.)*

---

## Configuration

The server automatically creates `ModConfig/flamingarrow.json` on first run and syncs it to joining clients. All numeric values are clamped to safe bounds.

```json
{
  "Fuels": {
    "straw": {
      "BurnHours": 24.0,
      "LightHsv": [4, 4, 12],
      "HeldLightHsv": [4, 4, 8],
      "DotDurationSeconds": 4.0,
      "DotDamagePerSecond": 1.0
    },
    "linen": {
      "BurnHours": 48.0,
      "LightHsv": [4, 4, 14],
      "HeldLightHsv": [4, 4, 10],
      "DotDurationSeconds": 8.0,
      "DotDamagePerSecond": 1.5
    },
    "resin": {
      "BurnHours": 96.0,
      "LightHsv": [4, 4, 15],
      "HeldLightHsv": [4, 4, 11],
      "DotDurationSeconds": 14.0,
      "DotDamagePerSecond": 2.25
    }
  },
  "AutoLightRadius": 2.5,
  "RainExtinguishThreshold": 0.1,
  "EnableBowDrawAutoLight": true,
  "AllowIgnitableBlockLighting": true,
  "AllowBlockIgnition": true
}
```

| Option | Default | Range | Description |
| :--- | :---: | :---: | :--- |
| `AutoLightRadius` | `2.5` | `0.5–8.0` | Block radius around the player for bow-draw auto-ignition. |
| `RainExtinguishThreshold` | `0.1` | `0.05–1.0` | Minimum precipitation (`0.0–0.5` scale) required to extinguish sky-exposed arrows. |
| `EnableBowDrawAutoLight` | `true` | bool | Auto-light unlit wrapped arrows when drawing a bow near fire or with an offhand torch. |
| `AllowIgnitableBlockLighting` | `true` | bool | Allow lit impacts to light `IIgnitable` blocks (firepits, pit kilns, campfires). |
| `AllowBlockIgnition` | `true` | bool | Allow lit impacts to ignite flammable world blocks (respects `allowFireSpread` and claims). |

---

## Installation

1. Download `flamingarrow_1.0.3.zip` from Releases (or the Vintage Story Mod DB).
2. Drop the zip into your Vintage Story `Mods` folder (do **not** unzip it).
3. Launch the game and enable **Flaming Arrow** in Mod Manager (required on both server and client for multiplayer).

---

## Building & Testing from Source

Requires the **.NET 10.0 SDK** and a Vintage Story `1.22.7` installation.

```powershell
# Set Vintage Story path if not at the default location
$env:VINTAGE_STORY = "C:\Path\To\Vintagestory"

# Run unit tests (86 tests; 4 opt-in InGame tests skipped by default)
dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj

# Build Release DLL
dotnet build FlamingArrow.csproj -c Release
```

---

## Compatibility & Technical Notes

- **Vanilla Arrow Behavior:** Uses the `arrow-` item code prefix (`1.22.7`) and `tags: ["arrow"]` (`1.23`).
- **Minimal Harmony Surface:** Patches only a single method (`ItemBow.OnHeldInteractStep`) and unpatches cleanly by Mod ID on unload.
- **Multiplayer Protections:** Respects `world.Claims.TryAccess` (`Use` / `BuildOrBreak`) and `allowFireSpread`.
- **1.23 Side Isolation:** Client-only rendering and particle logic are isolated in `FlamingArrowClientModSystem`.

---

## License

This project uses a split-license model:

- **Code:** All source code (`.cs`, etc.) is licensed under the **GNU LGPL v3**. See [LICENSE-GPL.txt](LICENSE-GPL.txt) and [LICENSE-LGPL.txt](LICENSE-LGPL.txt) for details.
- **Assets:** All visual and audio assets (shapes, textures, models, sounds) are licensed under **CC BY-NC-SA 4.0**. See [LICENSE_ASSETS_CC4.0.txt](LICENSE_ASSETS_CC4.0.txt) for details.

---

## Change Log

- **1.0.3 (2027-01-01):** Fixed singleplayer **Edit** world crash caused by storing raw unescaped JSON in `World.Config` (`flamingarrow.config`), which failed `StringAttribute.ToJsonToken()` → `JToken.Parse()` in `WorldConfig.loadFromSavegame()` on `1.22.8` and `1.23.0-rc.1`. Synced config is now Base64-encoded (with legacy raw-JSON read fallback) and automatically overwrites the old entry on world load.
- **1.0.2 (2026-12-28):** Added Survival Handbook guide page; fixed right-hand held arrow particles; added exact 3D DDA in-flight water sweep so fast arrows extinguish passing through water; restricted open-fire bow-draw auto-ignition to exact `fire` blocks (ignoring cold firepits/`fireclay`/`firewood`); preserved invulnerability timers during bonus fire DoT ticks so consecutive lit arrow hits deal normal piercing damage.
- **1.0.1 (2026-12-23):** Fixed Vintage Story `1.23.0-pre.3` hover crash (`TransitionableProperties` reflection); lowered default `RainExtinguishThreshold` to `0.1` so light rain extinguishes lit arrows; fixed dropped lit-to-unlit visual sync in water (`MarkPathDirty("itemstack")`).
- **1.0.0 (2026-12-22):** Initial release with `straw`, `linen`+`fat`, and `resin` fuel-wrapped arrows, bow-draw auto-ignition, light emission, flammable block ignition, fire DoT, mob-embedded arrowheads, and charred arrowhead stubs.

---

*Built with LLM assistance (code and assets) and reviewed/tested by FNXR.*
