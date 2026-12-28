# Flaming Arrow — Technical Specification (`SPECS.md`)

- **Mod Name:** Flaming Arrow
- **Mod ID:** `flamingarrow`
- **C# Namespace:** `FlamingArrow`
- **Target Runtime:** Vintage Story `1.22.7` (`net10.0`); single universal DLL verified on `1.23.0-pre.3`
- **Selected Approach:** **Approach A** — Custom `EntityFlamingArrow` + `flamingarrow:arrow-*` Items + 1 Minimal Harmony Hook
- **Status:** Approved

---

## Purpose

**Flaming Arrow** adds craftable fuel-wrapped arrows (`straw`, `linen` + `fat`, or `resin`) that players can ignite before shooting. When shot, lit arrows emit dynamic light in flight and while stuck in surfaces for a torch-scaled duration, ignite firepits/pit kilns/flammable blocks on impact, apply fuel-scaled fire damage-over-time (DoT) to hit enemies, and burn down into a permanent charred black arrowhead stub that yields the original vanilla arrowhead when collected.

---

## Non-Goals

The following are explicitly **OUT OF SCOPE** and MUST NOT be implemented:

1. **Unsupported arrow materials:** `crude`, `erel`, `bone`, and `obsidian` arrows are excluded; only the 10 metal + flint arrowheads (`BR-01`) are supported.
2. **Liquid pitch or custom pitch items:** Liquid `game:glueportion-pitch-*` and new solid pitch items are excluded; `game:resin` is the pitch-tier fuel.
3. **Custom charred arrowhead items or washing/reforging:** Burned-out stubs do NOT introduce a new inventory item or restoration recipe; collecting a charred stub yields a normal vanilla `game:arrowhead-{material}`.
4. **Block-conversion on stick:** Stuck arrows MUST NOT be converted into attachable blocks (e.g., `BlockFlamingArrow`). They remain entities (`EntityFlamingArrow` / `EntityCharredArrow`) to preserve exact impact coordinates and angles.
5. **Ballistic or piercing nerfs:** Wrapped/lit arrows MUST NOT reduce piercing damage, projectile velocity, or gravity relative to their base vanilla arrow.
6. **Custom bows or custom UI windows:** No new bow items, Cairo `GuiDialog`s, or HUD overlays; only standard item tooltips and `WorldInteraction` help text.
7. **Bypassing world protections:** Lit arrows MUST NOT bypass server land claims (`world.Claims.TryAccess`) or `allowFireSpread` world configuration.

---

## Glossary

| Term | Definition |
| :--- | :--- |
| **Wrapped Arrow** | An unlit arrow crafted with a fuel wrap: `flamingarrow:arrow-{fuel}-unlit-{material}`. Stacks to `64`. |
| **Lit Arrow** | An ignited arrow item (`flamingarrow:arrow-{fuel}-lit-{material}`, `maxstacksize: 1`) or lit projectile entity (`EntityFlamingArrow`). |
| **Fuel Tier (`{fuel}`)** | One of `straw`, `linen`, or `resin`. Controls crafting recipe, burn duration, light intensity, and enemy fire DoT. |
| **Burn Duration** | In-game hours elapsed on `IWorldAccessor.Calendar.TotalHours` before a lit arrow exhausts its fuel. Anchored to vanilla `torch-basic-lit` (`48` in-game hours). |
| **Charred Stub** | `flamingarrow:charredarrow-{material}` — the non-despawning burned-out arrowhead entity left embedded in a surface after fuel expires. |
| **Ignition Source** | Any block implementing `IIgnitable` that returns `Ignitable` / `IgniteNow` (lit torch, open fire, burning firepit/forge), exact `fire` block path, or an offhand lit torch / `has-open-fire` item. |
| **Extinguish** | Transitioning a lit arrow (in hand, in flight, or stuck) back to `unlit` due to water or rain, stopping light, particles, and burn countdown. |
| **Permanent Marker** | A charred stub entity with no `despawn` behavior so it remains embedded in caves/surfaces indefinitely until collected by a player. |
| **1.23-Ready Isolation** | Strict separation of client-only (`Vintagestory.API.Client`, `Cairo`, `OpenTK`) types into a client-only `ModSystem` (`ShouldLoad(EnumAppSide.Client)`), explicit `<domain>:` asset codes, and `tags: ["arrow"]` on arrow items. |

---

## Approaches Considered

| Approach | Summary | Trade-offs | Decision |
| :--- | :--- | :--- | :--- |
| **A (Selected)** | `flamingarrow:arrow-*` items + `EntityFlamingArrow : EntityProjectile` + `EntityCharredArrow : EntityProjectile` + 1 Harmony postfix on `ItemBow.OnHeldInteractStep`. | Native `ItemBow` firing via `arrow-*` prefix (plus `tags: ["arrow"]` for 1.23), exact-angle entity sticking, and live mid-draw ignition cue (particles/sound) with only a 1-method Harmony surface. | **Selected** |
| **B — Zero-Harmony** | Same items and entities as A, but auto-ignition checks offhand torch / nearby fire only inside `EntityFlamingArrow.PreInitialize()` on bow release. | Zero Harmony maintenance across game updates, but no visual/audio ignition cue while drawing an unlit arrow. | Rejected (worse UX) |
| **C — Hybrid Entity → Block** | Converts stuck arrows into an attachable `BlockFlamingArrow` using `BlockEntityTransient` for burnout and block light. | Native block light, but snaps arrows to cardinal block faces and fails on non-replaceable blocks (slabs, stairs, fences, tall grass). | Rejected (breaks exact sticking) |

---

## Stack & Architecture

- **Language / Runtime:** C# (`.NET 10.0`), `0Harmony`, `Newtonsoft.Json`, `xUnit` (pure-logic unit tests).
- **Target Game:** Vintage Story `1.22.7` (`net10.0`), single universal DLL verified on `1.23.0-pre.3`.

### Directory Layout `[Current]`

```text
FlamingArrow/
├── FlamingArrow.csproj
├── SPECS.md
├── modinfo.json
├── src/
│   ├── Config/
│   │   └── FlamingArrowConfig.cs
│   ├── Domain/
│   │   ├── ArrowConstants.cs
│   │   ├── BurnMath.cs
│   │   └── FireDotTracker.cs
│   ├── Items/
│   │   └── ItemFlamingArrow.cs
│   ├── Entities/
│   │   ├── EntityFlamingArrow.cs
│   │   ├── EntityCharredArrow.cs
│   │   └── EntityBehaviorEmbeddedArrowheads.cs
│   └── Systems/
│       ├── FlamingArrowModSystem.cs
│       ├── FlamingArrowClientModSystem.cs
│       ├── FireDotSystem.cs
│       ├── BowDrawIgnitionPatch.cs
│       └── IgnitionSourceDetector.cs
├── assets/flamingarrow/
│   ├── config/handbook/flamingarrow-guide.json
│   ├── itemtypes/tool/flamingarrow.json
│   ├── entities/nonliving/projectile/
│   │   ├── flamingarrow.json
│   │   └── charredarrow.json
│   ├── shapes/
│   │   ├── item/tool/flamingarrow-*.json
│   │   └── entity/nonliving/projectile/
│   │       ├── flamingarrow-*.json
│   │       └── charredarrow-*.json
│   ├── recipes/grid/flamingarrow.json
│   └── lang/en.json
└── tests/FlamingArrow.Tests/
```

### Server / Client Responsibility Split `[Current]`

| Component | Side | Responsibility |
| :--- | :--- | :--- |
| `FlamingArrowModSystem` | Universal | Load/clamp `ModConfig/flamingarrow.json`, sync config to `World.Config`, register items/entities/behaviors, start `FireDotSystem` (server), apply/unpatch `BowDrawIgnitionPatch`. |
| `FlamingArrowClientModSystem` | Client Only | Spawn client-side flame/smoke/ember particles for lit held/drawn/flying/stuck arrows. |
| `ItemFlamingArrow` | Shared | `IIgnitable` manual lighting (`OnHeldInteractStart`/`Step`), `OnHeldIdle`/`OnGroundIdle` extinguish, `TransitionableProperties` burn setup. |
| `EntityFlamingArrow` | Shared | `LightHsv`, `PreInitialize` auto-light check, swept-path water extinguish, `IsColliding` block/firepit ignition, `ImpactOnEntity` DoT & sticking, `OnGameTick` burnout → `EntityCharredArrow`. |
| `EntityCharredArrow` | Shared | Non-despawning charred stub, unstick-on-support-break, `OnCollected` → `game:arrowhead-{material}`. |
| `EntityBehaviorEmbeddedArrowheads` | Shared | Tracks embedded arrowhead materials on hit entities and drops `game:arrowhead-{material}` via `IHarvestableDrops` (with `OnEntityDeath` fallback). |
| `IgnitionSourceDetector` | Shared | Detects offhand open-fire items (excluding flaming arrows) and nearby active ignition blocks. |

---

## Constraints

- `[Current]` All Vintage Story / Harmony / Newtonsoft `<Reference>` entries in `FlamingArrow.csproj` MUST set `<Private>false</Private>`.
- `[Current]` Universal `FlamingArrowModSystem` and server-reachable types MUST NOT reference `Vintagestory.API.Client`, `Cairo`, or `OpenTK`.
- `[Current]` All cross-domain asset codes MUST include explicit `game:` or `flamingarrow:` prefixes; arrow item codes MUST start with `arrow-` and declare `tags: ["arrow"]`.
- `[Current]` Single-DLL `1.22` ↔ `1.23` compatibility: `TransitionableProperties.FreshHours` and `TransitionHours` MUST be set via cached reflection (`FieldInfo.SetValue`), not direct field assignment (`NatFloat` vs `INatFloat`).
- `[Current]` `EntityItem.WatchedAttributes.MarkPathDirty("itemstack")` MUST be called whenever `OnGroundIdle` replaces `entityItem.Itemstack`.
- `[Current]` Pure-logic unit tests (`tests/FlamingArrow.Tests`) cover burn math, config clamping, DoT tracking, ignition-source matching, embedded arrowheads, and swept-path 3D DDA intersection.

---

## Acceptance Criteria

### `BR-01` `[Current]` — Supported Arrow Materials

Only the 10 vanilla metal + flint arrow materials are supported:
`flint`, `copper`, `tinbronze`, `bismuthbronze`, `blackbronze`, `gold`, `silver`, `iron`, `meteoriciron`, `steel`.

Base `damageByType` and `breakChanceOnImpactByType` values match `survival:itemtypes/tool/arrow.json`:

| Material | Bonus Damage | Break Chance on Impact |
| :--- | ---: | ---: |
| `flint` | `-0.5` | `0.25` |
| `copper` | `0` | `0.15` |
| `tinbronze` | `1` | `0.125` |
| `bismuthbronze` | `1` | `0.125` |
| `blackbronze` | `1.5` | `0.1` |
| `gold` | `1` | `0.15` |
| `silver` | `1` | `0.15` |
| `iron` | `2` | `0.1` |
| `meteoriciron` | `2.25` | `0.1` |
| `steel` | `2.5` | `0.07` |

- **EARS-01.1:** `WHEN` registering arrow items and entities, `the system SHALL` generate variants exclusively for the 10 materials in `BR-01` and preserve each material's vanilla `damage` and `breakChanceOnImpact`.

### `BR-02` `[Current]` — Fuel Tiers & Grid Recipes

Three fuel wraps are craftable on the grid using vanilla ingredients:

| Fuel Tier | Recipe Type | Ingredients | Output |
| :--- | :--- | :--- | :--- |
| `straw` | Shapeless | `1 × game:arrow-{material}` + `1 × game:drygrass` | `1 × flamingarrow:arrow-straw-unlit-{material}` |
| `linen` | Shapeless | `4 × game:arrow-{material}` + `1 × game:cloth-*` + `1 × game:fat` | `4 × flamingarrow:arrow-linen-unlit-{material}` |
| `resin` | Shapeless | `1 × game:arrow-{material}` + `1 × game:resin` | `1 × flamingarrow:arrow-resin-unlit-{material}` |

*(Note: For `linen`, each recipe binds `{material}` via `allowedVariants` across the 10 supported materials so all 4 input arrows must share the same material.)*

- **EARS-02.1:** `WHEN` a player places 1 supported `game:arrow-{material}` and 1 `game:drygrass` in any crafting grid arrangement, `the system SHALL` output 1 `flamingarrow:arrow-straw-unlit-{material}`.
- **EARS-02.2:** `WHEN` a player places 4 matching `game:arrow-{material}`, 1 `game:cloth-*`, and 1 `game:fat` in any crafting grid arrangement, `the system SHALL` output 4 `flamingarrow:arrow-linen-unlit-{material}`.
- **EARS-02.3:** `WHEN` a player places 1 supported `game:arrow-{material}` and 1 `game:resin` in any crafting grid arrangement, `the system SHALL` output 1 `flamingarrow:arrow-resin-unlit-{material}`.

### ~~`BR-03`~~ `[Current]` `[SUPERSEDED by BR-15 / 2026-12-28]` — Burn Timers, Light Levels & Mod Configuration

Default burn durations are anchored to vanilla `survival:blocktypes/wood/torch.json` (`torch-basic-lit`: `48` in-game hours, `lightHsv: [4, 4, 14]`):

| Fuel Tier | Burn Duration (In-Game Hours) | Scale vs Torch | `LightHsv` `[H, S, V]` | Enemy Fire DoT Duration | Enemy Fire DoT DPS |
| :--- | ---: | :--- | :--- | ---: | ---: |
| `straw` | `24.0` | `0.5×` | `[4, 4, 12]` | `4.0 s` | `1.0` |
| `linen` | `48.0` | `1.0×` | `[4, 4, 14]` | `8.0 s` | `1.5` |
| `resin` | `96.0` | `2.0×` | `[4, 4, 15]` | `14.0 s` | `2.25` |

All balancing values live in `ModConfig/flamingarrow.json` (loaded server-side, created with defaults if missing, clamped to safe bounds on load):
- `Fuels.{straw,linen,resin}`: `BurnHours` (`> 0.05`), `LightHsv` (`byte[3]`, `V` in `1..31`), `HeldLightHsv` (`byte[3]`, `V` in `0..31`; defaults `[4, 4, 8]`, `[4, 4, 10]`, `[4, 4, 11]` so held lit arrows emit dimmer light than torches), `DotDurationSeconds` (`>= 0`), `DotDamagePerSecond` (`>= 0`).
- `AutoLightRadius`: `2.5` blocks (`0.5..8.0`).
- `RainExtinguishThreshold`: `0.5` (`0.05..1.0`).
- `EnableBowDrawAutoLight`: `true`.
- `AllowIgnitableBlockLighting`: `true` (firepits, pit kilns, campfires).
- `AllowBlockIgnition`: `true` (flammable world blocks).

- **EARS-03.1:** `WHEN` the server starts and `ModConfig/flamingarrow.json` does not exist, `the system SHALL` write a default configuration file with the values above.
- **EARS-03.2:** `IF` any configured numeric value falls outside safe bounds, `THEN` `the system SHALL` clamp it to the valid range and log a warning without crashing.

### `BR-04` `[Current]` — Manual Ignition Before Shooting

Holding an unlit wrapped arrow (`flamingarrow:arrow-{fuel}-unlit-{material}`) and right-clicking an `IIgnitable` block (firepit, open fire, lit torch) ignites 1 arrow into `flamingarrow:arrow-{fuel}-lit-{material}` (`maxstacksize: 1`), following vanilla `BlockTorch` interaction semantics.

- **EARS-04.1:** `WHEN` a player holds an unlit wrapped arrow and right-clicks a block implementing `IIgnitable` where `world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use)` is true and `OnTryIgniteStack` returns `EnumIgniteState.Ignitable`, `the system SHALL` play `sounds/torch-ignite` and emit client flame particles while held.
- **EARS-04.2:** `WHEN` `OnTryIgniteStack` returns `EnumIgniteState.IgniteNow` on the server, `the system SHALL` consume 1 unlit arrow from the held slot and place 1 `flamingarrow:arrow-{fuel}-lit-{material}` into the slot (if stack size was 1) or into player inventory / drop at player feet.
- **EARS-04.3:** `IF` the player lacks `EnumBlockAccessFlags.Use` claim permission on the target block, `THEN` `the system SHALL` abort ignition.

### ~~`BR-05`~~ `[Current]` `[SUPERSEDED by BR-16 / 2026-12-28]` — Bow Draw Auto-Ignition (1 Harmony Postfix)

A single Harmony postfix on `ItemBow.OnHeldInteractStep` (guarded by `config.EnableBowDrawAutoLight`) detects if the player is drawing a bow with an unlit `flamingarrow:arrow-*` queued next (`GetNextArrow`).

- **EARS-05.1:** `WHEN` `ItemBow.OnHeldInteractStep` runs on a player whose next arrow is `flamingarrow:arrow-{fuel}-unlit-{material}` AND (`LeftHandItemSlot` contains a lit `BlockTorch` / `has-open-fire` item OR an active ignition block exists within `config.AutoLightRadius` of the player), `the system SHALL` flag the draw as auto-lit, play `sounds/torch-ignite` once per draw, and spawn client flame particles near the bow.
- **EARS-05.2:** `WHEN` the bow is released (`EntityFlamingArrow.PreInitialize()`) and either the consumed arrow was already `lit` OR the draw was flagged auto-lit (re-verified server-side against offhand lit torch or nearby fire source), `the system SHALL` initialize `EntityFlamingArrow` in the lit state (`isLit = true`).
- **EARS-05.3:** `WHEN` the mod unloads (`Dispose()`), `the system SHALL` call `harmony?.UnpatchAll(Mod.Info.ModID)` so no patches leak across singleplayer world reloads.

### `BR-06` `[Current]` — Hand & Inventory Burn Countdown (`EnumTransitionType.Burn`)

Lit arrow items (`maxstacksize: 1`) use vanilla `TransitionableProperties` (`Type = EnumTransitionType.Burn`) with `FreshHours = 0`, `TransitionHours = config.Fuel[fuel].BurnHours`, and `TransitionedStack = game:arrowhead-{material}`.

- **EARS-06.1:** `WHILE` a lit arrow item remains in a player's hand, hotbar, inventory, or container, `the system SHALL` advance its burn transition via `IWorldAccessor.Calendar.TotalHours`.
- **EARS-06.2:** `WHEN` a lit arrow item's burn transition completes in inventory/hand, `the system SHALL` convert it into `1 × game:arrowhead-{material}`.
- **EARS-06.3:** `WHEN` a lit arrow item is fired from a bow, `the system SHALL` compute its remaining burn hours from the `ItemStack` transition state and set `burnEndTotalHours = Calendar.TotalHours + remainingHours` on `EntityFlamingArrow`.
- **EARS-06.4:** `WHEN` a still-lit stuck `EntityFlamingArrow` is collected before burnout (`OnCollected`), `the system SHALL` set the returned `flamingarrow:arrow-{fuel}-lit-{material}` `ItemStack`'s remaining transition hours to `max(0, burnEndTotalHours - Calendar.TotalHours)`.

### `BR-07` `[Current]` — Firing, Ballistics & In-Flight Behavior

- Item codes use prefix `arrow-` (`flamingarrow:arrow-{fuel}-{state}-{material}`) so `1.22.7` `ItemBow.GetNextArrow` discovers them natively, and include `tags: ["arrow"]` for `1.23` compatibility.
- `attributes.arrowEntityCode` maps each item to `flamingarrow:flamingarrow-{fuel}-{material}`.
- **EARS-07.1:** `WHEN` fired from any vanilla bow, `EntityFlamingArrow` `SHALL` inherit vanilla arrow gravity (`0.75`), air drag (`0.25`), piercing damage, and `breakChanceOnImpact`.
- **EARS-07.2:** `WHILE` `isLit == true`, `EntityFlamingArrow` `SHALL` set `LightHsv` to the fuel tier's configured `LightHsv` `[H, S, V]` and spawn client-side fire/smoke/ember particles each tick.
- **EARS-07.3:** `WHILE` held in hand or dropped as an `EntityItem`, `flamingarrow:arrow-{fuel}-lit-{material}` `SHALL` use a glowing lit shape (`flamingarrow-lit-*`), emit client-side flame/smoke particles, return `HeldLightHsv` (`[4, 4, 8]` / `[4, 4, 10]` / `[4, 4, 11]` by default) from `GetLightHsv` (dimmer than a torch), and `SHALL NOT` act as an open-fire source for igniting blocks or offhand bow draws.

### ~~`BR-08`~~ `[Current]` `[SUPERSEDED by BR-17 / 2026-12-28]` — Water & Heavy Rain Extinguishing

Extinguish condition:
1. Entity/holder is `Swimming` or inside a non-lava liquid block (`block.IsLiquid() && block.LiquidCode != "lava"`), **OR**
2. Position is sky-exposed (`Pos.Y >= BlockAccessor.GetRainMapHeightAt((int)Pos.X, (int)Pos.Z)`) **AND** `WeatherSystemBase.GetPrecipitation(Pos.XYZ) >= config.RainExtinguishThreshold`.

- **EARS-08.1:** `WHEN` a lit arrow item is held (`OnHeldIdle`) or dropped (`OnGroundIdle`) and the extinguish condition is met on the server, `the system SHALL` play `sounds/effect/extinguish` and replace the stack with `flamingarrow:arrow-{fuel}-unlit-{material}`.
- **EARS-08.2:** `WHEN` a lit `EntityFlamingArrow` (in flight or stuck) meets the extinguish condition on the server, `the system SHALL` play `sounds/effect/extinguish`, set `isLit = false`, clear `LightHsv = null`, update `ProjectileStack` to `flamingarrow:arrow-{fuel}-unlit-{material}`, and start a 600-second despawn countdown so extinguished unlit arrows despawn like normal arrows.

### `BR-09` `[Current]` — Surface Sticking, Dynamic Light & Chunk Persistence

- **EARS-09.1:** `WHEN` `EntityFlamingArrow` collides with a solid block, `the system SHALL` stick at the exact impact position and orientation without snapping to block faces.
- **EARS-09.2:** `WHILE` `isLit == true`, `EntityFlamingArrow` `SHALL NOT` despawn due to age; `isLit`, `fuel`, `material`, and `burnEndTotalHours` `SHALL` persist in `WatchedAttributes` across chunk unload/reload.
- **EARS-09.3:** `WHEN` a chunk containing a stuck `EntityFlamingArrow` reloads AND `isLit && Calendar.TotalHours >= burnEndTotalHours`, `the system SHALL` immediately transition it to the charred stub (`BR-10`).
- **EARS-09.4:** `WHEN` the block supporting a stuck `EntityFlamingArrow` (or `EntityCharredArrow`) is broken (`!collTester.IsColliding(...)`), `the system SHALL` clear `Stuck` so the entity falls under gravity until resting on a block below.

### `BR-10` `[Current]` — Burnout & Charred Black Arrowhead Stub

- **EARS-10.1:** `WHEN` a stuck `EntityFlamingArrow` has `isLit == true` and `Calendar.TotalHours >= burnEndTotalHours`, `the system SHALL` spawn `flamingarrow:charredarrow-{material}` at the exact `Pos` (`XYZ`, `Yaw`, `Pitch`, `Roll`, `Dimension`) with `Stuck = true`, `Collectible = true`, and `ProjectileStack = new ItemStack(game:arrowhead-{material})`, then call `Die()` on the `EntityFlamingArrow`.
- **EARS-10.2:** `flamingarrow:charredarrow-{material}` `SHALL` render the charred black arrowhead and half-shaft stub (no fletching, no light, no particles) and `SHALL NOT` attach `despawn` behavior (remains permanently as a marker until collected).
- **EARS-10.3:** `WHEN` a player picks up `flamingarrow:charredarrow-{material}`, `OnCollected` `SHALL` return `1 × game:arrowhead-{material}`.

### `BR-11` `[Current]` — Firepit, Pit Kiln & Flammable World Block Ignition

- **EARS-11.1:** `WHEN` a lit `EntityFlamingArrow` impacts a block on the server (once per collision) AND `config.AllowIgnitableBlockLighting` is true AND the struck block implements `IIgnitable` AND `world.Claims.TryAccess(shooter, hitPos, EnumBlockAccessFlags.Use)` is true, `the system SHALL` test `OnTryIgniteBlock(..., 5f)` and, if `Ignitable` or `IgniteNow`, invoke `OnTryIgniteBlockOver(..., 5f, ref handling)`.
- **EARS-11.2:** `IF` the struck block was not ignited as an `IIgnitable` AND `config.AllowBlockIgnition` is true AND `World.Config.GetBool("allowFireSpread", true)` is true AND (`hitBlock.GetCombustibleProperties(...)?.BurnDuration > 0` or `ICombustible.GetBurnDuration(...) > 0`) AND `world.Claims.TryAccess(shooter, hitPos, BuildOrBreak)` AND `world.Claims.TryAccess(shooter, firePos, BuildOrBreak)` AND `firePos` is air or replaceable (`Replaceable >= 6000`), `THEN` `the system SHALL` place `game:fire` at `firePos` and call `BEBehaviorBurning.OnFirePlaced(firePos, hitPos, shooter.PlayerUID)`.

### ~~`BR-12`~~ `[Current]` `[SUPERSEDED by BR-18 / 2026-12-28]` — Enemy Hit & Fuel-Scaled Fire DoT

- **EARS-12.1:** `WHEN` a lit `EntityFlamingArrow` hits a valid target (`CanDealDamage(target) == true`) on the server, `the system SHALL` apply normal piercing damage via `base.ImpactOnEntity(target)`, register/refresh a `FireDotSystem` entry using the fuel tier's `DotDurationSeconds` and `DotDamagePerSecond` (regardless of whether `breakChanceOnImpact` destroys the arrow), embed visually into the target if the arrow survives impact (`Collectible = false`, non-recoverable as a full arrow), and record `game:arrowhead-{material}` in the target's harvestable/death loot pool (`EntityBehaviorEmbeddedArrowheads`).
- **EARS-12.2:** `IF` the target already has an active `FireDotSystem` entry, `THEN` `the system SHALL` set remaining duration to `max(existingRemaining, newDuration)` and DPS to `max(existingDps, newDps)` (never downgrading a stronger burn).
- **EARS-12.3:** `DotDamagePerSecond` (`1.0` / `1.5` / `2.25`) represents **total** fire DPS. `WHILE` a target has an active `FireDotSystem` entry:
  - `IF` `dps >= 0.5f`, `THEN` `the system SHALL` keep `target.IsOnFire = true` (re-igniting/refreshing `OnFireBeginTotalMs` before vanilla's 12 s timeout for longer burns like `resin`'s 14 s) and apply `max(0, dps - 0.5f)` bonus `EnumDamageType.Fire` DPS every `0.5 s` on top of vanilla `Entity.ApplyFireDamage`'s `0.5` DPS.
  - `IF` `dps < 0.5f` (including `0`), `THEN` `the system SHALL NOT` set `target.IsOnFire = true` (to prevent vanilla's `0.5` DPS) and instead apply `dps` directly while letting `FlamingArrowClientModSystem` render fire particles.
  - `IF` `!target.Alive` or target enters non-lava water, `THEN` `the system SHALL` remove the DoT entry and set `target.IsOnFire = false`.

### `BR-13` `[Current]` — `1.22.7` Compatibility & `1.23.0` Portability

- **EARS-13.1:** `FlamingArrow.csproj` `SHALL` target `net10.0` with `<Private>false</Private>` on all Vintage Story / Harmony / Protobuf DLL references.
- **EARS-13.2:** `FlamingArrowModSystem` (universal) `SHALL NOT` reference `Vintagestory.API.Client`, `Cairo`, or `OpenTK`; all client-only visuals/particles/client hooks `SHALL` live in `FlamingArrowClientModSystem` (`ShouldLoad(forSide) => forSide == EnumAppSide.Client`).
- **EARS-13.3:** All cross-domain asset references `SHALL` use explicit `game:` or `flamingarrow:` prefixes, and all arrow items `SHALL` declare `tags: ["arrow"]`.

### `BR-14` `[Current]` — Verification & Test Gates

- Pure-logic unit test project (`tests/FlamingArrow.Tests`) covering burn-time math, config validation/clamping, fuel-tier DoT state machine (apply, upgrade, tick, extinguish), material/fuel matrix, ignition-source matching, and swept-path 3D DDA intersection.
- Mod asset validation passes with 0 errors and 0 side-isolation violations.
- Patch simulation passes with 0 patch errors.
- Server smoke test starts cleanly with 0 mod errors/exceptions.

### `BR-15` `[Current]` — Burn Timers, Light Levels & Mod Configuration (replaces `BR-03`)

Identical to `BR-03` except `RainExtinguishThreshold` defaults to `0.1` (`0.05..1.0`), matching `WeatherSystemBase.GetPrecipitation()` (`0.0`–`0.5` scale).

- **EARS-15.1:** `WHEN` the server starts and `ModConfig/flamingarrow.json` does not exist, `the system SHALL` write `RainExtinguishThreshold: 0.1` along with the `BR-03` fuel/radius defaults.

### `BR-16` `[Current]` — Bow Draw Auto-Ignition (replaces `BR-05`)

Identical to `BR-05` except world open-fire block matching requires exact `code.Path == "fire"` (case-insensitive) or `IIgnitable.OnTryIgniteStack != EnumIgniteState.NotIgnitable`.

- **EARS-16.1:** `WHEN` checking nearby blocks for bow-draw auto-ignition, `the system SHALL` match only exact `fire` block paths or active `IIgnitable` sources; cold/extinct firepits, `fireclay`, `firewood`, and unlit torches `SHALL NOT` trigger auto-ignition.

### `BR-17` `[Current]` — Water & Rain Extinguishing (replaces `BR-08`)

Identical to `BR-08` except in-flight `EntityFlamingArrow` extinguishment sweeps persistent tick-to-tick positions via exact 3D Amanatides-Woo DDA across non-lava liquid blocks.

- **EARS-17.1:** `WHEN` an un-stuck lit `EntityFlamingArrow` moves between server ticks, `the system SHALL` sweep `[lastPos → currentPos]` via exact 3D DDA against `BlockLayersAccess.Fluid` (excluding `lava`) before `base.OnGameTick`, `IsColliding`, and `ImpactOnEntity`, extinguishing immediately on intersection.

### `BR-18` `[Current]` — Enemy Hit & Fuel-Scaled Fire DoT (replaces `BR-12`)

Identical to `BR-12` except bonus fire DoT ticks preserve the target's prior `invulnerable` activity timer.

- **EARS-18.1:** `WHEN` `FireDotSystem` applies a bonus `EnumDamageType.Fire` tick via `ReceiveDamage`, `the system SHALL` snapshot and restore `entity.ActivityTimers["invulnerable"]` (or remove it if absent before the tick) so consecutive arrow hits continue to deal full piercing damage.

---

## Known Pitfalls

1. **Parameterless `harmony.UnpatchAll()`:** NEVER call `UnpatchAll()` without `Mod.Info.ModID`; it strips other mods' Harmony patches on world exit.
2. **Client Types in Universal `ModSystem`:** NEVER declare fields/parameters/methods referencing `Vintagestory.API.Client`, `Cairo`, or `OpenTK` inside `FlamingArrowModSystem`.
3. **Attaching `despawn` Behavior to `charredarrow.json`:** NEVER attach `{ code: "despawn" }` to `charredarrow.json` (or it will vanish after 10 minutes instead of acting as a permanent marker).
4. **Ignoring `world.Claims` or `allowFireSpread`:** NEVER place `game:fire` or trigger `IIgnitable` without checking claim permissions and `World.Config.GetBool("allowFireSpread", true)`.
5. **Omitting `game:` Domain Prefix:** NEVER write `"arrowhead-{material}"` or `"fire"` without `"game:"` in JSON/code (1.23 resolves omitted domains to `flamingarrow:`).
6. **Floating Stuck Arrows:** Vanilla `EntityProjectile` stays frozen in mid-air if its supporting block is mined. Always re-check `collTester.IsColliding` and clear `Stuck` when unsupported.
7. **Inventory Burn vs Entity Burn Desync:** Never hardcode burn hours in JSON only; apply `config.Fuel[fuel].BurnHours` dynamically or sync `TransitionHours` from config so user config edits affect both hand and stuck timers.
8. **Prefix Matching `"fire"` Blocks:** Never use `PathStartsWith("fire")` when detecting open fire (falsely matches cold firepits, `fireclay`, and `firewood`).
9. **Endpoint-Only Water Checks on Projectiles:** `EntityBehaviorPassivePhysics` runs on the 60 Hz physics loop outside `OnGameTick`; persist last position across ticks and sweep via exact 3D DDA.
10. **DoT Invulnerability Lockout:** `EntityBehaviorHealth` sets 500 ms `invulnerable` whenever `damage > 0.05`; preserve/restore `ActivityTimers["invulnerable"]` in bonus DoT ticks.

---

## Change Log

| Date | IDs | Change | Reason | Approved By |
| :--- | :--- | :--- | :--- | :--- |
| 2026-12-28 | `SPECS.md` | Migrated to canonical contract format (`[Current]` tags, `Constraints`, `Change Log`, updated `Stack & Architecture`) | Align product spec with canonical contract; remove obsolete builder-decision placeholders | User + LLM |
| 2026-12-28 | `BR-03` → `BR-15` | `RainExtinguishThreshold` default `0.5` → `0.1` | `WeatherSystemBase.GetPrecipitation()` scales `0.0`–`0.5`; light rain failed to extinguish exposed lit arrows | User + LLM |
| 2026-12-28 | `BR-05` → `BR-16` | Exact `code.Path == "fire"` check | `PathStartsWith("fire")` falsely matched cold firepits, `fireclay`, and `firewood` | User + LLM |
| 2026-12-28 | `BR-08` → `BR-17` | Persistent-position 3D DDA water sweep | Physics runs outside `OnGameTick`; fast arrows skipped over water blocks | User + LLM |
| 2026-12-28 | `BR-12` → `BR-18` | Preserve/restore `invulnerable` timer in bonus DoT ticks | 500 ms DoT ticks re-armed 500 ms invulnerability frames and blocked subsequent arrow damage | User + LLM |
