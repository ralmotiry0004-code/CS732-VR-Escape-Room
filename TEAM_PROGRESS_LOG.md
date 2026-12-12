# CS 732 Team Progress Log & Contribution Statement

**Project Title:** AI Escape Room: The Three Secrets  
**Team:** Enas Balkhair, Esraa Almehmadi, Rehab Almotiry  
**Engine & XR Target:** Unity 6.3 (`6000.3.26f1`), Built-in Render Pipeline, OpenXR, XR Interaction Toolkit `3.3.2`

## Dated Development Log
Development period: **15 November 2026 – 12 December 2026** (work passed in order: Enas → Esraa → Rehab).

- **15–24 Nov 2026 · Milestone 1 — Proposal & Environment Baseline (Enas Balkhair):** Designed 10 m x 10 m room layout, lighting, `FirstPersonController`, `DesktopRayInteractor`, `DesktopGrab`, `DoorInteraction`, `EscapeRoomProgress`, `PuzzleCompletionTrigger`, and initial `ChatPanel` / `RoomGuideClient` layout.
- **25 Nov – 2 Dec 2026 · Milestone 2 — Sequential Puzzles, Physical Clues & Scoring (Esraa Almehmadi):** Built `Puzzle1HiddenCode` (`472` + hinged Clue Box + Clue Card), `Puzzle2ColorSequence` (`Blue -> Red -> Green -> Yellow`), `Puzzle3LogicTerminal` (`[C] 42`), 3 grabbable/rotatable clue objects (`ClueObjectInteractable`), dual Desktop/VR buttons (`PuzzleInteractableButton`), above-door 3-lock bulbs, `EscapeRoomScoreManager`, runtime HUD + Victory/Restart panels, and Edit-Mode `Member2SceneAutoBuilder`.
- **3–9 Dec 2026 · Milestone 3 — AI Hint Assistant, OpenXR VR Fix & Final Integration (Esraa Almehmadi + Joint):**
  - Replaced unattached chat UI with `EscapeRoomAIHintAssistant.cs` (grounded live progress prompt, local Ollama `llama3.2:1b` at `http://localhost:11434/api/generate` with zero hardcoded keys and 4s timeout, deterministic step-aware offline fallback for all 3 stations + Quest APK, empty-input protection before `-25` deduction, and strict out-of-context refusal guard).
  - Built front-right wall World-Space `VR_AI_Kiosk_Root` (4 VR Quick-Ask buttons) and 3D `DoorOpenButton` beside the exit door so headset users play hands-free without a keyboard.
  - Resolved dual-camera fight and VR UI blocking via `VRHeadsetDualModeController.cs` (`AutoDetectXR` + `[F8]`), upgraded `EventSystem` to `XRUIInputModule`, removed duplicate `TrackedDeviceGraphicRaycaster` on `VR_Canvas`, configured Android `OpenXRLoader` alongside Standalone, and fixed narrow-aspect HUD banner overlap.
  - Executed static YAML/GUID/spatial checks (`305` GUIDs, `185` scene refs, `0` errors) and `19/19` automated Mono simulation test cases (`TC-01..12`, `AI-TC-01..05`, `VR-TC-01..02`).
- **10–12 Dec 2026 · Milestone 4 — Final Review, Final Edits & GitHub Publication (Rehab Almotiry):** Reviewed the full experience end to end and applied final edits (10 Dec); set up the team GitHub repository (structure, `.gitignore`, README with team roles) and invited collaborators (11 Dec); recorded and edited the demo video, ran the manual playtest and finalized the technical report (12 Dec).

## Contribution Statements
Esraa Almehmadi: I built the three puzzles, the scoring system, and the AI Hint Assistant with VR integration..

Rehab Almotiry: I reviewed the full project, made the final edits, and set up and managed the team GitHub repository.

Enas Balkhair: I designed the escape room environment, lighting, player movement, and the exit door.

<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/2c0470d2-8bc3-4f68-9e3d-bc25b41850ef" />
<img width="1920" height="1080" alt="image" src="https://github.com/user-attachments/assets/f3d58d8f-4739-4827-90df-90cadaf9d6f0" />
