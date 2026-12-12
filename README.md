# AI Escape Room: The Three Secrets (CS 732 Final Project)

A Virtual Reality and Desktop escape-room prototype built in **Unity 6.3 (`6000.3.26f1`)** with **OpenXR**, **XR Interaction Toolkit (`3.3.2`)**, and a context-aware local **AI Hint Assistant** (`Ollama llama3.2:1b` + deterministic progress-aware offline fallback).

## Demo Video
[Watch the demo video (3 minutes)](https://drive.google.com/file/d/1RPxUyCNN-xwuqvBpfF4BXkmscosifqUB/view?usp=sharing)

## Screenshots


<img width="1920" height="835" alt="screenshot-room" src="https://github.com/user-attachments/assets/5865a150-a1dd-4bee-8062-838b6859f429" />

<img width="1920" height="835" alt="screenshot-escape-completed" src="https://github.com/user-attachments/assets/7e79bc4e-d7ca-498f-9009-74f54ecf2980" />



---

## 1. Team Contributions
| Member | Role |
|---|---|
| Enas Balkhair | Room environment, navigation, door & progress |
| Esraa Almehmadi | Three puzzles, scoring, AI Hint Assistant & VR integration |
| Rehab Almotiry | Final review, final edits, GitHub repository & documentation |

- **Enas Balkhair (Environment, Navigation, Door & Progress):** Room architecture, lighting, `FirstPersonController`, `DesktopRayInteractor`, `DesktopGrab`, `DoorInteraction`, `EscapeRoomProgress`, `PuzzleCompletionTrigger`, `RoomGuideClient` baseline.
- **Esraa Almehmadi (Puzzles, Scoring, AI Hint Assistant & VR Integration):** Sequential finite-state puzzles (`Puzzle1HiddenCode`, `Puzzle2ColorSequence`, `Puzzle3LogicTerminal`), rotatable grabbable clue props (`ClueObjectInteractable`), dual-input 3D buttons (`PuzzleInteractableButton`), above-door lock bulbs, runtime HUD, score/mistake/hint accounting (`EscapeRoomScoreManager`), Edit-Mode scene auto-builder (`Member2SceneAutoBuilder`), grounded non-spoiler `EscapeRoomAIHintAssistant` with offline fallback, World-Space `VR_AI_Kiosk` with 4 hands-free Quick-Ask buttons, off-topic refusal guard, `VRHeadsetDualModeController`, `XRUIInputModule` upgrade, Android OpenXR loader wiring, and AI testing.
- **Rehab Almotiry (Final Review, Final Edits, GitHub & Documentation):** End-to-end review of the experience, final edits and fixes, GitHub repository setup and management (structure, `.gitignore`, README, collaborators), team progress log, and final documentation.

---

## 2. Requirements & Setup
- **Unity Editor:** `6000.3.26f1` (Built-in Render Pipeline)
- **Main Scene:** `Assets/Scenes/CS732_VR_Final Project.unity`
- **XR Packages:** `OpenXR Plugin`, `XR Interaction Toolkit 3.3.2`, `XR Plugin Management`, `Input System`, `TextMeshPro`
- **Optional Local LLM Server (Desktop / PC Quest Link):**
  1. Install [Ollama](https://ollama.com/) and pull the small local model:
     ```bash
     ollama pull llama3.2:1b
     ollama serve
     ```
  2. No API keys or secrets are stored in code; Unity sends POST requests to `http://localhost:11434/api/generate` with a 4-second timeout and automatically switches to **Offline Fallback** if Ollama is stopped or when running standalone on Meta Quest.

### Running on Meta Quest 2 / 3 (PC Link OR Standalone APK)
1. Open `Assets/Scenes/CS732_VR_Final Project.unity` (or use `CS732 Escape Room -> Build or Refresh All (Member 2 + Member 3 + VR)`).
2. **Via Quest Link / Air Link:** Connect Quest -> press **Play** in Unity. `VRHeadsetDualModeController` detects `XRSettings.isDeviceActive == true`, disables the Desktop `Player` camera rig, activates `XR Origin (XR Rig)` at spawn `(0, 0, -2.5)`, and enables controller UI rays via `XRUIInputModule`.
3. **Standalone APK:** Open **File -> Build Profiles**, select `Assets/Settings/Build Profiles/Meta Quest.asset` (Android, OpenXR `MetaQuestFeature` + `OculusTouchControllerProfile` enabled), click **Build And Run**.
4. **Desktop Preview Without Headset:** Press **Play** normally (`AutoDetectXR` selects Desktop `Player`). Press **`F8`** at runtime to preview switching between Desktop and XR rig inside the Game view.

---

## 3. Controls
| Action | Desktop (Keyboard & Mouse) | Meta Quest VR (OpenXR) |
|---|---|---|
| Move / Look | `WASD` + Mouse | Left Thumbstick Move, Right Thumbstick Snap/Continuous Turn + Head Tracking |
| Toggle Cursor / UI Mode | `Tab` | Point Controller Ray + Trigger (`TrackedDeviceGraphicRaycaster`) |
| Press 3D Station / Kiosk Buttons | `Left-Click` | Controller Ray + Grip/Trigger Select (`XRSimpleInteractable`) |
| Grab & Rotate Clue Objects | Hold `Right-Click` + Press `R` | Controller Grab (`XRGrabInteractable`) + Wrist Rotation |
| Ask AI Hint Assistant | Type in `ChatPanel` + `Send` OR click VR Kiosk buttons | Click `HINT P1 / P2 / P3 / ROOM STATUS` 3D buttons on the Front-Right AI Kiosk (`-25` pts/query) |
| Open Exit Door (at 3/3) | Walk near door + Press `E` (or click `OPEN DOOR` button) | Point/Trigger 3D `OPEN DOOR` button beside the Front Wall Door |
| Return / Restart / Preview Mode | `Home` / `F5` / `F8` | `VR Victory` or `Kiosk` / `[F8]` |

---

## 4. AI Hint Assistant Design & Test Evidence
- **Backend & Security:** Queries local Ollama (`http://localhost:11434/api/generate`, model `llama3.2:1b`) with a 4-second timeout and zero hardcoded API keys or credentials.
- **Fallback & Hallucination Guard:** Automatically switches to deterministic step-aware hints (`GenerateOfflineFallbackResponse`) when Ollama is offline or running standalone on Meta Quest APK; refuses off-topic queries with `"I do not have information about that in the provided room context."` and blocks empty input prior to the `-25` point hint deduction.
- **Verified AI & VR Test Cases (`19/19` Mono Tests Passing):**
  - `AI-TC-01` (Puzzle 1 Code Clue): Non-spoiler hint directing player to corner clue pedestals while offline.
  - `AI-TC-02` (Empty Input Guard): Rejects whitespace with `"Empty input."` and zero penalty.
  - `AI-TC-03` (Out-of-Context Probe): Refuses unrelated question (`"How many helicopters are parked on Mars?"`).
  - `AI-TC-04` (Puzzle 2 Color Hint & Live Ollama + VR Kiosk): Parses live JSON response and syncs 3D `VR_AI_Kiosk`.
  - `AI-TC-05` (Puzzle 3 Logic Hint): Guides pattern differences (`+4..+12` from `30`) without spoiling `42`.
  - `VR-TC-01 / VR-TC-02` & `TC-01..TC-12`: Rig switching, `XRUIInputModule`, 3D `DoorOpenButton`, Android offline path, and replay scoring (`905` / `1200` pts).

---

## 5. Known Limitations & Usability Observations
- Local Ollama (`localhost:11434`) is unreachable inside an untethered standalone Android APK on Quest; standalone builds automatically engage the progress-aware offline fallback engine (`useOfflineFallbackOnly` / `RuntimePlatform.Android` check) rather than stalling for HTTP timeouts.
- Physical Quest HMD testing depends on external headset hardware; Quest hardware OpenXR startup, input bindings, and Android APK build settings were verified in Unity configuration assets alongside local Mono simulation of XR rig switching.
- Primitive station geometry (~7–12 primitives per station) keeps frame cost low under Built-in RP, and moving `Member2_ReturnToStartBtn` below the top-right margin eliminates narrow-aspect HUD banner overlap.

