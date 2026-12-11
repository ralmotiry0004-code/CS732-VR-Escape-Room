# Asset Credits & Attributions (CS 732 AI Escape Room)

All project assets are either built in Unity primitives/code or sourced from Unity Technologies' official packages/Starter Assets included in this project repository.

1. **Unity Technologies — XR Interaction Toolkit (`com.unity.xr.interaction.toolkit` v3.3.2) Starter Assets**
   - Components used: `XR Origin (XR Rig).prefab`, `XR Interaction Manager`, `XRI Default Input Actions`, `XRI Default XR UI Input Module.preset`, `TrackedDeviceGraphicRaycaster`, `XRSimpleInteractable`, `XRGrabInteractable`.
   - License: Unity Companion License (included via Unity Package Manager Samples).

2. **Unity Technologies — OpenXR Plugin & XR Plugin Management**
   - Components used: `OpenXRLoader`, `MetaQuestFeature`, `OculusTouchControllerProfile`.
   - License: Unity Companion License.

3. **Unity Technologies — TextMeshPro (`com.unity.ugui`)**
   - Components used: `LiberationSans SDF` font asset (`guid: 8f586378b4e144a9851e7b34d9b748ee`), `TMP_Text`, `TMP_InputField`.
   - License: Unity Companion License (SIL Open Font License for Liberation Sans).

4. **Built-in / Custom Project Scripts & Materials**
   - Scripts authored by Team Members 1–3 (`FirstPersonController.cs`, `DoorInteraction.cs`, `EscapeRoomProgress.cs`, `PuzzleCompletionTrigger.cs`, `DesktopGrab.cs`, `DesktopRayInteractor.cs`, `RoomGuideClient.cs`, `EscapeRoomMember2Manager.cs`, `EscapeRoomScoreManager.cs`, `Puzzle1HiddenCode.cs`, `Puzzle2ColorSequence.cs`, `Puzzle3LogicTerminal.cs`, `ClueObjectInteractable.cs`, `PuzzleInteractableButton.cs`, `EscapeRoomAIHintAssistant.cs`, `VRHeadsetDualModeController.cs`, `Editor/Member2SceneAutoBuilder.cs`).
   - 3D room architecture, puzzle terminals, pedestals, clue props, lock indicators, and AI Hint Kiosk constructed procedurally from Unity built-in primitive meshes and bundled audio/material assets (`Assets/Audio`, `Assets/Materials`).

5. **Local AI Runtime**
   - **Ollama (`llama3.2:1b`):** Open-weights local language model queried at `http://localhost:11434/api/generate` with zero embedded API keys, backed by a deterministic C# fallback generator.
