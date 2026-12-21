# Flaming Arrow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the `flamingarrow` Vintage Story `1.22.7` (`.NET 10`, `1.23.0`-ready) code mod implementing craftable straw, linen+fat, and resin flaming arrows per `SPECS.md` (Approach A).

**Architecture:** `flamingarrow:arrow-{fuel}-{state}-{material}` items (`ItemFlamingArrow : ItemArrow`) are discovered natively by vanilla `ItemBow` (`arrow-*` prefix + `tags: ["arrow"]`). `EntityFlamingArrow` and `EntityCharredArrow` handle exact-angle sticking, persistent `Calendar.TotalHours` burnout, permanent charred arrowhead markers, rain/water extinguishing, claim-safe block/firepit ignition, and fuel-scaled enemy fire DoT (`FireDotSystem`), with 1 minimal Harmony postfix on `ItemBow.OnHeldInteractStep` and strict universal vs. client-only `ModSystem` isolation (`BR-05`).

**Tech Stack:** C# / `.NET 10` (`net10.0`), Vintage Story `1.22.7` (`VintagestoryAPI`, `VSEssentials`, `VSSurvivalMod`, `0Harmony`), Vintage Story JSON assets, `xUnit` (`tests/FlamingArrow.Tests`), `vsmodtoolkit` (`vs_scaffold_mod`, `vs_validate_mod`, `vs_run_smoke_test`).

**Spec:** [SPECS.md](file:///C:/Users/Daniel/Antigravity/VintageStoryMods/FlamingArrow/SPECS.md)

## Global Constraints

- Target Vintage Story `1.22.7` (`stable122`, `L:\Vintage Story\Vintagestory1.22`), `<TargetFramework>net10.0</TargetFramework>`, `<Private>false</Private>` on all VS/Harmony DLL references.
- Mod ID `flamingarrow`, C# Namespace `FlamingArrow`, explicit `game:` / `flamingarrow:` domain prefixes everywhere, `tags: ["arrow"]` on all arrow items.
- Exactly 10 supported materials (`flint`, `copper`, `tinbronze`, `bismuthbronze`, `blackbronze`, `gold`, `silver`, `iron`, `meteoriciron`, `steel`); exclude `crude`, `erel`, `bone`, `obsidian`.
- Fuel defaults: `straw` (`24.0`h, Light `[4,4,12]`, Held `[4,4,8]`, DoT `4.0s @ 1.0` total DPS), `linen` (`48.0`h, Light `[4,4,14]`, Held `[4,4,10]`, DoT `8.0s @ 1.5` total DPS), `resin` (`96.0`h, Light `[4,4,15]`, Held `[4,4,11]`, DoT `14.0s @ 2.25` total DPS).
- Strict client/server isolation: ZERO `Vintagestory.API.Client`, `Cairo`, or `OpenTK` references in `FlamingArrowModSystem` or any server-reachable universal type.
- `Dispose()` MUST call `harmony?.UnpatchAll(Mod.Info.ModID)` (never parameterless `UnpatchAll()`).
- Feature work runs on `feature/flaming-arrow` branched from `chore/project-onboarding` HEAD (`.gitignore` + `SPECS.md` present; never commit directly to `main`/`dev`; never merge/push without user approval).

## Review Focus

1. **Malformed or out-of-range `ModConfig/flamingarrow.json`** (`BurnHours <= 0`, `LightHsv[2] > 31`, negative DPS, missing fuel entries) → clamped to safe bounds with warning rather than crashing or producing infinite/zero light (Task 1).
2. **Stuck lit arrow reloaded after chunk unload past `burnEndTotalHours`** → transitions immediately to `EntityCharredArrow` on reload without staying lit or vanishing (Tasks 1 & 4).
3. **Lit arrow breaks on enemy hit (`breakChanceOnImpact` triggers `Die()`)** → target still receives full fuel-scaled fire DoT (Task 4).
4. **Lit flaming arrow held in offhand while drawing a bow with unlit arrows** → MUST NOT trigger bow-draw auto-ignition (`EARS-07.3`) (Task 5).
5. **Re-hitting a burning enemy with a weaker fuel (e.g., `straw` on `resin`) or target entering water** → never downgrades remaining duration or DPS, and water clears both `FireDotTracker` and `IsOnFire` immediately (Task 1).

---

## File Structure Map

| File | Responsibility |
| :--- | :--- |
| `FlamingArrow.csproj`, `modinfo.json` | `.NET 10` mod build & metadata (`1.22.7` refs with `<Private>false</Private>`) |
| `tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` | `xUnit` pure-logic & asset-contract test project |
| `src/Domain/ArrowConstants.cs` | Canonical 10 materials, 3 fuels, vanilla damage/break tables, code builders |
| `src/Config/FlamingArrowConfig.cs` | `ModConfig/flamingarrow.json` POCO, defaults, bounds clamping |
| `src/Domain/BurnMath.cs` | Burn end-hour math, remaining-hour sync, extinguish & chunk-reload predicates |
| `src/Domain/FireDotTracker.cs` | Pure-C# fuel-scaled DoT state machine (upgrade, 0.5s tick, total-DPS split, extinguish) |
| `assets/flamingarrow/itemtypes/tool/flamingarrow.json` | `flamingarrow:arrow-{fuel}-{state}-{material}` item definitions |
| `assets/flamingarrow/entities/nonliving/projectile/flamingarrow.json` | `flamingarrow:flamingarrow-{fuel}-{material}` entity definitions |
| `assets/flamingarrow/entities/nonliving/projectile/charredarrow.json` | `flamingarrow:charredarrow-{material}` non-despawning charred stub entities |
| `assets/flamingarrow/shapes/.../*.json` | Wrapped arrow & charred arrowhead stub shapes (`copper`, `stone`, `gold`, `silver`) |
| `assets/flamingarrow/recipes/grid/flamingarrow.json` | 3 shapeless grid recipes (`drygrass`, `cloth+fat` x4, `resin`) |
| `assets/flamingarrow/lang/en.json` | English item/entity/tooltip strings |
| `src/Items/ItemFlamingArrow.cs` | Manual `IIgnitable` lighting, `GetLightHsv`, `OnHeldIdle`/`OnGroundIdle` extinguish, `EnumTransitionType.Burn` sync |
| `src/Systems/FireDotSystem.cs` | Server tick listener driving `FireDotTracker` against live `Entity` instances |
| `src/Entities/EntityCharredArrow.cs` | Permanent charred stub, unstick-on-support-break, `OnCollected` → `game:arrowhead-{material}` |
| `src/Entities/EntityFlamingArrow.cs` | `LightHsv`, `PreInitialize` auto-light, `IsColliding` block/firepit ignition, `ImpactOnEntity` DoT, `OnGameTick` burnout/extinguish |
| `src/Systems/IgnitionSourceDetector.cs` | Pure + world checks for offhand lit torch (`!ItemFlamingArrow`) & nearby fire sources |
| `src/Systems/BowDrawIgnitionPatch.cs` | Single Harmony postfix on `ItemBow.OnHeldInteractStep` |
| `src/Systems/FlamingArrowModSystem.cs` | Universal `ModSystem` (config, registrations, server `FireDotSystem`, `Harmony` patch/unpatch) |
| `src/Systems/FlamingArrowClientModSystem.cs` | Client-only `ModSystem` (`ShouldLoad(Client)`) for flame/smoke/ember particles & draw cues |

---

### Task 1: Branch Setup, Mod Scaffold & Pure Domain Logic

**Files:**
- Create: `FlamingArrow.csproj`, `modinfo.json` (via `vs_scaffold_mod`)
- Create: `tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
- Create: `src/Domain/ArrowConstants.cs`
- Create: `src/Config/FlamingArrowConfig.cs`
- Create: `src/Domain/BurnMath.cs`
- Create: `src/Domain/FireDotTracker.cs`
- Test: `tests/FlamingArrow.Tests/ArrowConstantsTests.cs`, `FlamingArrowConfigTests.cs`, `BurnMathTests.cs`, `FireDotTrackerTests.cs`

**Interfaces:**
- Consumes: `SPECS.md` `BR-01`, `BR-03`, `BR-06`, `BR-08`, `BR-09`, `BR-12`, `BR-13`
- Produces:
  - `ArrowConstants`: `SupportedMaterials` (`IReadOnlyList<string>`), `SupportedFuels` (`IReadOnlyList<string>`), `GetBaseDamage(string material)`, `GetBreakChance(string material)`, `ItemCode(string fuel, string state, string material)`, `EntityCode(string fuel, string material)`, `CharredEntityCode(string material)`, `VanillaArrowheadCode(string material)`
  - `FuelConfig` & `FlamingArrowConfig`: `CreateDefault()`, `ValidateAndClamp(out List<string> warnings)`, `GetFuel(string fuel)`
  - `BurnMath`: `ComputeEndTotalHours(double nowTotalHours, double remainingHours)`, `ComputeRemainingHours(double nowTotalHours, double burnEndTotalHours)`, `IsBurnExpired(double nowTotalHours, double burnEndTotalHours)`, `ShouldExtinguish(bool isSwimmingOrInWater, bool isSkyExposed, float precipitation, float rainThreshold)`
  - `FireDotTracker`: `ApplyOrRefresh(long entityId, double durationSeconds, float totalDps, long? causeEntityId)`, `Tick(float dtSeconds, Func<long, (bool alive, bool inWater)> stateProbe, Action<long, float, bool, long?> applyTick)`, `ActiveCount`

- [ ] **Step 1: Create `feature/flaming-arrow` branch and scaffold mod + test projects**
  - Run `git checkout -b feature/flaming-arrow`.
  - Call `vs_scaffold_mod(outputDirectory: "C:\\Users\\Daniel\\Antigravity\\VintageStoryMods\\FlamingArrow", modId: "flamingarrow", modName: "Flaming Arrow", templateType: "code", includeHarmony: true, side: "Universal", modVersion: "1.0.0")`.
  - Ensure `FlamingArrow.csproj` targets `net10.0`, references `L:\Vintage Story\Vintagestory1.22\VintagestoryAPI.dll`, `Mods\VSEssentials.dll`, `Mods\VSSurvivalMod.dll`, and `Lib\0Harmony.dll` with `<Private>false</Private>`, and excludes `tests/**` from `<Compile>` / `<None>`.
  - Create `tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj` (`net10.0`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Newtonsoft.Json`) referencing `FlamingArrow.csproj` (or linked pure-logic files if VS DLLs aren't needed in unit tests).

- [ ] **Step 2: Write failing unit tests for `ArrowConstants`, `FlamingArrowConfig`, `BurnMath`, and `FireDotTracker`**
  - `ArrowConstantsTests`:
    - `SupportedMaterials_ContainsExactlyTenExpectedMaterials` (asserts 10 items, excludes `crude`, `erel`, `bone`, `obsidian`).
    - `BaseDamage_And_BreakChance_MatchVanillaArrowJson` (`flint: -0.5/0.25`, `steel: 2.5/0.07`, etc.).
  - `FlamingArrowConfigTests` *(pins Review Focus #1)*:
    - `CreateDefault_MatchesTorchAnchoredDefaults` (`straw: 24h / [4,4,12] / [4,4,8] / 4s @ 1.0`, `linen: 48h / [4,4,14] / [4,4,10] / 8s @ 1.5`, `resin: 96h / [4,4,15] / [4,4,11] / 14s @ 2.25`, `AutoLightRadius: 2.5f`, `RainExtinguishThreshold: 0.5f`).
    - `ValidateAndClamp_ClampsOutOfRangeAndMissingFuels_WithWarnings` (tests `BurnHours = -5`, `LightHsv = [99, 0, 50]`, `DotDamagePerSecond = -1`, `Fuels = null` -> clamps & emits warnings).
  - `BurnMathTests` *(pins Review Focus #2)*:
    - `IsBurnExpired_TrueWhenReloadedPastEndTotalHours` (`ComputeEndTotalHours(100.0, 24.0) == 124.0`, `IsBurnExpired(125.0, 124.0) == true`, `ComputeRemainingHours(125.0, 124.0) == 0.0`).
    - `ShouldExtinguish_CoversWaterAndSkyExposedRainOnly` (under roof in heavy rain -> `false`; sky-exposed at `0.5f` -> `true`; in water -> `true`).
  - `FireDotTrackerTests` *(pins Review Focus #5)*:
    - `ApplyOrRefresh_NeverDowngradesStrongerOrLongerBurn` (apply `resin` `14s @ 2.25`, then `straw` `4s @ 1.0` -> remains `14s @ 2.25`).
    - `Tick_ComputesTotalDpsMinusVanillaFire_AndHandlesSubHalfDps` (`2.25` DPS -> `useVanillaIsOnFire = true`, bonus `1.75` DPS; `0.0` DPS -> `useVanillaIsOnFire = false`, bonus `0.0`).
    - `Tick_ExtinguishesImmediatelyInWaterOrWhenDead` (returns `clearVanillaFire = true` and removes entry).

- [ ] **Step 3: Run tests to verify failure**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
  - Expected: FAIL (types/methods do not exist yet).

- [ ] **Step 4: Implement `ArrowConstants`, `FlamingArrowConfig`, `BurnMath`, and `FireDotTracker`**
  - Implement clean, immutable/validated types matching all signatures above in `src/Domain/` and `src/Config/`.

- [ ] **Step 5: Run tests and mod build to verify pass**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj && dotnet build FlamingArrow.csproj`
  - Expected: All tests PASS, `FlamingArrow.csproj` builds with 0 errors.

- [ ] **Step 6: Commit Task 1**
  - Stage `.csproj`, `modinfo.json`, `src/Domain/*`, `src/Config/*`, `tests/*`; approve with `git_guard.py --approve`; commit `feat(core): scaffold mod and add pure domain/config logic`.

---

### Task 2: JSON Assets — Items, Entities, Shapes, Recipes & Localization

**Files:**
- Create: `assets/flamingarrow/itemtypes/tool/flamingarrow.json`
- Create: `assets/flamingarrow/entities/nonliving/projectile/flamingarrow.json`
- Create: `assets/flamingarrow/entities/nonliving/projectile/charredarrow.json`
- Create: `assets/flamingarrow/shapes/item/tool/flamingarrow-{copper,stone,gold,silver}.json`
- Create: `assets/flamingarrow/shapes/entity/nonliving/projectile/flamingarrow-{copper,stone,gold,silver}.json`
- Create: `assets/flamingarrow/shapes/entity/nonliving/projectile/charredarrow-{copper,stone,gold,silver}.json`
- Create: `assets/flamingarrow/recipes/grid/flamingarrow.json`
- Create: `assets/flamingarrow/lang/en.json`
- Test: `tests/FlamingArrow.Tests/AssetContractTests.cs`

**Interfaces:**
- Consumes: `ArrowConstants` (10 materials, 3 fuels, code conventions), vanilla `survival:shapes/item/tool/arrow-*.json` & `survival:shapes/entity/nonliving/projectile/arrow/*.json` & `arrowhead-*.json`
- Produces: Registered JSON item/entity/recipe assets matching `SPECS.md` `BR-01`, `BR-02`, `BR-07`, `BR-10`, `BR-13`

- [ ] **Step 1: Write failing `AssetContractTests`**
  - `FlamingArrowItemJson_Has10Materials_3Fuels_ArrowTag_AndExplicitDomains` (parses `flamingarrow.json`, verifies `class: "ItemFlamingArrow"`, `tags: ["arrow"]`, `maxstacksizeByType` `1` for `*-lit-*` and `64` for `*-unlit-*`, `arrowEntityCodeByType` prefixed with `flamingarrow:`, `combustibleProps`/`transitionableProps` `game:arrowhead-{material}`).
  - `ProjectileEntities_HaveNoDespawnBehavior` (verifies neither `flamingarrow.json` nor `charredarrow.json` attaches `despawn`, `charredarrow.json` uses `EntityCharredArrow`, `flamingarrow.json` uses `EntityFlamingArrow`).
  - `GridRecipes_MatchStrawLinenResinSpec` (verifies 3 recipes: `game:drygrass` 1->1, `game:cloth-*` + `game:fat` 4->4, `game:resin` 1->1, each with `allowedVariants` matching the 10 materials).

- [ ] **Step 2: Run tests to verify failure**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj --filter AssetContractTests`
  - Expected: FAIL (asset files not found).

- [ ] **Step 3: Author shapes, itemtypes, entities, recipes, and `en.json`**
  - Base `flamingarrow-*` shapes on vanilla `survival:shapes/.../arrow/*.json` with a small fuel-wrap bundle element near the arrowhead using vanilla textures (`game:block/hay/normal-top` for `straw`, `game:block/cloth/...` for `linen`, `game:item/resource/resin` or `game:block/wood/bark/...` for `resin`).
  - Base `charredarrow-*` shapes on vanilla arrowhead tip elements only (no shaft/fletching) textured with `game:block/coal/charcoal`.
  - Author `flamingarrow.json` (item), `flamingarrow.json` (entity), `charredarrow.json` (entity), `recipes/grid/flamingarrow.json`, and `lang/en.json`.

- [ ] **Step 4: Run `AssetContractTests` and `vs_validate_mod`**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
  - Call: `vs_validate_mod(modPath: "C:\\Users\\Daniel\\Antigravity\\VintageStoryMods\\FlamingArrow", buildCode: false, version: "stable122")`
  - Expected: All tests PASS, `vs_validate_mod` reports 0 errors.

- [ ] **Step 5: Commit Task 2**
  - Stage `assets/` and `tests/FlamingArrow.Tests/AssetContractTests.cs`; approve; commit `feat(assets): add flaming arrow items, entities, shapes, recipes, and lang`.

---

### Task 3: `ItemFlamingArrow` — Manual Ignition, `EnumTransitionType.Burn` & Hand Extinguish

**Files:**
- Create: `src/Items/ItemFlamingArrow.cs`
- Test: `tests/FlamingArrow.Tests/ItemFlamingArrowTests.cs` (pure variant/transition helper methods)

**Interfaces:**
- Consumes: `ArrowConstants`, `FlamingArrowConfig`, `BurnMath`
- Produces: `ItemFlamingArrow : ItemArrow` with:
  - `FuelKey` (`string`), `MaterialKey` (`string`), `IsLitVariant` (`bool`)
  - `static double GetRemainingBurnHours(IWorldAccessor world, ItemStack stack, FlamingArrowConfig config)`
  - `static ItemStack CreateLitStack(IWorldAccessor world, string fuel, string material, double? remainingHours, FlamingArrowConfig config)`
  - `static ItemStack CreateUnlitStack(IWorldAccessor world, string fuel, string material, int stackSize = 1)`
  - `GetTransitionableProperties(...)`, `GetLightHsv(...)`, `OnHeldInteractStart(...)`, `OnHeldInteractStep(...)`, `OnHeldIdle(...)`, `OnGroundIdle(...)`, `GetHeldItemInfo(...)`

- [ ] **Step 1: Write failing unit tests for `ItemFlamingArrow` pure helpers**
  - `ParseVariant_ExtractsFuelStateMaterial` (`"arrow-linen-lit-steel"` -> `("linen", true, "steel")`).
  - `ComputeTransitionedHoursFromRemaining_ClampsToZeroToBurnHours` (given `BurnHours = 48`, `remaining = 12` -> `transitionedHours = 36`).

- [ ] **Step 2: Run test to verify failure**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj --filter ItemFlamingArrowTests`
  - Expected: FAIL.

- [ ] **Step 3: Implement `src/Items/ItemFlamingArrow.cs`**
  - Override `GetTransitionableProperties` to return `EnumTransitionType.Burn` with `TransitionHours = config.GetFuel(FuelKey).BurnHours` and `TransitionedStack = game:arrowhead-{MaterialKey}` when `IsLitVariant`.
  - Override `GetLightHsv` to return `config.GetFuel(FuelKey).HeldLightHsv` when `IsLitVariant`, else `null` (`EARS-07.3`).
  - Implement `OnHeldInteractStart` / `OnHeldInteractStep` mirroring `BlockTorch` against `IIgnitable` with `world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use)` (`BR-04`).
  - Implement `OnHeldIdle` / `OnGroundIdle` using `BurnMath.ShouldExtinguish` (`WeatherSystemBase` + `Swimming`/liquid check) to play `sounds/effect/extinguish` and revert to `unlit` (`BR-08`).

- [ ] **Step 4: Run tests and mod build**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj && dotnet build FlamingArrow.csproj`
  - Expected: PASS, 0 errors.

- [ ] **Step 5: Commit Task 3**
  - Stage `src/Items/ItemFlamingArrow.cs` and `tests/FlamingArrow.Tests/ItemFlamingArrowTests.cs`; approve; commit `feat(items): implement ItemFlamingArrow ignition, burn timer, and hand extinguish`.

---

### Task 4: `FireDotSystem`, `EntityFlamingArrow` & `EntityCharredArrow`

**Files:**
- Create: `src/Systems/FireDotSystem.cs`
- Create: `src/Entities/EntityCharredArrow.cs`
- Create: `src/Entities/EntityFlamingArrow.cs`
- Test: `tests/FlamingArrow.Tests/ProjectileLogicTests.cs`

**Interfaces:**
- Consumes: `FlamingArrowConfig`, `BurnMath`, `FireDotTracker`, `ItemFlamingArrow`
- Produces:
  - `FireDotSystem` (`RegisterBurn(Entity target, string fuel, long? causeEntityId)`, `OnServerTick(float dt)`)
  - `EntityCharredArrow : EntityProjectile` (no despawn, unsticks if support broken, `OnCollected` returns `game:arrowhead-{material}`)
  - `EntityFlamingArrow : EntityProjectile` (`PreInitialize`, `OnGameTick`, `IsColliding`, `ImpactOnEntity`, `OnCollected`, `ClientParticleHook` static delegate)

- [ ] **Step 1: Write failing unit tests for projectile decision helpers (`ProjectileLogicTests`)**
  - `ShouldTransitionToCharred_TrueOnReloadWhenBurnExpired` *(pins Review Focus #2)*.
  - `ApplyImpactEffects_RegistersDotEvenWhenArrowBreaks` *(pins Review Focus #3: pure helper verifies DoT registration runs independently of `DropOnImpactChance` / `Die()`)*.
  - `SelectBlockIgnitionAction_PrefersIgnitableBeforeCombustible_AndRespectsClaimsAndFireSpread` (tests `IIgnitable` -> `Use` claim, fallback `CombustibleProps` -> `BuildOrBreak` + `allowFireSpread`).

- [ ] **Step 2: Run test to verify failure**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj --filter ProjectileLogicTests`
  - Expected: FAIL.

- [ ] **Step 3: Implement `FireDotSystem`, `EntityCharredArrow`, and `EntityFlamingArrow`**
  - `FireDotSystem`: 0.5s server game-tick listener wrapping `FireDotTracker`, refreshing `target.IsOnFire = true` and `OnFireBeginTotalMs` when `dps >= 0.5f` (for `resin` 14s), applying `EnumDamageType.Fire`, and clearing on death/water (`BR-12`).
  - `EntityCharredArrow`: clears `Stuck` if `!collTester.IsColliding(...)` (`BR-09.4`), returns `game:arrowhead-{material}` on `OnCollected` (`BR-10.3`).
  - `EntityFlamingArrow`:
    - `PreInitialize`: initializes `isLit`, `burnEndTotalHours`, `LightHsv` from `ProjectileStack` (or auto-light attribute), syncs `WatchedAttributes`.
    - `OnGameTick`: server checks `BurnMath.IsBurnExpired` → spawns `EntityCharredArrow` at exact `Pos` and calls `Die()` (`BR-10.1`); checks `BurnMath.ShouldExtinguish` → extinguishes to `unlit`, starts 600s despawn timer (`BR-08.2`); checks support-block collision (`BR-09.4`). Client invokes `ClientParticleHook?.Invoke(this)` when `isLit`.
    - `IsColliding`: server once-per-collision checks `IIgnitable` (`Use` claim) then `CombustibleProps.BurnDuration > 0` (`allowFireSpread` + `BuildOrBreak` claim) to place `game:fire` (`BR-11`).
    - `ImpactOnEntity`: server records `isLit` + `fuel` BEFORE calling `base.ImpactOnEntity(target)` (which may call `Die()`), then calls `FireDotSystem.RegisterBurn` (`BR-12`).

- [ ] **Step 4: Run tests and mod build**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj && dotnet build FlamingArrow.csproj`
  - Expected: PASS, 0 errors.

- [ ] **Step 5: Commit Task 4**
  - Stage `src/Systems/FireDotSystem.cs`, `src/Entities/*`, `tests/FlamingArrow.Tests/ProjectileLogicTests.cs`; approve; commit `feat(entities): add FireDotSystem, EntityFlamingArrow, and EntityCharredArrow`.

---

### Task 5: `IgnitionSourceDetector`, `BowDrawIgnitionPatch`, Universal & Client `ModSystem`s

**Files:**
- Create: `src/Systems/IgnitionSourceDetector.cs`
- Create: `src/Systems/BowDrawIgnitionPatch.cs`
- Create: `src/Systems/FlamingArrowModSystem.cs`
- Create: `src/Systems/FlamingArrowClientModSystem.cs`
- Test: `tests/FlamingArrow.Tests/IgnitionSourceDetectorTests.cs`

**Interfaces:**
- Consumes: `FlamingArrowConfig`, `ItemFlamingArrow`, `EntityFlamingArrow`, `EntityCharredArrow`, `FireDotSystem`
- Produces:
  - `IgnitionSourceDetector.IsOpenFireOffhandItem(CollectibleObject? item, string? blockStateVariant)` (returns `false` for `ItemFlamingArrow`, `true` for lit `BlockTorch` or `has-open-fire` non-arrow items)
  - `BowDrawIgnitionPatch` (1 Harmony postfix on `ItemBow.OnHeldInteractStep`)
  - `FlamingArrowModSystem : ModSystem` (universal, zero client namespaces)
  - `FlamingArrowClientModSystem : ModSystem` (`ShouldLoad(EnumAppSide.Client)`, client particles + draw-cue particles)

- [ ] **Step 1: Write failing unit tests for `IgnitionSourceDetector`** *(pins Review Focus #4)*
  - `IsOpenFireOffhandItem_FalseForLitFlamingArrow` (asserts `EARS-07.3`: holding a lit flaming arrow in offhand returns `false`).
  - `IsOpenFireOffhandItem_TrueForLitTorchOrOpenFireBlock` (asserts `torch-basic-lit-up` / `has-open-fire` returns `true`, `extinct` returns `false`).

- [ ] **Step 2: Run test to verify failure**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj --filter IgnitionSourceDetectorTests`
  - Expected: FAIL.

- [ ] **Step 3: Implement `IgnitionSourceDetector`, `BowDrawIgnitionPatch`, `FlamingArrowModSystem`, and `FlamingArrowClientModSystem`**
  - `BowDrawIgnitionPatch`: Harmony postfix on `ItemBow.OnHeldInteractStep` sets `slot.Itemstack.Attributes.SetBool("flamingarrowAutoLit", true)` when `config.EnableBowDrawAutoLight` is true, next arrow is unlit `ItemFlamingArrow`, and `IgnitionSourceDetector.HasIgnitionSource(byEntity, config.AutoLightRadius)` is true. Clears flag on `OnHeldInteractCancel`/`OnHeldInteractStop` (or reads & clears in `EntityFlamingArrow.PreInitialize` + server re-verification).
  - `FlamingArrowModSystem`: loads/clamps `ModConfig/flamingarrow.json`, registers `ItemFlamingArrow`, `EntityFlamingArrow`, `EntityCharredArrow`, registers `FireDotSystem` on server, applies `Harmony(Mod.Info.ModID)` patch, and calls `harmony?.UnpatchAll(Mod.Info.ModID)` in `Dispose()`.
  - `FlamingArrowClientModSystem`: `ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client`; wires `EntityFlamingArrow.ClientParticleHook` and bow-draw ignition particle/sound feedback using `ICoreClientAPI`.

- [ ] **Step 4: Run tests and `vs_validate_mod` (with C# build & `1.23` CIL side-isolation scan)**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj`
  - Call: `vs_validate_mod(modPath: "C:\\Users\\Daniel\\Antigravity\\VintageStoryMods\\FlamingArrow", buildCode: true, version: "stable122")`
  - Expected: All tests PASS, `vs_validate_mod` reports 0 errors and 0 `1.23-SIDE-VIOLATION` issues.

- [ ] **Step 5: Commit Task 5**
  - Stage `src/Systems/*`, `tests/FlamingArrow.Tests/IgnitionSourceDetectorTests.cs`; approve; commit `feat(systems): wire ModSystems, bow-draw auto-ignition, and client particles`.

---

### Task 6: Full Validation, Headless Server Smoke Test & Serena Memory Sync

**Files:**
- Modify: Serena memories (`core`, `tech_stack`, `suggested_commands`, `conventions`, `task_completion`)

- [ ] **Step 1: Run full unit test suite**
  - Run: `dotnet test tests/FlamingArrow.Tests/FlamingArrow.Tests.csproj --verbosity normal`
  - Expected: All tests PASS.

- [ ] **Step 2: Run full static validation (`vs_validate_mod`)**
  - Call: `vs_validate_mod(modPath: "C:\\Users\\Daniel\\Antigravity\\VintageStoryMods\\FlamingArrow", buildCode: true, version: "stable122")`
  - Expected: 0 errors, 0 warnings/violations.

- [ ] **Step 3: Run headless server smoke test (`vs_run_smoke_test`)**
  - Call: `vs_run_smoke_test(modPath: "C:\\Users\\Daniel\\Antigravity\\VintageStoryMods\\FlamingArrow", mode: "server", buildCode: true, version: "stable122")`
  - Expected: Server boots cleanly, `flamingarrow` loads with 0 exceptions or asset errors.

- [ ] **Step 4: Sync Serena memories & verify clean Git state**
  - Write `core`, `tech_stack`, `suggested_commands`, `conventions`, `task_completion` memories in Serena.
  - Run `git status --short && git log --oneline -n 6`.
  - Expected: Clean working tree on `feature/flaming-arrow` (only untracked `_notes/` if untouched).
