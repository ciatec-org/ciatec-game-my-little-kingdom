# GLP-01 — Great Book of Projects (Experimental Technical Record)

## 1. Context and Experimental Status

This record documents the experimental implementation of the **Great Book of Projects (Grande Livro de Projetos)** on branch `feature/great-book-of-projects`, derived from the approved first-house checkpoint `8ed1a84feb547750ab6c3c89eb26f5a76088eb2d` (`feature/first-house-progression`).

This implementation is an **experimental visual and navigation stage** awaiting Gabriel's manual approval and subsequent formal pedagogical/scientific review. It does **not** alter `SGDD-1-Gabriel.md`, `ABD-1-Gabriel.md`, the E4–E5 stimulus bank, experimental conditions, scoring/population rules, reaction-time measurement, or the JSON telemetry v1.0 schema.

---

## 2. Artistic Direction and Original Architectural Illustrations

The interface is composed as an **open medieval royal architect's illuminated manuscript** floating over a gently dimmed view of the playable village:

- **Open Book Spread (`Assets/Art/Converted/UI/GreatBook/GreatBookSpread.png`):** Original flat top-down open leather-bound manuscript with brass corner clasps, stitched central spine, subtle crimson bookmark ribbon, and uncluttered warm cream parchment pages (`Point` filter, uncompressed RGBA).
- **Six Original Authorial Architectural Illustrations** (`Assets/Art/Converted/UI/GreatBook/BookIllust_<Building>_{Color,Ink,Silhouette}.png`):
  - **Primeira Casa** (`Casa`), **Observatório** (`Observatorio`), **Museu** (`Museu`), **Ferraria** (`Ferraria`), **Ponte** (`Ponte`), and **Moinho** (`Moinho`).
  - Each illustration was authored anew in a unified dark-sepia hand-inked and muted watercolor medieval manuscript style directly grounded in its corresponding village building asset (preserving roof geometry, materials, towers, dome/telescope, turret/pennant, glowing hearth/anvil, stone arch/pillars, and windmill sails), without reusing village sprites or applying procedural filters to village sprites.
  - Each building includes three pixel-aligned reusable sprite assets (`512×512`, transparent RGBA, `Bilinear` filtering, mipmaps disabled):
    1. `_Color.png` — full medieval watercolor manuscript illustration (`COMPLETED`).
    2. `_Ink.png` — exact 1:1 registered sepia pen-and-ink linework on transparent background (`IN_PROGRESS`).
    3. `_Silhouette.png` — solid black architectural silhouette derived directly from the book illustration (`AVAILABLE` and `LOCKED`).

### Progressive Coloring Feasibility Investigation (`IN_PROGRESS`)

Because `_Ink.png` and `_Color.png` share exact 1:1 registration on transparent parchment, layering `_Color.png` over `_Ink.png` with a uniform alpha wash proportional to session progress (`0` at `0/5`, scaling smoothly from `0.18` to `0.80` for `1/5..4/5`) proved visually clean, legible at every intermediate state, and zero-shader in Unity UI.

Crucially, using a **uniform watercolor wash** (rather than a bottom-up or region-by-region reveal) reflects abstract session progress (`pieces / requiredPieces`) **without implying that specific architectural components** (such as walls or roofs) were built in a particular order. It is always paired with a shape-redundant visual progress bar of 5 wooden-framed golden orbs (`TrialProgressEmpty` / `TrialProgressFilled`) so progress remains clear without relying on color alone.

---

## 3. Architecture and Single Source of Truth

| Component | Path | Responsibility |
| --- | --- | --- |
| `GreatBookIllustrationCatalog` | `Assets/Scripts/UI/GreatBookIllustrationCatalog.cs` + `Assets/Data/GreatBookIllustrationCatalog.asset` | Presentation-only ScriptableObject mapping the initial tutorial house and arbitrary `BuildingDefinition` entries to their authorial manuscript sprites and shared book UI chrome. |
| `GreatBookProjectModel` / `GreatBookProjectEntry` | `Assets/Scripts/UI/GreatBookProjectState.cs` | Stateless read-only projection reading strictly from `GameSession` and `KingdomDefinition` (no parallel state machine). Evaluates `Locked`, `Available`, `InProgress`, and `Completed`, plus `CanStart`, `CanResume`, and `CanOpenObservatory`. Supports arbitrary future building counts without hardcoding. |
| `GreatBookCatalogItemView` | `Assets/Scripts/UI/GreatBookCatalogItemView.cs` + `Assets/Prefabs/UI/GreatBookCatalogItem.prefab` | Reusable Left Page catalog slot displaying state-appropriate illustrations, selection highlight, high-contrast keyboard focus, corner checkmark/padlock, and compact 5-orb progress strip. |
| `GreatBookView` | `Assets/Scripts/UI/GreatBookView.cs` + `Assets/Prefabs/UI/GreatBookOfProjects.prefab` | Reusable two-page book modal (Left Page 2×3 catalog with conditional pagination for >6 projects; Right Page dominant illustration, simple Portuguese name, visual progress orbs, state-aware visual prerequisite strip, contextual action button, and top-right parchment-and-wood red `X` close button). |
| `VillageHUD` & `GameApplication` | `Assets/Scripts/UI/VillageHUD.cs`, `Assets/Scripts/Core/GameApplication.cs`, `Assets/Prefabs/UI/GameUI.prefab` | Enables `greatBookButton` on playable village screens (`Village` and `FinalVillage`), blocks `Village.cameraDrag` while open, and delegates Start (`SelectBuilding` → existing `VillageConstructionDialog`), Resume (`trials.Resume()`), and Observatory entry to authoritative `GameApplication` flows. |
| `GreatBookOfProjectsBuilder` | `Assets/Scripts/Editor/GreatBookOfProjectsBuilder.cs` | Reproducible Editor utility configuring sprite import metadata, populating the catalog asset, building the reusable prefabs on UI Layer 5, and wiring `VillageHUD.greatBookView` inside `GameUI.prefab`. |

### Visual States Implemented

- **`AVAILABLE`:** Black architectural silhouette, subtle parchment frame, and green checkmark start button that closes the book and opens the existing `VillageConstructionDialog` confirmation flow (disabled while another construction is paused to prevent concurrent constructions).
- **`LOCKED`:** Black architectural silhouette, recognizable padlock, and visual dependency strip (`[Prerequisite in its ACTUAL state: silhouette/ink/color] -> [Arrow] -> [Target silhouette]`). No start button is displayed.
- **`IN_PROGRESS`:** Unfinished sepia-ink illustration with uniform progressive watercolor wash, 5 visual progress orbs derived from `session.Pieces(i)`, and green resume button invoking `trials.Resume()`.
- **`COMPLETED`:** Full-color medieval architectural illustration with a discrete green checkmark. No prominent action buttons are shown, except for the completed **Observatório**, which preserves its legitimate interaction to open `GameScreen.Observatory`. The **Primeira Casa** appears as `COMPLETED` (with `0` measured units and no action button) once constructed through the tutorial.

---

## 4. Accessibility and Scientific Safeguards

- **Reading-independent UDL design:** All states, dependencies, and actions communicate via architectural silhouettes, ink vs. color illustrations, padlocks, directional arrows, golden orbs, and checkmarks without descriptive paragraphs or mandatory reading.
- **Full mouse & keyboard navigation:** Built on `AccessibleButton` and `UIKeyboardNavigator` (New Input System). Arrows / WASD traverse the 2×3 catalog and right-page controls with visible high-contrast golden focus; `Enter` / `Space` confirms; `Escape` closes the book. `Village.cameraDrag.InputBlocked` prevents camera pan/zoom interference while open and restores clean village controls upon closing. Golden arrow and hand cursors are preserved via `VillageCursorController`.
- **Zero scientific/telemetry contamination:** Opening, browsing, paginating, and closing the book creates `0` measured trials, `0` responses, `0` points, `0` inhabitants, and never duplicates telemetry sessions or alters reaction-time measurement, scoring, interruptions, or `HELDOUT_ASSESSMENT` isolation.

---

## 5. Validation Summary

- **`KingdomValidation.Run`:** PASS (`924` semantic checks, `111,492` serialized reference/script assertions).
- **NUnit `EditMode`:** `32/32` PASSED.
- **NUnit `PlayMode`:** `39/39` runnable PASSED (`0` failed; `2` unrelated InputSystem Windows remote-desktop tests ignored by package), including `GreatBookOfProjectsPlayModeTests` (`2/2` PASSED: 8-building future extensibility, single source of truth, all 4 states, synthetic keyboard navigation + `Escape`, zero telemetry contamination, Start via existing confirmation dialog, In-Progress + Resume, state-aware Locked prerequisite, Completed catalog, and Observatory entry).
- **`VillageInteractionChecks.Run`:** PASS.
- **`TrialTelemetryChecks.RunPlay`:** PASS.
- **Multi-resolution readability verified visually:** `1024×768` (4:3), `1280×720` (16:9), and `1600×900` (16:9), with zero clipping or HUD overlap.
- **Windows x64 Standalone Build & Smoke Test:** Succeeded (`0` errors, `136.01 MB`), `LaunchedCleanly=True`, `PlayerLogErrors=0`.

### Experimental Decisions vs. Approved Requirements & Known Limitations

- **Experimental decisions awaiting Gabriel's visual/design review:** Two-page manuscript composition, original hand-inked architectural style, uniform progressive watercolor wash for `IN_PROGRESS`, golden-arrow Observatory action icon inside the book, and top-right parchment-and-wood red `X` close button.
- **Intentionally deferred (not implemented):** Settings screen (`settingsButton` remains disabled), official backlog expansion buildings (Laboratory, Farm, Market, Amusement Park), new residential construction mechanics, optional audio narration/text-to-speech assistance (compatible with future accessibility backlog), and final SGDD/ABD consolidation.
- **Manual validation pending:** Automated checks confirm functional, accessibility, and telemetry integrity, but do not replace Gabriel's manual review of the Windows executable or future empirical evaluation with child participants.
