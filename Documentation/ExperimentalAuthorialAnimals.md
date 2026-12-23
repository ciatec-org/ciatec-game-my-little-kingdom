# Experimental Authorial Animal Assets, Organic Behavior & Village Villager Refinements (AN-01)

> **Status:** Published experimental checkpoint on branch `feature/authorial-animal-redesign`. The visual implementation of all six authorial animal species (Chicken, Sheep, Cow, Woodland Deer, Duck, and Small Bird), shadow removal, and minimalist village villager diversity (`1.75x`) has been visually approved by Gabriel. Not yet merged into `develop`, and formal scientific/pedagogical validation plus resolution of the known pending technical issues below remain deferred to the final experimental consolidation.

## 1. Visual Refinements Implemented

### 1.1 Removal of Individual Animal Ground Shadows
- Removed `Shadow` child sprite generation from `VillageAnimalEcosystem` and removed shadow rendering logic from `VillageAnimalAgent` and `VillageAnimalSpeciesProfile`.
- Zero replacement shadows were introduced. All active animal actors render strictly a single body `SpriteRenderer` with bottom-center pivots `(0.5, 0)` and `SortingGroup` depth sorting (`VillagePrototype.GroundOrder`), keeping aerial elevation coherent for flying birds.

### 1.2 Minimalist Village Villager Scale (`1.75x`) & Visual Diversity
- Preserved Gabriel's approved **`1.75x`** villager scale (`localScale = 1.54`, `0.289` world units ≈ 65% of doorway height) and minimalist `10×18 px @ 96 PPU` silhouette without altering the detailed frontal trial characters.
- Created **36 reusable pixel-art village resident sprite variants** (`Assets/Art/Converted/Characters/VillageResidents/Resident_{skin}_{shirt}.png`, Point filtering, bottom-center pivot `(0.5, 0)`), matching the authorial trial villager palettes from `Assets/Data/VillagerCatalog.asset`:
  - **6 skin tones:** `fair` (light), `peach` (light-warm), `tan` (intermediate 1), `brown` (intermediate 2), `deep` (dark 1), `ebony` (dark 2).
  - **6 medieval shirt colors:** `blue` (slate blue), `green` (pine-teal green), `ochre` (warm ochre), `terracotta` (rust), `plum` (muted plum), `linen` (cream linen), each with a subtle 1-pixel collar contrast edge separating head and torso cleanly under both daytime and nighttime lighting.
- No clothing color is exclusively tied to any skin tone; combinations are distributed deterministically via an independent Latin-square assignment across both Initial (`8`) and Completed/Menu (`26`) residents, completely isolated from scientific stimulus selection, scoring, and session progression.

## 2. Authorial Animal Assets & Provenance

The four initially approved isometric medieval pixel-art animal species were produced, chroma-keyed cleanly with magenta-fringe decontamination, uniformly scaled across all 4 frames per species (zero frame-to-frame body jitter), and imported as transparent uncompressed PNGs (`Point` filtering, `100 PPU`, bottom-center pivot `(0.5, 0)`):

| Species | Asset Folder | Native Frame | Calibrated `visualScale` | Gameplay Height | Habitat & Perimeter Rule | Provenance & Method |
| --- | --- | --- | --- | --- | --- | --- |
| **Galinha** (`Chicken`) | `Assets/Art/Converted/Animals/Authorial/Chicken/` | `32×32` (4 frames: `Idle`, `Walk0`, `Walk1`, `Peck`) | `0.66` | `~0.14 u` (~48% of villager) | Interior courtyard (`Town`) + external farmyard | Original pixel-art sheet generated via Antigravity `image-generator`, chroma-keyed and uniformly nearest-neighbor sliced into 4 transparent PNGs. |
| **Ovelha** (`Sheep`) | `Assets/Art/Converted/Animals/Authorial/Sheep/` | `40×40` (4 frames: `Idle`, `Walk0`, `Walk1`, `Graze`) | `0.68` | `~0.19 u` (~66% of villager) | Strictly external west pasture (`!Town`) | Original pixel-art sheet generated via Antigravity `image-generator`, chroma-keyed, despilled, and uniformly nearest-neighbor sliced into 4 transparent PNGs. |
| **Cervo da Mata** (`Woodland Deer`) | `Assets/Art/Converted/Animals/Authorial/Deer/` | `48×48` (4 frames: `Idle`, `Walk0`, `Walk1`, `Graze`) | `0.72` | `~0.27 u` (~93% of villager at ear-tips) | Strictly external eastern woodland (`!Town`) | Original pixel-art sheet generated via Antigravity `image-generator`, chroma-keyed, despilled, and uniformly nearest-neighbor sliced into 4 transparent PNGs. |
| **Vaca** (`Cow`) | `Assets/Art/Converted/Animals/Authorial/Cow/` | `52×44` (4 frames: `Idle`, `Walk0`, `Walk1`, `Graze`) | `0.76` | `~0.28 u` (sturdy, clearly larger than sheep) | Strictly external southern rural pasture (`!Town`) | Original pixel-art sheet generated via Antigravity `image-generator`, chroma-keyed, despilled, and uniformly nearest-neighbor sliced into 4 transparent PNGs. |
| **Pato** (`Duck`) | `Assets/Art/Converted/Animals/Authorial/Duck/` | `34×28` (4 frames: `Idle`, `Swim0`, `Swim1`, `Dabble`) | `0.66` | ~0.11 u | External aquatic zone only | Original OpenAI ImageGen mallard sheet, alpha-cleaned and uniformly sampled. |
| **Passarinho** (`Bird`) | `Assets/Art/Converted/Animals/Authorial/Bird/` | `30×26` (8 frames: `Idle`, `Hop`, `Walk`, `Peck`, `FlyUp`, `FlyOut`, `FlyDown`, `Land`) | `0.55` | ~0.07 u resting | Internal and external garden/perimeter habitat | Original OpenAI ImageGen sparrow sheet, alpha-cleaned and uniformly sampled. |

### Completion of the previously deferred species

The original source PNGs, hashes, full generation prompts and processing method are recorded in [AN-01 Art Provenance](ArtSources/AN01/SourceProvenance.md). The final sheets contain genuine alpha and preserve the original authored raster artwork.

- `Rio e Lago` is enabled at anchor (4, -17), radius 7, with two ducks in the initial village and three in the complete stage. The duck permits water only and each path cell must remain inside the configured radius. Swimming and returning use the same gentle swim cycle. Dabbling uses the generated head-down pose.
- `Céus e Jardins` is enabled at anchor (2, -8), radius 10, with two birds in the initial village and three in the complete stage. The anchor is closer to the southern village perimeter so flights can reach permitted exterior dry habitat as well as internal gardens. The existing flight arc uses three generated flap poses and the landing pose during the final 18% of descent. Landing targets are still validated against the existing terrain and obstacle rules.
- ReducedMotion freezes both the current animation and altitude during flight. The existing day/night behavior, environmental RNG and population cap are retained. The path initiator avoids trying to walk an empty displacement when the selected target is already the current cell.
- Legacy third-party animal files remain untouched in the repository. All six active profiles use authorial assets.

## 3. Architecture Summary

- `VillageAnimalSpeciesProfile` (`Assets/Scripts/Gallery/Animals/VillageAnimalSpeciesProfile.cs`): Per-species `ScriptableObject` profiles (`Assets/Data/Animals/Species/Species_*.asset`) with stride-matched animation speed (`strideCyclesPerUnit`), organic state weights, cohesion/separation, and day/night rest bias.
- `VillageAnimalHabitatGrid` (`Assets/Scripts/Gallery/Animals/VillageAnimalHabitatGrid.cs`): Authoritative spatial & bounded-BFS navigation derived dynamically from `VillageAuthoringLayout` (`Town`, terrain/water tilemaps, building/lot footprints, fences/walls, trees, bridges, roads, entrances). Strictly enforces Section 15.2 perimeter rules (only Chicken/Bird inside `Town`; all others strictly outside).
- `VillageAnimalAgent` & `VillageAnimalEcosystem`: Lightweight state machine (`Idle`, `Wander`, `GrazeOrPeck`, `Rest`, `Swim`, `Fly`, `ReturnHome`), staggered decision updates (`3` agents/frame), isolated environmental `System.Random` (never touching `UnityEngine.Random` or scientific trial randomness), day/night gradual resting without despawning, and seamless `GamePreferences.ReducedMotion` freezing.
- `VillageAuthoringWindow` & `VillageAuthoringValidation`: Expose villager scale controls, population cap, habitat zone summaries, Scene View guides, and structural/perimeter validation inside the Village Editor.

## 4. Verification & Performance Summary (prior four-species checkpoint)

- `KingdomValidation.Run`: **PASS (927 checks)**
- `VillageAnimalEcosystemPlayModeTests`: **3/3 passed, 0 failed** (verifying `isAuthorialArt == true` on every active animal, zero ground shadows, strict perimeter enforcement over 90s simulated daytime movement, diverse village residents across light/intermediate/dark skin tones and shirt colors at `1.75x`, day/night calm rest modulation, `ReducedMotion` freeze & resume, and `UnityEngine.Random` isolation).
- `TrialTelemetryChecks.RunPlay`: **PASS** (telemetry v1.0, E4/E5 stimuli, pause/focus/interruption completely unaffected).
- `PlayModeFlowChecks.Run`: **COMPLETE — real Play Mode flow passed**.
- **Performance benchmark** (AMD Ryzen 3 3200G / Radeon Vega 8 / 14,264 MB RAM, `1280×720`, 1,000 deterministic steps): `0.0441 ms/frame` for 22 organic animals (`< 0.3%` of a 60 FPS budget).
- **Windows x64 executable:** Built cleanly with `0` errors and passed standalone launch smoke test (`LaunchedCleanly = True`, `PlayerLogErrors = 0`).


## 5. Six-species completion

The expanded ecosystem PlayMode test covers both stages, all six active species, water/radius confinement of ducks, observed swimming, bird flight, valid landing, use of the landing sprite, valid perimeter, absence of extra renderers/shadows and original art flags. The existing day/night, ReducedMotion, environmental RNG and resident checks are retained.

The initial six-species test revealed a same-cell target path indexing failure; the targeted guard resolved it. The repeat passed all three AN-01 PlayMode tests; all three also passed in the general PlayMode regression run.

| Validation | Result |
| --- | --- |
| KingdomValidation.Run | 927 checks passed |
| VillageAnimalEcosystemPlayModeTests | 3/3 passed after navigation guard |
| TrialTelemetryChecks.RunPlay | Exit 0; synthetic session and telemetry checks passed |
| PlayModeFlowChecks.Run | COMPLETE — real Play Mode flow passed |
| EditMode suite | 32/32 passed |
| Full PlayMode suite | 44 passed, 2 failed, 2 skipped (48 total) |
| Isolated SecondaryUIRedesignPlayModeTests retest | 2/4 passed, same two timeouts |
| Six-species asset import validation | All active profile frame references resolve to Authorial assets; Duck and Bird Point/PPU/pivot/alpha/dimensions verified |
| Windows x64 player build | Succeeded, zero build errors, 142,907,924 bytes |
| Standalone launch (1280×720) | Responsive after 15 seconds; zero logged exceptions. Unity emitted a ComputeBuffer disposal warning during shutdown. |

The two remaining UI regression timeouts were in `SecondaryUIRedesignPlayModeTests.ConstructionAndKingdomCompletion_PresentCalmCelebration_AndSafeRestartConfirmation` (5-second predicate timeout) and `Village_SettingsReturnToMenu_ReducedMotion_AndTrialHasNoPauseControls` (tutorial stalled at PassiveDemonstrations). The cause was not established. The full PlayMode suite also skipped two Windows Input System mouse-movement tests marked unstable by the package. All scientific and UI implementations remain as in the supplied local checkpoint; visual approval and independent scientific validation are pending.

### Captured results and performance

- Unity 6000.3.25f1, AMD Ryzen 3 3200G / Radeon Vega 8, 14,264 MB RAM. The completed stage spawned 23 animals: seven chickens, three birds, four sheep, three cows, three ducks, three deer.
- 1,000 deterministic CPU simulation steps at 1/60 s took 34.132 ms total, or 0.0341 ms/step (~0.20% of a 60 FPS CPU frame budget). This excludes rendering, encoding and disk I/O.
- The actual game observation confirmed birds on valid dry terrain inside and outside the perimeter, an individual crossing between the areas, aquatic duck confinement and an airborne ReducedMotion freeze preserving both sprite and position.
- Runtime camera captures at 1280×720 include daytime and nighttime complete and initial stages, two swimming-duck views, resting/flying/landing/night-rest songbird views. Each behavior AVI contains 48 runtime-rendered frames at 960×540, 10 FPS (4.8 s).
- The relative-scale sheet uses the existing imported sprite rects and PPU. The inspected approved resident has a 10×18 source canvas, a 6×15 serialized sprite rect at 100 PPU and local scale 1.54 (approved 1.75x multiplier). The preceding nominal 0.289 u estimate uses the full source canvas at 96 PPU. All 36 resident PNGs and metadata were preserved byte-for-byte.

### Known pending technical issues (deferred to final experimental consolidation)

The following technical findings were observed during validation and are intentionally recorded without omission; investigating whether they represent regressions is deferred to the final experimental consolidation stage:

1. **Two `SecondaryUIRedesignPlayModeTests` timeouts:**
   - `SecondaryUIRedesignPlayModeTests.ConstructionAndKingdomCompletion_PresentCalmCelebration_AndSafeRestartConfirmation` failed with a 5-second predicate timeout.
   - `SecondaryUIRedesignPlayModeTests.Village_SettingsReturnToMenu_ReducedMotion_AndTrialHasNoPauseControls` failed with a tutorial stall at `PassiveDemonstrations`.
   - Both failures reproduced in an isolated retest (`2/4` passed, `2/4` timed out) as well as in the full PlayMode suite (`44 passed, 2 failed, 2 skipped` out of `48`). Root cause is not yet established.
2. **Standalone `ComputeBuffer` release warning on shutdown:**
   - During standalone Windows x64 shutdown (`1280×720`, responsive after 15 seconds, zero logged exceptions), Unity emitted a `ComputeBuffer` disposal warning.
3. **Regression determination pending:**
   - Whether either the two `SecondaryUIRedesignPlayModeTests` timeouts or the shutdown `ComputeBuffer` warning represents a regression introduced during experimental stages remains to be investigated during final experimental consolidation.
4. **Legacy third-party animal source assets:**
   - Existing third-party source assets (`Assets/Art/Original/Animals/` and legacy `Assets/Art/Converted/Animals/{badger,boar,stag}*`) are intentionally preserved until the final provenance and dependency audit, even though all six active runtime profiles use authorial assets (`isAuthorialArt = true`).

### Validation artifacts & checkpoint summary

- Validation builds, screenshots, demonstration videos, performance logs, and NUnit XML reports are archived outside the Git working tree (excluded from version control).
- The final `KingdomValidation.Run` check passed `927` checks after removing temporary capture helpers, and tracked project/URP settings files were preserved cleanly.
- All scientific and UI implementations remain unchanged from their prior checkpoints; formal scientific and pedagogical validation remains pending.
