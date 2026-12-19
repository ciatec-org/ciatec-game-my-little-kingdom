# Experimental Secondary Interface Redesign (UI-S01)

> **Status:** Experimental visual, accessibility, and preference-presentation implementation on branch `feature/secondary-ui-redesign` (derived from the approved GLP-01 Great Book of Projects checkpoint `2b2bd7c109a3608e8d188b6437cc74cea73e068e`). Pending Gabriel's manual review. Not yet merged into `develop` and not scientifically or clinically validated.

## 1. Objective and Scope

UI-S01 completes the experimental medieval pixel-art presentation across the game's secondary interfaces while strictly preserving the approved scientific methodology, telemetry v1.0 contract, stimulus bank, and core gameplay flow:

- **Settings interface (`SettingsView`)** accessible from both the Main Menu (connected to the existing text-based `"Configurações"` button, preserving the original main menu composition with no redundant upper-left gear) and the playable Village HUD (`VillageHUD.settingsButton`, enabled minimalist gear).
- **Unified confirmation dialog (`ActionConfirmationDialog`)** for destructive or session-ending actions: restarting a completed kingdom, returning to the main menu during an active session, and exiting the application.
- **Construction completion presentation** extending calm, accessible visual positive feedback (floating checkmark + reduced-motion compatibility) across all building completions, consistent with the approved First House reveal.
- **Kingdom completion presentation (`KingdomCompletionBanner` + `VillageWorld.RevealKingdomOverview`)** presenting a panoramic overview of the completed village with a restrained bottom royal banner (`"Reino Completo!"`) and zero numeric scores, reaction times, grades, or forced restarts.
- **Strict trial integrity:** no pause button, pause menu, or settings control was added to `TrialView` or `Trial.prefab`.

## 2. Architecture and Separation of Concerns

All preference, audio-routing, confirmation, and celebration logic is isolated at the presentation layer and uses `GameSession` and `GameApplication` as the single source of truth for session state:

| Component | Path | Responsibility |
| --- | --- | --- |
| `GamePreferences` | `Assets/Scripts/Core/GamePreferences.cs` | Persistent `PlayerPrefs` storage for Music volume/mute, SFX volume/mute, Fullscreen/Windowed mode, and Reduced Environmental Motion. Completely isolated from telemetry, scoring, progression, and difficulty. |
| `GameAudioRouter` | `Assets/Scripts/Core/GameAudioRouter.cs` | Minimal functional dual-channel `AudioSource` router (`MusicChannel`, `SfxChannel`) synchronized live with `GamePreferences.Changed`. |
| `SecondaryUIIconCatalog` | `Assets/Scripts/UI/SecondaryUIIconCatalog.cs` | ScriptableObject (`Assets/Data/SecondaryUIIconCatalog.asset`) holding reusable medieval pixel-art sprites, with dedicated named slots for future bespoke audio/display/crown sprites without code changes. |
| `SettingsView` | `Assets/Scripts/UI/SettingsView.cs` | Central medieval parchment modal (`Assets/Prefabs/UI/SettingsDialog.prefab`) with 5-step Music and SFX controls + visible mute states, two-state horizontal arrow Display Mode selector (`Tela cheia` ↔ `Janela`, without checkbox/checkmark framing), Reduced Environmental Motion toggle, contextual Return-to-Menu row (active session only), and red `X` close control. |
| `ActionConfirmationDialog` | `Assets/Scripts/UI/ActionConfirmationDialog.cs` | Unified confirmation modal (`Assets/Prefabs/UI/ActionConfirmationDialog.prefab`) placing red `X` Cancel strictly on the left and green checkmark Confirm on the right, always initializing safe keyboard focus on Cancel with held-key protection (`waitForConfirmRelease`) and `Escape` cancellation. |
| `KingdomCompletionBanner` | `Assets/Scripts/UI/KingdomCompletionBanner.cs` | Restrained bottom-center royal banner (`Assets/Prefabs/UI/KingdomCompletionBanner.prefab`) derived dynamically from `GameSession.Complete` (supporting arbitrary future building counts). |
| `SecondaryUIRedesignBuilder` | `Assets/Scripts/Editor/SecondaryUIRedesignBuilder.cs` | Idempotent Editor prefab and catalog builder wiring `Menu.prefab` and `GameUI.prefab` without touching `Trial.prefab`. |

### Reduced Environmental Motion Scope

When `GamePreferences.ReducedMotion` is enabled, **only nonessential decorative animations** are reduced or paused:

- `GalleryMotion` (chimney smoke, water glints, decorative motion clips when not in authoring preview).
- `VillagePrototype` ambient resident and animal patrols (frozen cleanly after initial frame placement).
- `TrialEnvironmentController` daytime cloud drift and occasional nighttime shooting stars (while preserving authoritative `GalleryLightingCycle` sky-phase synchronization and zero-catch-up freezing).
- `VillageWorld` construction reveal overshoot curves (calmer direct easing).

Scientific stimulus presentation, 3D geometry, mental-rotation tutorial demonstrations, and required interaction feedback are **never** altered.

## 3. Scientific, Telemetry, and Agile Compatibility

- **No Pause/Settings on Trial Screen:** `TrialView` and `Trial.prefab` remain completely unchanged; the existing return-to-village / return-to-trial flow and all focus-loss / 75s technical interruption safeguards are preserved.
- **Session-Exit Telemetry Handling:** Confirming "Voltar ao menu" from Village Settings or "Reiniciar o reino" on `FinalVillage` routes through `GameApplication.Restart()`, invoking `trials.CancelTrial()` and `TrialTelemetrySession.End(...)`, which interrupts any paused trial and atomically persists local JSON telemetry v1.0.
- **No Measurement Contamination:** Opening Settings, toggling preferences, canceling confirmations, or dismissing the Kingdom Completion Banner creates zero measured trials, awards zero points or streaks, and leaves the E4/E5 Shepard–Metzler stimulus bank untouched.
- **Agile / SGDD Status:** This redesign is an experimental presentation pass rather than a formal Agile issue closure or SGDD revision. Formal scientific, clinical, and pedagogical review remain required before merging into `develop`.

## 4. Known Limitations and Deferred Items

1. **Audio Clips Not Yet Authored:** Auditing the repository confirmed no `.wav`, `.mp3`, `.ogg`, or `.mixer` audio assets exist yet. `GameAudioRouter` provides real, independently controlled `MusicChannel` and `SfxChannel` `AudioSource` instances ready for future music and SFX clips without inventing unapproved audio assets.
2. **Bespoke Settings Icons Deferred Due to Image-Generation Quota (`HTTP 429`):** During asset production, the image-generation service returned `HTTP 429 RESOURCE_EXHAUSTED`. In strict compliance with project rules, no procedural or script-drawn placeholder art was substituted. Existing approved authorial medieval pixel-art sprites from the repository are reused cleanly, and `SecondaryUIIconCatalog.asset` exposes dedicated slots (`musicOnSprite`, `musicMutedSprite`, `sfxOnSprite`, `sfxMutedSprite`, `fullscreenSprite`, `windowedSprite`, `reducedMotionOnSprite`, `reducedMotionOffSprite`, `kingdomCelebrationEmblemSprite`) so bespoke pixel-art icons can be dropped in later with zero code changes.
3. **Physical Keyboard & Fullscreen Hardware Verification:** Automated PlayMode tests validate keyboard navigation via Unity Input System synthetic devices, and the standalone Windows x64 executable passed clean launch/shutdown verification (`PlayerLogErrors = 0`). Manual human testing on target Windows hardware remains required to verify live Fullscreen/Windowed monitor transitions, real audio playback once clips exist, and child usability.

## 5. Verification Summary

- `KingdomValidation.Run`: **PASS (927 checks)**
- NUnit `EditMode`: **32/32 passed**
- NUnit `PlayMode`: **45 total (43 passed, 0 failed, 2 preexisting skipped)**, including `SecondaryUIRedesignPlayModeTests` (**4/4 passed**)
- `VillageInteractionChecks.Run`: **COMPLETE — passed**
- `TrialTelemetryChecks.RunPlay`: **PASS — telemetry v1.0 and interruption safeguards preserved**
- `PlayModeFlowChecks.Run`: **COMPLETE — real Play Mode flow passed (including Kingdom Completion Banner and Restart Confirmation)**
- Multi-resolution visual inspection verified at `1024×768`, `1280×720`, and `1600×900`
- Windows x64 standalone build succeeded with `0` errors and passed clean launch smoke test (`PlayerLogErrors = 0`)
