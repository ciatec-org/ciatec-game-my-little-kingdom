# Experimental Redesign — First House as the Tutorial Reward

## 1. Purpose and Experimental Scope

This technical record documents the experimental progression update developed on branch `feature/first-house-progression` (derived from the E1–E6 stimulus redesign checkpoint `56376ba8f4be604ae287a73b0f7c0256b09e829a`).

**Core change:** Completing the introductory mental rotation tutorial now constructs the **first house** (`Casa do Castelo`, authored placement `g4-House`) as a calm narrative reward and transitions the player directly into the playable village, replacing the former mandatory Observatory introductory construction.

This is an experimental design change awaiting Gabriel's manual review and subsequent scientific/pedagogical validation. It does **not** alter `SGDD-1-Gabriel.md`, `ABD-1-Gabriel.md`, the E4–E5 stimulus bank, experimental conditions, reaction-time measurement, scoring rules, or the JSON telemetry v1.0 schema.

---

## 2. Implemented Introductory Flow

1. **Main menu (`GameScreen.Menu`):** Displays the approved completed village backdrop (including `Casa do Castelo`). No telemetry file is created on the menu.
2. **Start ("Novo jogo"):** Starts the gameplay clock and opens the telemetry session (`trials = []`), entering `GameScreen.Tutorial`. The village remains inactive and inaccessible throughout the tutorial.
3. **Narrative introduction:** Existing 4 illustrated cards + Stage 5 in-engine workshop entrance.
4. **Passive visual demonstrations:** Existing 6 alternating low-complexity `TRAIN` E4 cases (unlocks advance arrow after 1 complete `MATCH` + 1 complete `NON_MATCH`).
5. **Guided and independent practice:** Existing spotlight-guided compatible/incompatible exercises with mental comparison thought bubble + independent practice.
6. **First house construction reward (`GameScreen.BuildingComplete`):**
   - `GameApplication.CompleteTutorialAndConstructFirstHouse()` calls `Session.TryCompleteInitialTutorialHouse()` (idempotent).
   - Transitions into the village (`VillageWorld.PrepareFirstHouseReveal()` + `VillageWorld.RevealFirstHouse(...)`), smoothly panning toward `Casa do Castelo`, revealing the authored house with the existing calm spring-settle scale animation, displaying a minimalist floating green checkmark (reusing the approved pixel-art checkmark sprite, with no particles, flashing, text, or modal dialog), and smoothly returning camera focus to the village overview.
7. **First access to the village (`GameScreen.Village`):**
   - Full village exploration controls (mouse drag/scroll, WASD + arrow keys, HUD zoom/recenter) are enabled.
   - All prerequisite-free functional buildings (**Observatório**, **Museu**, **Ferraria**, **Ponte**) are selectable in any order; **Moinho** remains locked until **Ponte** is built.
   - **Observatório** remains a normal playable construction whose interior opens after completion.
8. **Regular measured trials (`GameScreen.Trial`):** Preserves the exact 50-trial gameplay structure (5 buildings × 10 trials × 5 `MATCH` / 5 `NON_MATCH`) and allows voluntary pause/return to the village (`TrialController.CanPauseToVillage`) once `Session.VillageUnlocked` is true.

---

## 3. Architecture and Residential Expansion Compatibility

| Component | Change | Responsibility |
| --- | --- | --- |
| `Assets/Scripts/GameCore/GameSession.cs` | Added `InitialTutorialHouseBuilt`, `VillageUnlocked`, and idempotent `TryCompleteInitialTutorialHouse()` | Separates the initial tutorial house cleanly from `built[]` (the 5 measured functional buildings), `CompletedBuildings`, `Streak`, `TotalPoints`, and future residential counters/slots. |
| `Assets/Scripts/Core/GameApplication.cs` | Wired tutorial completion to `CompleteTutorialAndConstructFirstHouse()` and `ShowFirstHouseConstruction()` | Orchestrates idempotent first-house construction and smooth transition to `GameScreen.BuildingComplete` → `GameScreen.Village`; `Restart()` resets all state cleanly via a fresh `GameSession`. |
| `Assets/Scripts/Trials/TrialController.cs` | Updated `CanPauseToVillage` to gate on `session.VillageUnlocked` | Unlocks voluntary village return once the first house (or any building) is built, while keeping direct pre-unlock unit-test guards intact. |
| `Assets/Scripts/Village/VillageWorld.cs` | Bound authored placement `g4-House` (`InitialTutorialHouseArt`), controlled gameplay vs. menu-backdrop visibility, and added `PrepareFirstHouseReveal()` / `RevealFirstHouse(...)` | Hides `Casa do Castelo` in gameplay village before tutorial completion without altering `VillageAuthoring.unity`, preserves it on the main menu backdrop, and plays the calm camera-focus construction reveal without orphan night lights (`Luz — House_Base` is a child of `Casa do Castelo`). |

**Future residential compatibility:** `InitialTutorialHouseBuilt` is stored as a dedicated flag rather than inside `BuildingRules[]` or a measured-trial list. Future residential construction slots, population-driven unlocks, and decorative items can be modeled alongside it without duplicating or colliding with the initial narrative house. No residential limits, economy mechanics, free decoration placement, village editor, or backlog expansion buildings (Laboratory, Farm, Market, Amusement Park) were implemented.

---

## 4. Scientific and Telemetry Safeguards

- **Zero added measured trials:** The first house is strictly a narrative reward; gameplay remains exactly 50 measured trials (5 buildings × 10 trials, 25 `MATCH` / 25 `NON_MATCH`).
- **Zero tutorial/house contamination:** Tutorial demonstrations, guided/independent practice, and first-house construction record `0` trials in telemetry and award `0` points and `0` streak increments.
- **Unchanged scientific pipeline:** E4–E5 stimulus bank (`e4-bank-1.0.0`, 212 `TRAIN` / 54 `HELDOUT_ASSESSMENT`), deterministic selection, `HELDOUT_ASSESSMENT` isolation, reaction-time measurement (`Time.realtimeSinceStartupAsDouble`), focus-loss/75 s timeout interruption handling, scoring (`100` base + provisional streak multipliers), and atomic JSON telemetry v1.0 remain untouched.
- **Idempotency:** Repeated invocations of `TryCompleteInitialTutorialHouse()` return `false` with zero side effects and never duplicate the house, points, or building counts.

---

## 5. Open Design Decision (Population Indicator)

- **Current behavior preserved:** The HUD population indicator continues using the approved provisional conversion (`100` score points = `1` inhabitant, rounded down), displaying **`0`** immediately after constructing the first house because no synthetic trial points are awarded.
- **Decision required from Gabriel:** Confirm whether the population indicator should remain at `0` after the first house (preserving strict coupling to measured score until residential mechanics exist) or later incorporate a separate non-scored baseline value (e.g., `+1` inhabitant linked to the initial house) without altering `TotalPoints`, scoring, or telemetry.

---

## 6. Validation Summary

- **`KingdomValidation.Run`:** PASS (`922` semantic checks, `102,798` serialized reference/script assertions).
- **`TrialTelemetryChecks.RunStorage`:** PASS (`10/10` storage/atomic-persistence checks).
- **`TrialTelemetryChecks.RunPlay`:** PASS (verified `0` trials after tutorial + first house, active RT, pause/resume, restart, focus loss, and 75 s timeout).
- **`VillageInteractionChecks.Run`:** PASS (camera drag, WASD + arrow keys, scroll zoom, dialog focus/lock, clock sync, provisional population conversion).
- **`PlayModeFlowChecks.Run`:** PASS (full Menu → Narrative → Tutorial → First House Reveal → Unlocked Village → non-Observatory building selected first [`Museu`] → all 5 buildings / 50 trials → Observatory interior → `FinalVillage` → `REINICIAR` → second run).
- **NUnit `EditMode`:** `32/32` PASSED (including `InitialTutorialHouseCompletesIdempotentlyWithoutAffectingMeasuredProgress`).
- **NUnit `PlayMode`:** `37/37` runnable PASSED, `0` failed (`2` unrelated legacy InputSystem Windows remote-desktop tests ignored by Unity package). Includes new `FirstHouseProgressionPlayModeTests` (`2/2` PASSED).
- **Standalone Windows x64 Build & Smoke Test:** Succeeded (`0` errors, `128.84 MB`), launched cleanly with `0` errors in `Player.log`.

### Remaining Limitations

- Automated tests confirm functional flow, idempotency, telemetry integrity, and visual framing, but do **not** replace Gabriel's manual end-to-end inspection of the standalone executable (pacing of the camera focus, subjective feel of the transition, and population-baseline decision).
- Empirical pedagogical and scientific validation with child participants remains outside the scope of this implementation checkpoint.
