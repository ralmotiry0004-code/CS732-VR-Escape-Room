using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Central Member 2 coordinator attached to EscapeRoom_Manager.
/// Spawns/binds the three sequential puzzle stations, grabbable clue props, above-door lock bulbs,
/// runtime HUD, scoring system, victory panel, and restart/return flow without altering ChatPanel.
/// </summary>
public class EscapeRoomMember2Manager : MonoBehaviour
{
    [Header("Member 1 Scene References")]
    public PuzzleCompletionTrigger puzzle1Trigger;
    public PuzzleCompletionTrigger puzzle2Trigger;
    public PuzzleCompletionTrigger puzzle3Trigger;
    public EscapeRoomProgress roomProgress;
    public DoorInteraction exitDoor;
    public Transform playerTransform;

    [Header("Canvases & Start UI")]
    public Canvas mainOverlayCanvas;
    public Canvas vrWorldCanvas;
    public GameObject infoPanelObject;
    public GameObject instructionPanelObject;
    public Button startEscapeButton;

    [Header("Shared Assets (Optional - Auto-resolved if unset)")]
    public TMP_FontAsset sharedTmpFont;
    public AudioClip successClip;
    public AudioClip clickClip;
    public Material templateMaterial;

    public EscapeRoomScoreManager ScoreManager { get; private set; }
    public EscapeRoomAIHintAssistant HintAssistant { get; private set; }
    public VRHeadsetDualModeController DualModeController { get; private set; }
    public Puzzle1HiddenCode Station1 { get; private set; }
    public Puzzle2ColorSequence Station2 { get; private set; }
    public Puzzle3LogicTerminal Station3 { get; private set; }

    public Transform ActiveRigRoot { get; set; }
    public bool MissionStarted { get; private set; }
    public GameObject VictoryPanelObject => victoryPanelObject;

    private readonly Renderer[] doorLockBulbs = new Renderer[3];
    private TMP_Text doorHeaderText;
    private PuzzleInteractableButton doorOpenButton;
    private ClueObjectInteractable[] clueProps = new ClueObjectInteractable[0];

    private AudioSource sharedAudioSource;
    private GameObject hudStatsRoot;
    private GameObject crosshairObject;
    private TMP_Text hudStatsText;
    private TMP_Text hudObjectiveText;
    private TMP_Text hudToastText;
    private float toastTimer = 0f;
    private GameObject victoryPanelObject;
    private TMP_Text victorySummaryText;
    private GameObject vrVictoryPanelObject;
    private TMP_Text vrVictorySummaryText;

    private TMP_Text vrKioskHeaderText;
    private TMP_Text vrKioskStatsText;
    private TMP_Text vrKioskQuestionText;
    private TMP_Text vrKioskAnswerText;
    private TMP_Text vrKioskStatusText;

    private Vector3 playerStartPos = new Vector3(0f, 0.1f, -2.5f);
    private Quaternion playerStartRot = Quaternion.identity;
    private bool playerStartCaptured = false;

    private static readonly Color LockedBulbColor = new Color(0.88f, 0.16f, 0.16f, 1f);
    private static readonly Color UnlockedBulbColor = new Color(0.16f, 0.90f, 0.32f, 1f);

    private void Awake()
    {
        ResolveSceneReferences();
        EnsureScoreAndAudio();
        BuildEnvironmentIfNeeded();
        BindPuzzleEvents();
    }

    private void Start()
    {
        Transform rig = ActiveRigRoot != null ? ActiveRigRoot : playerTransform;
        if (rig != null && !playerStartCaptured)
        {
            playerStartPos = rig.position;
            playerStartRot = rig.rotation;
            playerStartCaptured = true;
        }

        BuildRuntimeHUD();
        if (DualModeController != null)
            SetCrosshairVisible(!DualModeController.IsVRModeActive);
        PrepareStartFlow();
        RefreshAllDisplays();
    }

    private void Update()
    {
        if (!MissionStarted)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                StartMission();
            }
            else if (playerTransform != null)
            {
                Vector3 delta = playerTransform.position - playerStartPos;
                float planarDist = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
                if (planarDist > 0.65f)
                    StartMission();
            }
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f && hudToastText != null)
                hudToastText.text = "";
        }

        if (Input.GetKeyDown(KeyCode.F5))
        {
            RestartMission();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Home))
        {
            ReturnToStart();
            return;
        }

        CheckEscapeVictory();
    }

    /// <summary>
    /// Resolves Member 1 scene objects safely when fields are unassigned.
    /// </summary>
    public void ResolveSceneReferences()
    {
        if (puzzle1Trigger == null)
            puzzle1Trigger = FindComponentByPath<PuzzleCompletionTrigger>("EscapeRoom_Manager/Puzzle1_HiddenCode");
        if (puzzle2Trigger == null)
            puzzle2Trigger = FindComponentByPath<PuzzleCompletionTrigger>("EscapeRoom_Manager/Puzzle2_ColorSequence");
        if (puzzle3Trigger == null)
            puzzle3Trigger = FindComponentByPath<PuzzleCompletionTrigger>("EscapeRoom_Manager/Puzzle3_LogicTerminal");
        if (roomProgress == null)
            roomProgress = FindComponentByPath<EscapeRoomProgress>("EscapeRoom_Manager/Progress_System");
        if (exitDoor == null)
            exitDoor = FindComponentByPath<DoorInteraction>("DoorPivot");
        if (playerTransform == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) playerTransform = p.transform;
        }
        if (mainOverlayCanvas == null)
            mainOverlayCanvas = FindComponentByPath<Canvas>("Canvas");
        if (vrWorldCanvas == null)
            vrWorldCanvas = FindComponentByPath<Canvas>("VR_Canvas");
        if (infoPanelObject == null)
            infoPanelObject = GameObject.Find("Canvas/InfoPanel");
        if (instructionPanelObject == null)
            instructionPanelObject = GameObject.Find("VR_Canvas/InstructionPanel");
        if (startEscapeButton == null)
            startEscapeButton = FindComponentByPath<Button>("VR_Canvas/InstructionPanel/Start Escape Room");
    }

    /// <summary>
    /// Idempotent builder called in Edit Mode (by Member2SceneAutoBuilder) and at runtime if needed.
    /// </summary>
    public void BuildEnvironmentIfNeeded()
    {
        ResolveSceneReferences();
        EnsureScoreAndAudio();
        DisableStrayColliderOnPuzzle1Root();

        Transform p1Parent = puzzle1Trigger != null ? puzzle1Trigger.transform : transform;
        Transform p2Parent = puzzle2Trigger != null ? puzzle2Trigger.transform : transform;
        Transform p3Parent = puzzle3Trigger != null ? puzzle3Trigger.transform : transform;
        Transform exitSys = transform.Find("ExitDoor_System");
        if (exitSys == null)
        {
            GameObject go = new GameObject("ExitDoor_System");
            go.transform.SetParent(transform, false);
            exitSys = go.transform;
        }

        Transform aiSys = transform.Find("AI_Hint_System");
        if (aiSys == null)
        {
            GameObject go = new GameObject("AI_Hint_System");
            go.transform.SetParent(transform, false);
            aiSys = go.transform;
        }

        bool needsStationBuild =
            p1Parent.Find("Station1_Root") == null ||
            p2Parent.Find("Station2_Root") == null ||
            p3Parent.Find("Station3_Root") == null ||
            exitSys.Find("DoorLockIndicators") == null;

        if (needsStationBuild)
        {
            BuildDoorLockIndicators(exitSys);
            BuildStation1AndClues(p1Parent);
            BuildStation2(p2Parent);
            BuildStation3(p3Parent);
        }

        if (aiSys.Find("VR_AI_Kiosk_Root") == null)
        {
            BuildVRAIKiosk(aiSys);
        }

        EnsureAIAndVRControllers();
        BindBuiltStructure(p1Parent, p2Parent, p3Parent, exitSys, aiSys);
    }

    /// <summary>
    /// Rebuilds all Member 2 & Member 3 3D stations cleanly in Edit Mode.
    /// </summary>
    public void ForceRebuildEnvironment()
    {
        ResolveSceneReferences();
        Transform p1Parent = puzzle1Trigger != null ? puzzle1Trigger.transform : transform;
        Transform p2Parent = puzzle2Trigger != null ? puzzle2Trigger.transform : transform;
        Transform p3Parent = puzzle3Trigger != null ? puzzle3Trigger.transform : transform;
        Transform exitSys = transform.Find("ExitDoor_System");
        Transform aiSys = transform.Find("AI_Hint_System");

        DestroyChildIfPresent(exitSys, "DoorLockIndicators");
        DestroyChildIfPresent(p1Parent, "Station1_Root");
        DestroyChildIfPresent(p1Parent, "ClueBox_Root");
        DestroyChildIfPresent(p1Parent, "Pedestal_Clue1");
        DestroyChildIfPresent(p1Parent, "Pedestal_Clue2");
        DestroyChildIfPresent(p1Parent, "Pedestal_Clue3");
        DestroyChildIfPresent(p1Parent, "ClueCrate_Digit1");
        DestroyChildIfPresent(p1Parent, "ClueCylinder_Digit2");
        DestroyChildIfPresent(p1Parent, "ClueTablet_Digit3");
        DestroyChildIfPresent(p2Parent, "Station2_Root");
        DestroyChildIfPresent(p3Parent, "Station3_Root");
        DestroyChildIfPresent(aiSys, "VR_AI_Kiosk_Root");

        BuildEnvironmentIfNeeded();
    }

    public void StartMission()
    {
        if (MissionStarted) return;
        MissionStarted = true;

        if (infoPanelObject != null) infoPanelObject.SetActive(false);
        if (instructionPanelObject != null) instructionPanelObject.SetActive(false);

        if (ScoreManager != null)
            ScoreManager.StartTimer();

        ShowToast("Mission started! Inspect the 3 clue pedestals to find the code.");
        RefreshAllDisplays();
    }

    public void RestartMission()
    {
        if (Station1 != null) Station1.ResetPuzzle();
        if (Station2 != null) Station2.ResetPuzzle();
        if (Station3 != null) Station3.ResetPuzzle();

        if (puzzle1Trigger != null) puzzle1Trigger.ResetTrigger();
        if (puzzle2Trigger != null) puzzle2Trigger.ResetTrigger();
        if (puzzle3Trigger != null) puzzle3Trigger.ResetTrigger();

        if (exitDoor != null) exitDoor.ResetDoor();
        if (roomProgress != null) roomProgress.UpdateProgress();

        if (clueProps != null)
        {
            for (int i = 0; i < clueProps.Length; i++)
            {
                if (clueProps[i] != null)
                    clueProps[i].ResetToPedestal();
            }
        }

        if (ScoreManager != null)
        {
            ScoreManager.ResetStats();
            ScoreManager.StartTimer();
        }

        TeleportPlayerToStart();
        MissionStarted = true;

        if (infoPanelObject != null) infoPanelObject.SetActive(false);
        if (instructionPanelObject != null) instructionPanelObject.SetActive(false);
        if (victoryPanelObject != null) victoryPanelObject.SetActive(false);
        if (vrVictoryPanelObject != null) vrVictoryPanelObject.SetActive(false);

        SetDesktopCursor(false);
        ShowToast("Mission restarted. All 3 puzzles and score reset.");
        RefreshAllDisplays();
    }

    public void ReturnToStart()
    {
        if (Station1 != null) Station1.ResetPuzzle();
        if (Station2 != null) Station2.ResetPuzzle();
        if (Station3 != null) Station3.ResetPuzzle();

        if (puzzle1Trigger != null) puzzle1Trigger.ResetTrigger();
        if (puzzle2Trigger != null) puzzle2Trigger.ResetTrigger();
        if (puzzle3Trigger != null) puzzle3Trigger.ResetTrigger();

        if (exitDoor != null) exitDoor.ResetDoor();
        if (roomProgress != null) roomProgress.UpdateProgress();

        if (clueProps != null)
        {
            for (int i = 0; i < clueProps.Length; i++)
            {
                if (clueProps[i] != null)
                    clueProps[i].ResetToPedestal();
            }
        }

        if (ScoreManager != null)
            ScoreManager.ResetStats();

        TeleportPlayerToStart();
        MissionStarted = false;

        if (victoryPanelObject != null) victoryPanelObject.SetActive(false);
        if (vrVictoryPanelObject != null) vrVictoryPanelObject.SetActive(false);
        if (infoPanelObject != null) infoPanelObject.SetActive(true);
        if (instructionPanelObject != null) instructionPanelObject.SetActive(true);

        SetDesktopCursor(true);
        RefreshAllDisplays();
    }

    public void CheckEscapeVictory()
    {
        if (ScoreManager == null || ScoreManager.HasEscaped || exitDoor == null)
            return;

        if (exitDoor.completedPuzzles < exitDoor.totalPuzzles)
            return;

        bool walkedThroughExit = playerTransform != null && playerTransform.position.z <= -4.15f;
        if (exitDoor.IsOpen || walkedThroughExit)
        {
            OnEscapeSucceeded();
        }
    }

    public void OnEscapeSucceeded()
    {
        if (ScoreManager == null || ScoreManager.HasEscaped)
            return;

        ScoreManager.CompleteEscape();
        if (sharedAudioSource != null && successClip != null)
            sharedAudioSource.PlayOneShot(successClip);

        string summary =
            "ESCAPE COMPLETED!\n\n" +
            "Completion Time: " + EscapeRoomScoreManager.FormatTime(ScoreManager.ElapsedTime) + "\n" +
            "Puzzles Solved: " + ScoreManager.PuzzlesSolved + " / 3  (+" + ScoreManager.BasePuzzlePoints + ")\n" +
            "Speed Bonus: +" + ScoreManager.SpeedBonus + "\n" +
            "Mistakes: " + ScoreManager.Mistakes + "  (-" + (ScoreManager.Mistakes * ScoreManager.mistakePenalty) + ")\n" +
            "AI Hints Used: " + ScoreManager.HintsUsed + "  (-" + (ScoreManager.HintsUsed * ScoreManager.hintPenalty) + ")\n" +
            "FINAL SCORE: " + ScoreManager.CurrentScore + " pts";

        if (victorySummaryText != null) victorySummaryText.text = summary;
        if (victoryPanelObject != null) victoryPanelObject.SetActive(true);

        if (vrVictorySummaryText != null) vrVictorySummaryText.text = summary;
        if (vrVictoryPanelObject != null) vrVictoryPanelObject.SetActive(true);

        SetDesktopCursor(true);
        RefreshAllDisplays();
    }

    public void RefreshAllDisplays()
    {
        int solved = 0;
        if (Station1 != null && Station1.IsSolved) solved++;
        if (Station2 != null && Station2.IsSolved) solved++;
        if (Station3 != null && Station3.IsSolved) solved++;

        if (doorLockBulbs[0] != null && doorLockBulbs[0].material != null)
            doorLockBulbs[0].material.color = (Station1 != null && Station1.IsSolved) ? UnlockedBulbColor : LockedBulbColor;
        if (doorLockBulbs[1] != null && doorLockBulbs[1].material != null)
            doorLockBulbs[1].material.color = (Station2 != null && Station2.IsSolved) ? UnlockedBulbColor : LockedBulbColor;
        if (doorLockBulbs[2] != null && doorLockBulbs[2].material != null)
            doorLockBulbs[2].material.color = (Station3 != null && Station3.IsSolved) ? UnlockedBulbColor : LockedBulbColor;

        if (doorHeaderText != null)
        {
            doorHeaderText.text = solved >= 3
                ? "ALL LOCKS RELEASED (3/3)\nPress [E] or VR Door Button"
                : "EXIT LOCKS: " + solved + "/3\nSolve all 3 stations in order";
        }

        if (doorOpenButton != null)
        {
            doorOpenButton.SetBaseColor(solved >= 3
                ? new Color(0.16f, 0.68f, 0.32f, 1f)
                : new Color(0.35f, 0.20f, 0.20f, 1f));
        }

        if (vrKioskHeaderText != null)
        {
            string modeLabel = (DualModeController != null && DualModeController.IsVRModeActive) ? "VR HEADSET" : "DESKTOP MODE";
            vrKioskHeaderText.text = "AI HINT KIOSK  |  " + modeLabel + "  [F8 Switch]";
        }

        if (vrKioskStatsText != null && ScoreManager != null)
        {
            vrKioskStatsText.text =
                "Solved: " + solved + "/3  |  Time: " + EscapeRoomScoreManager.FormatTime(ScoreManager.ElapsedTime) +
                "  |  Score: " + ScoreManager.CurrentScore + "  |  Hints: " + ScoreManager.HintsUsed;
        }

        if (hudStatsText != null && ScoreManager != null)
        {
            hudStatsText.text =
                "Time: " + EscapeRoomScoreManager.FormatTime(ScoreManager.ElapsedTime) +
                "  |  Score: " + ScoreManager.CurrentScore +
                "  |  Mistakes: " + ScoreManager.Mistakes +
                "  |  Hints: " + ScoreManager.HintsUsed;
        }

        if (hudObjectiveText != null)
        {
            if (ScoreManager != null && ScoreManager.HasEscaped)
                hudObjectiveText.text = "ESCAPED! Review final score or press [F5] to Restart.";
            else if (Station1 == null || !Station1.IsSolved)
                hudObjectiveText.text = "Objective 1/3: Grab & rotate [R] the 3 clues, then enter code on Left Wall Keypad.";
            else if (Station2 == null || !Station2.IsSolved)
                hudObjectiveText.text = "Objective 2/3: Read Clue Box, then press Colored Switches in order on Back Wall.";
            else if (Station3 == null || !Station3.IsSolved)
                hudObjectiveText.text = "Objective 3/3: Solve the Logic Terminal challenge on Right Wall.";
            else
                hudObjectiveText.text = "All 3 puzzles solved! Approach the Exit Door and press [E] to escape.";
        }
    }

    private void EnsureScoreAndAudio()
    {
        ScoreManager = GetComponent<EscapeRoomScoreManager>();
        if (ScoreManager == null)
            ScoreManager = gameObject.AddComponent<EscapeRoomScoreManager>();

        sharedAudioSource = GetComponent<AudioSource>();
        if (sharedAudioSource == null)
            sharedAudioSource = gameObject.AddComponent<AudioSource>();
        sharedAudioSource.playOnAwake = false;
        sharedAudioSource.spatialBlend = 0f;
    }

    private void EnsureAIAndVRControllers()
    {
        HintAssistant = GetComponent<EscapeRoomAIHintAssistant>();
        if (HintAssistant == null)
            HintAssistant = gameObject.AddComponent<EscapeRoomAIHintAssistant>();

        HintAssistant.member2Manager = this;
        HintAssistant.scoreManager = ScoreManager;

        if (ScoreManager != null)
            ScoreManager.autoAttachChatHook = false;

        DualModeController = GetComponent<VRHeadsetDualModeController>();
        if (DualModeController == null)
            DualModeController = gameObject.AddComponent<VRHeadsetDualModeController>();

        DualModeController.member2Manager = this;
        DualModeController.exitDoor = exitDoor;
        DualModeController.station1 = Station1;
    }

    private void DisableStrayColliderOnPuzzle1Root()
    {
        if (puzzle1Trigger != null)
        {
            BoxCollider strayCol = puzzle1Trigger.GetComponent<BoxCollider>();
            if (strayCol != null)
                strayCol.enabled = false;
        }
    }

    private void BindBuiltStructure(Transform p1Parent, Transform p2Parent, Transform p3Parent, Transform exitSys, Transform aiSys)
    {
        Transform s1 = p1Parent.Find("Station1_Root");
        Transform s2 = p2Parent.Find("Station2_Root");
        Transform s3 = p3Parent.Find("Station3_Root");

        Station1 = s1 != null ? s1.GetComponent<Puzzle1HiddenCode>() : null;
        Station2 = s2 != null ? s2.GetComponent<Puzzle2ColorSequence>() : null;
        Station3 = s3 != null ? s3.GetComponent<Puzzle3LogicTerminal>() : null;

        if (Station1 != null)
        {
            Station1.completionTrigger = puzzle1Trigger;
            Station1.scoreManager = ScoreManager;
            Station1.playerTransform = playerTransform;
            Station1.audioSource = sharedAudioSource;
            Station1.clickClip = clickClip;
            Station1.successClip = successClip;

            PuzzleInteractableButton[] btns1 = s1.GetComponentsInChildren<PuzzleInteractableButton>(true);
            for (int i = 0; i < btns1.Length; i++)
            {
                btns1[i].audioSource = sharedAudioSource;
                btns1[i].clickClip = clickClip;
                btns1[i].onPressed = Station1.HandleButtonPress;
            }
        }

        if (Station2 != null)
        {
            Station2.puzzle1 = Station1;
            Station2.completionTrigger = puzzle2Trigger;
            Station2.scoreManager = ScoreManager;
            Station2.audioSource = sharedAudioSource;
            Station2.clickClip = clickClip;
            Station2.successClip = successClip;

            PuzzleInteractableButton[] btns2 = s2.GetComponentsInChildren<PuzzleInteractableButton>(true);
            for (int i = 0; i < btns2.Length; i++)
            {
                btns2[i].audioSource = sharedAudioSource;
                btns2[i].clickClip = clickClip;
                btns2[i].onPressed = Station2.HandleColorButtonPress;
            }
        }

        if (Station3 != null)
        {
            Station3.puzzle2 = Station2;
            Station3.completionTrigger = puzzle3Trigger;
            Station3.scoreManager = ScoreManager;
            Station3.audioSource = sharedAudioSource;
            Station3.clickClip = clickClip;
            Station3.successClip = successClip;

            PuzzleInteractableButton[] btns3 = s3.GetComponentsInChildren<PuzzleInteractableButton>(true);
            for (int i = 0; i < btns3.Length; i++)
            {
                btns3[i].audioSource = sharedAudioSource;
                btns3[i].clickClip = clickClip;
                btns3[i].onPressed = Station3.HandleOptionPress;
            }
        }

        Transform lockRoot = exitSys.Find("DoorLockIndicators");
        if (lockRoot != null)
        {
            for (int i = 0; i < 3; i++)
            {
                Transform b = lockRoot.Find("LockBulb_" + (i + 1));
                doorLockBulbs[i] = b != null ? b.GetComponent<Renderer>() : null;
            }
            Transform hdr = lockRoot.Find("DoorHeaderText");
            doorHeaderText = hdr != null ? hdr.GetComponent<TMP_Text>() : null;

            Transform doorMount = lockRoot.Find("DoorOpenButtonMount");
            Transform doorBtnTr = doorMount != null ? doorMount.Find("DoorOpenButton") : null;
            doorOpenButton = doorBtnTr != null ? doorBtnTr.GetComponent<PuzzleInteractableButton>() : null;
            if (doorOpenButton != null)
            {
                doorOpenButton.audioSource = sharedAudioSource;
                doorOpenButton.clickClip = clickClip;
                doorOpenButton.onPressed = _ =>
                {
                    if (exitDoor != null)
                    {
                        exitDoor.TryOpenDoor();
                        if (!exitDoor.IsOpen)
                            ShowToast("Door locked: complete all 3 stations first (" + exitDoor.completedPuzzles + "/3).");
                    }
                };
            }
        }

        if (aiSys != null)
        {
            Transform kioskRoot = aiSys.Find("VR_AI_Kiosk_Root");
            if (kioskRoot != null)
            {
                vrKioskHeaderText = FindChildTMP(kioskRoot, "HeaderText");
                vrKioskStatsText = FindChildTMP(kioskRoot, "StatsText");
                vrKioskQuestionText = FindChildTMP(kioskRoot, "QuestionText");
                vrKioskAnswerText = FindChildTMP(kioskRoot, "AnswerText");
                vrKioskStatusText = FindChildTMP(kioskRoot, "StatusText");

                if (HintAssistant != null)
                {
                    HintAssistant.vrQuestionText = vrKioskQuestionText;
                    HintAssistant.vrAnswerText = vrKioskAnswerText;
                    HintAssistant.vrStatusText = vrKioskStatusText;
                }

                PuzzleInteractableButton[] aiBtns = kioskRoot.GetComponentsInChildren<PuzzleInteractableButton>(true);
                for (int i = 0; i < aiBtns.Length; i++)
                {
                    aiBtns[i].audioSource = sharedAudioSource;
                    aiBtns[i].clickClip = clickClip;
                    aiBtns[i].onPressed = id =>
                    {
                        if (HintAssistant != null)
                            HintAssistant.AskPresetQuestion(id);
                    };
                }
            }
        }

        if (DualModeController != null)
            DualModeController.station1 = Station1;

        clueProps = p1Parent.GetComponentsInChildren<ClueObjectInteractable>(true);
        for (int i = 0; i < clueProps.Length; i++)
        {
            clueProps[i].onInspected = (title, hint) => ShowToast(title + ": " + hint);
        }
    }

    private void BindPuzzleEvents()
    {
        if (ScoreManager != null)
            ScoreManager.OnStatsChanged += RefreshAllDisplays;

        if (Station1 != null)
        {
            Station1.onSolved = () =>
            {
                if (Station2 != null) Station2.NotifyUnlocked();
                ShowToast("Puzzle 1 solved! Inspect the opened Clue Box for the Color Sequence.");
                RefreshAllDisplays();
            };
            Station1.onStatusMessage = msg => ShowToast("Station 1: " + msg);
        }

        if (Station2 != null)
        {
            Station2.onSolved = () =>
            {
                if (Station3 != null) Station3.NotifyUnlocked();
                ShowToast("Puzzle 2 solved! Proceed to Station 3 (Logic Terminal).");
                RefreshAllDisplays();
            };
            Station2.onStatusMessage = msg => ShowToast("Station 2: " + msg);
        }

        if (Station3 != null)
        {
            Station3.onSolved = () =>
            {
                ShowToast("All 3 locks released! Approach the Exit Door and press [E].");
                RefreshAllDisplays();
            };
            Station3.onStatusMessage = msg => ShowToast("Station 3: " + msg);
        }
    }

    private void BuildDoorLockIndicators(Transform exitSys)
    {
        GameObject lockRoot = new GameObject("DoorLockIndicators");
        lockRoot.transform.SetParent(exitSys, false);

        float[] xs = { -0.55f, 0f, 0.55f };
        for (int i = 0; i < 3; i++)
        {
            GameObject bulb = CreatePrimitiveBoxOrSphere(
                PrimitiveType.Sphere,
                "LockBulb_" + (i + 1),
                lockRoot.transform,
                new Vector3(xs[i], 2.72f, -4.82f),
                Vector3.zero,
                new Vector3(0.20f, 0.20f, 0.20f),
                LockedBulbColor,
                false
            );
            doorLockBulbs[i] = bulb.GetComponent<Renderer>();
        }

        doorHeaderText = CreateWorldText(
            "DoorHeaderText",
            lockRoot.transform,
            new Vector3(0f, 3.08f, -4.82f),
            new Vector3(0f, 180f, 0f),
            new Vector2(2.8f, 0.55f),
            "EXIT LOCKS: 0/3\nSolve all 3 stations in order",
            1.7f,
            Color.white
        );

        // VR + Desktop clickable handle beside the exit door frame so no keyboard [E] is needed in VR.
        GameObject doorBtnMount = new GameObject("DoorOpenButtonMount");
        doorBtnMount.transform.SetParent(lockRoot.transform, false);
        doorBtnMount.transform.localPosition = new Vector3(1.35f, 1.25f, -4.82f);
        doorBtnMount.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        doorOpenButton = Create3DButton(
            "DoorOpenButton",
            doorBtnMount.transform,
            Vector3.zero,
            new Vector3(0.42f, 0.24f, 0.08f),
            "OPEN_DOOR",
            "OPEN\nDOOR",
            new Color(0.35f, 0.20f, 0.20f, 1f),
            0.85f
        );
    }

    private void BuildVRAIKiosk(Transform aiSys)
    {
        // Front-right wall kiosk rotated 180 around Y so local -Z faces +Z cleanly into the room.
        GameObject kioskRoot = new GameObject("VR_AI_Kiosk_Root");
        kioskRoot.transform.SetParent(aiSys, false);
        kioskRoot.transform.localPosition = new Vector3(2.95f, 0f, -4.40f);
        kioskRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "DeskBase", kioskRoot.transform,
            new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.65f, 0.90f, 0.55f),
            new Color(0.14f, 0.18f, 0.25f, 1f), true);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ScreenBackboard", kioskRoot.transform,
            new Vector3(0f, 1.56f, 0.12f), Vector3.zero, new Vector3(1.75f, 1.12f, 0.08f),
            new Color(0.06f, 0.10f, 0.17f, 1f), true);

        vrKioskHeaderText = CreateWorldText("HeaderText", kioskRoot.transform,
            new Vector3(0f, 1.98f, 0.072f), Vector3.zero, new Vector2(1.64f, 0.18f),
            "AI HINT KIOSK  |  DESKTOP / VR", 1.10f, new Color(0.45f, 0.85f, 1f, 1f));

        vrKioskStatsText = CreateWorldText("StatsText", kioskRoot.transform,
            new Vector3(0f, 1.80f, 0.072f), Vector3.zero, new Vector2(1.64f, 0.16f),
            "Solved: 0/3  |  Time: 00:00  |  Score: 0  |  Hints: 0", 0.85f, Color.white);

        vrKioskQuestionText = CreateWorldText("QuestionText", kioskRoot.transform,
            new Vector3(0f, 1.62f, 0.072f), Vector3.zero, new Vector2(1.64f, 0.16f),
            "Use ChatPanel (Desktop) or press Quick Buttons (VR)", 0.78f, new Color(0.80f, 0.90f, 1f, 1f));

        vrKioskAnswerText = CreateWorldText("AnswerText", kioskRoot.transform,
            new Vector3(0f, 1.32f, 0.072f), Vector3.zero, new Vector2(1.62f, 0.42f),
            "Ask about clues, Puzzles 1-3, or room status.", 0.82f, Color.white);

        vrKioskStatusText = CreateWorldText("StatusText", kioskRoot.transform,
            new Vector3(0f, 1.06f, 0.072f), Vector3.zero, new Vector2(1.64f, 0.14f),
            "Status: Ready (Local Ollama + Offline Fallback)", 0.72f, new Color(0.55f, 0.95f, 0.65f, 1f));

        float[] xs = { -0.57f, -0.19f, 0.19f, 0.57f };
        string[] ids = { "P1_HINT", "P2_HINT", "P3_HINT", "STATUS" };
        string[] labels = { "HINT\nP1", "HINT\nP2", "HINT\nP3", "ROOM\nSTATUS" };
        for (int i = 0; i < 4; i++)
        {
            Create3DButton("VRAskBtn_" + ids[i], kioskRoot.transform,
                new Vector3(xs[i], 0.95f, -0.16f), new Vector3(0.31f, 0.14f, 0.18f),
                ids[i], labels[i], new Color(0.16f, 0.36f, 0.58f, 1f), 0.75f);
        }
    }

    private static TMP_Text FindChildTMP(Transform parent, string childName)
    {
        if (parent == null) return null;
        Transform t = parent.Find(childName);
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    private void BuildStation1AndClues(Transform p1Parent)
    {
        // Station 1 Console on Left Wall (-4.45, 0, 0), front -Z rotated -90 deg around Y to face +X.
        GameObject s1Obj = new GameObject("Station1_Root");
        s1Obj.transform.SetParent(p1Parent, false);
        s1Obj.transform.localPosition = new Vector3(-4.45f, 0f, 0f);
        s1Obj.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "DeskBase", s1Obj.transform,
            new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.08f, 0.90f, 0.55f),
            new Color(0.16f, 0.19f, 0.24f, 1f), true);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ScreenBackboard", s1Obj.transform,
            new Vector3(0f, 1.42f, 0.12f), Vector3.zero, new Vector3(1.08f, 0.72f, 0.08f),
            new Color(0.08f, 0.11f, 0.16f, 1f), true);

        TMP_Text tTitle = CreateWorldText("TitleText", s1Obj.transform,
            new Vector3(0f, 1.66f, 0.072f), Vector3.zero, new Vector2(1.02f, 0.18f),
            "STATION 1: HIDDEN CODE", 1.30f, new Color(0.45f, 0.85f, 1f, 1f));

        TMP_Text tCode = CreateWorldText("CodeDisplayText", s1Obj.transform,
            new Vector3(0f, 1.44f, 0.072f), Vector3.zero, new Vector2(1.02f, 0.24f),
            "[  _   _   _  ]", 2.4f, Color.white);

        TMP_Text tStatus = CreateWorldText("StatusText", s1Obj.transform,
            new Vector3(0f, 1.20f, 0.072f), Vector3.zero, new Vector2(1.02f, 0.22f),
            "Find 3 clues around the room.", 1.00f, new Color(0.85f, 0.92f, 1f, 1f));

        // 12-button Keypad grid in front of backboard
        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "KeypadPlate", s1Obj.transform,
            new Vector3(0f, 0.98f, -0.18f), Vector3.zero, new Vector3(0.56f, 0.62f, 0.05f),
            new Color(0.12f, 0.15f, 0.20f, 1f), true);

        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            int row = i / 3;
            int col = i % 3;
            float bx = (col - 1) * 0.16f;
            float by = 1.18f - row * 0.135f;
            Color btnColor = keys[i] == "OK"
                ? new Color(0.16f, 0.64f, 0.30f, 1f)
                : (keys[i] == "CLR" ? new Color(0.70f, 0.22f, 0.22f, 1f) : new Color(0.24f, 0.30f, 0.38f, 1f));

            Create3DButton("KeypadBtn_" + keys[i], s1Obj.transform,
                new Vector3(bx, by, -0.225f), new Vector3(0.13f, 0.105f, 0.04f),
                keys[i], keys[i], btnColor, 1.0f);
        }

        // Hinged Clue Box adjacent to Station 1 at (-4.20, 0.92, 0.85)
        GameObject clueBox = new GameObject("ClueBox_Root");
        clueBox.transform.SetParent(p1Parent, false);
        clueBox.transform.localPosition = new Vector3(-4.20f, 0.92f, 0.85f);
        clueBox.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_Stand", clueBox.transform,
            new Vector3(0f, -0.52f, 0f), Vector3.zero, new Vector3(0.52f, 0.80f, 0.52f),
            new Color(0.20f, 0.22f, 0.26f, 1f), true);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_Bottom", clueBox.transform,
            new Vector3(0f, -0.10f, 0f), Vector3.zero, new Vector3(0.48f, 0.04f, 0.44f),
            new Color(0.32f, 0.24f, 0.16f, 1f), true);
        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_WallBack", clueBox.transform,
            new Vector3(0f, -0.01f, 0.20f), Vector3.zero, new Vector3(0.48f, 0.16f, 0.04f),
            new Color(0.32f, 0.24f, 0.16f, 1f), true);
        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_WallFront", clueBox.transform,
            new Vector3(0f, -0.01f, -0.20f), Vector3.zero, new Vector3(0.48f, 0.16f, 0.04f),
            new Color(0.32f, 0.24f, 0.16f, 1f), true);
        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_WallLeft", clueBox.transform,
            new Vector3(-0.22f, -0.01f, 0f), Vector3.zero, new Vector3(0.04f, 0.16f, 0.40f),
            new Color(0.32f, 0.24f, 0.16f, 1f), true);
        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_WallRight", clueBox.transform,
            new Vector3(0.22f, -0.01f, 0f), Vector3.zero, new Vector3(0.04f, 0.16f, 0.40f),
            new Color(0.32f, 0.24f, 0.16f, 1f), true);

        // Wrapper rotated 180 deg so localRotation = Euler(-105, 0, 0) on ClueBox_Lid swings UP and BACK.
        GameObject hingeFrame = new GameObject("ClueBox_HingeFrame");
        hingeFrame.transform.SetParent(clueBox.transform, false);
        hingeFrame.transform.localPosition = new Vector3(0f, 0.09f, 0.22f);
        hingeFrame.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        GameObject lidPivot = new GameObject("ClueBox_Lid");
        lidPivot.transform.SetParent(hingeFrame.transform, false);
        lidPivot.transform.localPosition = Vector3.zero;
        lidPivot.transform.localRotation = Quaternion.identity;

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ClueBox_LidMesh", lidPivot.transform,
            new Vector3(0f, 0f, 0.22f), Vector3.zero, new Vector3(0.50f, 0.04f, 0.46f),
            new Color(0.42f, 0.30f, 0.18f, 1f), true);

        CreateWorldText("ClueBox_Label", clueBox.transform,
            new Vector3(0f, -0.25f, -0.27f), Vector3.zero, new Vector2(0.48f, 0.18f),
            "CLUE BOX\n(Opens at 472)", 0.9f, Color.yellow);

        // Color Sequence Clue Card inside box
        GameObject clueCard = CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ColorSequenceClueCard", clueBox.transform,
            new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.36f, 0.02f, 0.28f),
            new Color(0.96f, 0.94f, 0.84f, 1f), true);
        CreateWorldText("ClueCardTextTop", clueCard.transform,
            new Vector3(0f, 0.58f, 0f), new Vector3(90f, 0f, 0f), new Vector2(0.34f, 0.26f),
            "PUZZLE 2 ORDER:\n1. BLUE\n2. RED\n3. GREEN\n4. YELLOW", 0.65f, Color.black,
            new Vector3(1f / 0.36f, 1f / 0.28f, 1f / 0.02f));
        ClueObjectInteractable cardClue = clueCard.AddComponent<ClueObjectInteractable>();
        cardClue.clueTitle = "Color Sequence Clue Card";
        cardClue.inspectionHint = "Order: 1. BLUE -> 2. RED -> 3. GREEN -> 4. YELLOW";
        clueCard.SetActive(false);

        Puzzle1HiddenCode p1 = s1Obj.AddComponent<Puzzle1HiddenCode>();
        p1.targetCode = "472";
        p1.clueBoxLid = lidPivot.transform;
        p1.colorClueCard = clueCard;
        p1.titleText = tTitle;
        p1.codeDisplayText = tCode;
        p1.statusText = tStatus;

        // 3 Grabbable Clue Props on pedestals around the room
        BuildCluePedestal(p1Parent, "Pedestal_Clue1", "ClueCrate_Digit1",
            new Vector3(-3.6f, 0f, 3.2f), PrimitiveType.Cube, new Vector3(0.32f, 0.32f, 0.32f),
            new Color(0.85f, 0.45f, 0.18f, 1f),
            "Clue #1 (1st Digit)", "4", "Hidden on underside: Digit 1 = [ 4 ]");

        BuildCluePedestal(p1Parent, "Pedestal_Clue2", "ClueCylinder_Digit2",
            new Vector3(3.6f, 0f, 3.2f), PrimitiveType.Cylinder, new Vector3(0.28f, 0.14f, 0.28f),
            new Color(0.22f, 0.68f, 0.85f, 1f),
            "Clue #2 (2nd Digit)", "7", "Hidden on bottom cap: Digit 2 = [ 7 ]");

        BuildCluePedestal(p1Parent, "Pedestal_Clue3", "ClueTablet_Digit3",
            new Vector3(-3.6f, 0f, -2.8f), PrimitiveType.Cube, new Vector3(0.36f, 0.12f, 0.28f),
            new Color(0.34f, 0.78f, 0.42f, 1f),
            "Clue #3 (3rd Digit)", "2", "Hidden on underside: Digit 3 = [ 2 ]");
    }

    private void BuildCluePedestal(
        Transform parent,
        string pedestalName,
        string propName,
        Vector3 worldPos,
        PrimitiveType propShape,
        Vector3 propScale,
        Color propColor,
        string clueTitle,
        string digit,
        string hint)
    {
        GameObject ped = CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, pedestalName, parent,
            new Vector3(worldPos.x, 0.42f, worldPos.z), Vector3.zero, new Vector3(0.55f, 0.84f, 0.55f),
            new Color(0.22f, 0.24f, 0.28f, 1f), true);

        CreateWorldText(pedestalName + "_Label", ped.transform,
            new Vector3(0f, 0.25f, -0.52f), Vector3.zero, new Vector2(0.50f, 0.25f),
            clueTitle + "\nRight-Click Grab + [R]", 0.65f, Color.white,
            new Vector3(1f / 0.55f, 1f / 0.84f, 1f / 0.55f));

        float localHalfH = propShape == PrimitiveType.Cylinder ? 1.0f : 0.5f;
        float worldHalfH = propScale.y * localHalfH;

        GameObject prop = CreatePrimitiveBoxOrSphere(propShape, propName, parent,
            new Vector3(worldPos.x, 0.84f + worldHalfH + 0.01f, worldPos.z), Vector3.zero, propScale,
            propColor, true);

        // Top prompt
        CreateWorldText("FrontLabel", prop.transform,
            new Vector3(0f, localHalfH + 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector2(0.30f, 0.24f),
            "INSPECT\n[RMB + R]", 0.55f, Color.white,
            new Vector3(1f / propScale.x, 1f / propScale.z, 1f / propScale.y));

        // Hidden underside digit revealed when grabbed/rotated
        CreateWorldText("HiddenDigitBottom", prop.transform,
            new Vector3(0f, -(localHalfH + 0.04f), 0f), new Vector3(-90f, 0f, 0f), new Vector2(0.30f, 0.24f),
            "CODE\n[ " + digit + " ]", 0.95f, Color.yellow,
            new Vector3(1f / propScale.x, 1f / propScale.z, 1f / propScale.y));

        // Hidden rear digit as second inspection surface
        CreateWorldText("HiddenDigitRear", prop.transform,
            new Vector3(0f, 0f, 0.56f), new Vector3(0f, 180f, 0f), new Vector2(0.30f, 0.24f),
            "DIGIT\n[ " + digit + " ]", 0.95f, Color.yellow,
            new Vector3(1f / propScale.x, 1f / propScale.y, 1f / propScale.z));

        ClueObjectInteractable clueComp = prop.AddComponent<ClueObjectInteractable>();
        clueComp.clueTitle = clueTitle;
        clueComp.hiddenDigit = digit;
        clueComp.inspectionHint = hint;
        clueComp.EnsurePhysicsAndXR();
        clueComp.CaptureInitialPose();
    }

    private void BuildStation2(Transform p2Parent)
    {
        // Station 2 on Back Wall (0, 0, 4.45), front -Z faces into room (-Z).
        GameObject s2Obj = new GameObject("Station2_Root");
        s2Obj.transform.SetParent(p2Parent, false);
        s2Obj.transform.localPosition = new Vector3(0f, 0f, 4.45f);
        s2Obj.transform.localRotation = Quaternion.identity;

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "DeskBase", s2Obj.transform,
            new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.65f, 0.90f, 0.60f),
            new Color(0.16f, 0.19f, 0.24f, 1f), true);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "ScreenBackboard", s2Obj.transform,
            new Vector3(0f, 1.44f, 0.12f), Vector3.zero, new Vector3(1.60f, 0.78f, 0.08f),
            new Color(0.08f, 0.11f, 0.16f, 1f), true);

        TMP_Text tTitle = CreateWorldText("TitleText", s2Obj.transform,
            new Vector3(0f, 1.68f, 0.072f), Vector3.zero, new Vector2(1.50f, 0.20f),
            "STATION 2: COLOR SEQUENCE", 1.45f, new Color(0.45f, 0.85f, 1f, 1f));

        TMP_Text tSeq = CreateWorldText("SequenceDisplayText", s2Obj.transform,
            new Vector3(0f, 1.44f, 0.072f), Vector3.zero, new Vector2(1.50f, 0.24f),
            "[ ? ]  ->  [ ? ]  ->  [ ? ]  ->  [ ? ]", 1.35f, Color.white);

        TMP_Text tStatus = CreateWorldText("StatusText", s2Obj.transform,
            new Vector3(0f, 1.18f, 0.072f), Vector3.zero, new Vector2(1.50f, 0.22f),
            "LOCKED until Puzzle 1 is solved.", 1.10f, new Color(1f, 0.78f, 0.35f, 1f));

        Renderer[] bulbs = new Renderer[4];
        float[] xs = { -0.48f, -0.16f, 0.16f, 0.48f };
        for (int i = 0; i < 4; i++)
        {
            GameObject bulb = CreatePrimitiveBoxOrSphere(PrimitiveType.Sphere, "StepBulb_" + (i + 1), s2Obj.transform,
                new Vector3(xs[i], 1.00f, 0.05f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f),
                new Color(0.22f, 0.24f, 0.28f, 1f), false);
            bulbs[i] = bulb.GetComponent<Renderer>();
        }

        string[] colorIds = { "0", "1", "2", "3" };
        string[] colorLabels = { "RED", "BLUE", "GREEN", "YELLOW" };
        Color[] colors =
        {
            new Color(0.88f, 0.18f, 0.18f, 1f),
            new Color(0.16f, 0.48f, 0.92f, 1f),
            new Color(0.16f, 0.76f, 0.34f, 1f),
            new Color(0.92f, 0.78f, 0.14f, 1f)
        };

        for (int i = 0; i < 4; i++)
        {
            Create3DButton("ColorSwitch_" + colorLabels[i], s2Obj.transform,
                new Vector3(xs[i], 0.96f, -0.16f), new Vector3(0.24f, 0.12f, 0.20f),
                colorIds[i], colorLabels[i], colors[i], 0.85f);
        }

        Puzzle2ColorSequence p2 = s2Obj.AddComponent<Puzzle2ColorSequence>();
        p2.stepBulbs = bulbs;
        p2.titleText = tTitle;
        p2.sequenceDisplayText = tSeq;
        p2.statusText = tStatus;
    }

    private void BuildStation3(Transform p3Parent)
    {
        // Station 3 on Right Wall (+4.45, 0, 0), rotated +90 deg around Y so front -Z faces -X into room.
        GameObject s3Obj = new GameObject("Station3_Root");
        s3Obj.transform.SetParent(p3Parent, false);
        s3Obj.transform.localPosition = new Vector3(4.45f, 0f, 0f);
        s3Obj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "DeskBase", s3Obj.transform,
            new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.70f, 0.90f, 0.60f),
            new Color(0.16f, 0.19f, 0.24f, 1f), true);

        CreatePrimitiveBoxOrSphere(PrimitiveType.Cube, "TerminalScreen", s3Obj.transform,
            new Vector3(0f, 1.50f, 0.12f), Vector3.zero, new Vector3(1.80f, 0.96f, 0.08f),
            new Color(0.06f, 0.10f, 0.16f, 1f), true);

        TMP_Text tTitle = CreateWorldText("TitleText", s3Obj.transform,
            new Vector3(0f, 1.84f, 0.072f), Vector3.zero, new Vector2(1.68f, 0.20f),
            "STATION 3: LOGIC TERMINAL", 1.45f, new Color(0.45f, 0.85f, 1f, 1f));

        TMP_Text tPrompt = CreateWorldText("PromptText", s3Obj.transform,
            new Vector3(0f, 1.46f, 0.072f), Vector3.zero, new Vector2(1.68f, 0.44f),
            "Sequence: 2, 6, 12, 20, 30, [ ? ]\nSelect the next token below:", 1.05f, Color.white);

        TMP_Text tStatus = CreateWorldText("StatusText", s3Obj.transform,
            new Vector3(0f, 1.14f, 0.072f), Vector3.zero, new Vector2(1.68f, 0.20f),
            "LOCKED until Puzzle 2 is solved.", 1.05f, new Color(1f, 0.78f, 0.35f, 1f));

        float[] xs = { -0.57f, -0.19f, 0.19f, 0.57f };
        string[] optIds = { "0", "1", "2", "3" };
        string[] optLabels = { "[A] 38", "[B] 40", "[C] 42", "[D] 44" };
        for (int i = 0; i < 4; i++)
        {
            Create3DButton("LogicOption_" + i, s3Obj.transform,
                new Vector3(xs[i], 0.96f, -0.16f), new Vector3(0.30f, 0.14f, 0.18f),
                optIds[i], optLabels[i], new Color(0.20f, 0.34f, 0.52f, 1f), 0.95f);
        }

        Puzzle3LogicTerminal p3 = s3Obj.AddComponent<Puzzle3LogicTerminal>();
        p3.titleText = tTitle;
        p3.promptText = tPrompt;
        p3.statusText = tStatus;
    }

    private void BuildRuntimeHUD()
    {
        if (mainOverlayCanvas == null)
            return;

        if (mainOverlayCanvas.transform.Find("Member2_StatsHUD") == null)
        {
            hudStatsRoot = CreateHudBox("Member2_StatsHUD", mainOverlayCanvas.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215f, -84f), new Vector2(410f, 44f),
                new Color(0.05f, 0.09f, 0.16f, 0.78f));
            hudStatsText = CreateHudText("StatsText", hudStatsRoot.transform, Vector2.zero, new Vector2(396f, 38f),
                "Time: 00:00  |  Score: 0  |  Mistakes: 0  |  Hints: 0", 14f, TextAlignmentOptions.MidlineLeft, Color.white);

            GameObject objBanner = CreateHudBox("Member2_ObjectiveBanner", mainOverlayCanvas.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(470f, 50f),
                new Color(0.05f, 0.09f, 0.16f, 0.78f));
            hudObjectiveText = CreateHudText("ObjectiveText", objBanner.transform, Vector2.zero, new Vector2(454f, 44f),
                "Objective 1/3: Find clues and enter code on Station 1.", 12.8f, TextAlignmentOptions.Center, new Color(0.85f, 0.94f, 1f, 1f));

            GameObject toastBox = CreateHudBox("Member2_InspectionToast", mainOverlayCanvas.transform,
                new Vector2(0.32f, 0f), new Vector2(0.32f, 0f), new Vector2(0f, 46f), new Vector2(540f, 40f),
                new Color(0.03f, 0.06f, 0.12f, 0.65f));
            hudToastText = CreateHudText("ToastText", toastBox.transform, Vector2.zero, new Vector2(520f, 34f),
                "", 13f, TextAlignmentOptions.Center, Color.yellow);

            crosshairObject = new GameObject("Member2_Crosshair");
            crosshairObject.transform.SetParent(mainOverlayCanvas.transform, false);
            RectTransform chRect = crosshairObject.AddComponent<RectTransform>();
            chRect.anchorMin = new Vector2(0.5f, 0.5f);
            chRect.anchorMax = new Vector2(0.5f, 0.5f);
            chRect.sizeDelta = new Vector2(5f, 5f);
            Image chImg = crosshairObject.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.raycastTarget = false;

            CreateHudButton("Member2_ReturnToStartBtn", mainOverlayCanvas.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-102f, -78f), new Vector2(176f, 36f),
                "Return to Start [Home]", new Color(0.18f, 0.28f, 0.42f, 0.92f), ReturnToStart);

            // Victory Panel positioned center-left to leave bottom-right ChatPanel unobstructed
            victoryPanelObject = CreateHudBox("Member2_VictoryPanel", mainOverlayCanvas.transform,
                new Vector2(0.38f, 0.5f), new Vector2(0.38f, 0.5f), Vector2.zero, new Vector2(490f, 315f),
                new Color(0.06f, 0.11f, 0.20f, 0.95f));
            victorySummaryText = CreateHudText("VictorySummaryText", victoryPanelObject.transform,
                new Vector2(0f, 35f), new Vector2(450f, 200f),
                "ESCAPE COMPLETED!", 16f, TextAlignmentOptions.Center, Color.white);

            CreateHudButton("RestartMissionBtn", victoryPanelObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110f, -112f), new Vector2(195f, 44f),
                "Restart Mission [F5]", new Color(0.16f, 0.60f, 0.30f, 1f), RestartMission);

            CreateHudButton("VictoryReturnBtn", victoryPanelObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, -112f), new Vector2(195f, 44f),
                "Return to Start [Home]", new Color(0.24f, 0.34f, 0.48f, 1f), ReturnToStart);

            victoryPanelObject.SetActive(false);
        }

        if (vrWorldCanvas != null && vrWorldCanvas.transform.Find("VR_VictoryPanel") == null)
        {
            vrVictoryPanelObject = CreateHudBox("VR_VictoryPanel", vrWorldCanvas.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 340f),
                new Color(0.06f, 0.11f, 0.20f, 0.94f));
            vrVictorySummaryText = CreateHudText("VRVictorySummary", vrVictoryPanelObject.transform,
                new Vector2(0f, 35f), new Vector2(510f, 210f),
                "ESCAPE COMPLETED!", 20f, TextAlignmentOptions.Center, Color.white);
            CreateHudButton("VRRestartBtn", vrVictoryPanelObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-125f, -118f), new Vector2(215f, 50f),
                "Restart Mission", new Color(0.16f, 0.60f, 0.30f, 1f), RestartMission);
            CreateHudButton("VRReturnBtn", vrVictoryPanelObject.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(125f, -118f), new Vector2(215f, 50f),
                "Return to Start", new Color(0.24f, 0.34f, 0.48f, 1f), ReturnToStart);
            vrVictoryPanelObject.SetActive(false);
        }
    }

    private void PrepareStartFlow()
    {
        if (infoPanelObject != null)
        {
            Image bg = infoPanelObject.GetComponent<Image>();
            if (bg != null)
                bg.raycastTarget = false;
        }

        if (startEscapeButton != null)
        {
            startEscapeButton.onClick.RemoveListener(StartMission);
            startEscapeButton.onClick.AddListener(StartMission);

            // Also add a 3D collider trigger on the World-Space button for Desktop Left-Click raycast.
            if (startEscapeButton.GetComponent<BoxCollider>() == null)
            {
                BoxCollider col = startEscapeButton.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(180f, 60f, 10f);
            }
            PuzzleInteractableButton vrStartProxy = startEscapeButton.GetComponent<PuzzleInteractableButton>();
            if (vrStartProxy == null)
                vrStartProxy = startEscapeButton.gameObject.AddComponent<PuzzleInteractableButton>();
            vrStartProxy.buttonId = "START";
            vrStartProxy.onPressed = _ => StartMission();
        }
    }

    private void ShowToast(string message)
    {
        if (hudToastText != null)
        {
            hudToastText.text = message;
            toastTimer = 4.0f;
        }
    }

    private void TeleportPlayerToStart()
    {
        Transform rig = ActiveRigRoot != null ? ActiveRigRoot : playerTransform;
        if (rig == null)
            return;

        CharacterController cc = rig.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        rig.position = playerStartPos;
        rig.rotation = playerStartRot;
        if (cc != null) cc.enabled = true;
    }

    public void SetCrosshairVisible(bool visible)
    {
        if (crosshairObject != null)
            crosshairObject.SetActive(visible);
    }

    private static void SetDesktopCursor(bool visible)
    {
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = visible;
    }

    private GameObject CreatePrimitiveBoxOrSphere(
        PrimitiveType type,
        string objectName,
        Transform parent,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Color color,
        bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objectName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        if (!keepCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediateOrRuntime(col);
        }

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
            rend.sharedMaterial = CreateTintedMaterial(color);

        return go;
    }

    private PuzzleInteractableButton Create3DButton(
        string objectName,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        string buttonId,
        string labelText,
        Color color,
        float fontSize)
    {
        GameObject btnObj = CreatePrimitiveBoxOrSphere(
            PrimitiveType.Cube, objectName, parent, localPos, Vector3.zero, localScale, color, true);

        PuzzleInteractableButton btn = btnObj.AddComponent<PuzzleInteractableButton>();
        btn.buttonId = buttonId;
        btn.promptLabel = labelText;
        btn.baseColor = color;
        btn.buttonRenderer = btnObj.GetComponent<Renderer>();
        btn.audioSource = sharedAudioSource;
        btn.clickClip = clickClip;
        btn.CaptureRestPose();

        CreateWorldText("Label", btnObj.transform,
            new Vector3(0f, 0f, -0.56f), Vector3.zero,
            new Vector2(localScale.x * 0.92f, localScale.y * 0.85f),
            labelText, fontSize, Color.white,
            new Vector3(1f / localScale.x, 1f / localScale.y, 1f / localScale.z));

        return btn;
    }

    private TMP_Text CreateWorldText(
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localEuler,
        Vector2 rectSize,
        string content,
        float fontSize,
        Color color,
        Vector3? customScale = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = customScale ?? Vector3.one;

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        if (sharedTmpFont != null)
            tmp.font = sharedTmpFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;

        RectTransform rt = tmp.GetComponent<RectTransform>();
        if (rt != null)
            rt.sizeDelta = rectSize;

        return tmp;
    }

    private GameObject CreateHudBox(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color bgColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        return go;
    }

    private TMP_Text CreateHudText(
        string name,
        Transform parent,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        string content,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (sharedTmpFont != null)
            tmp.font = sharedTmpFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private Button CreateHudButton(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        string label,
        Color bgColor,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = CreateHudBox(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta, bgColor);
        Button btn = go.AddComponent<Button>();
        if (onClick != null)
            btn.onClick.AddListener(onClick);
        CreateHudText("Label", go.transform, Vector2.zero, sizeDelta - new Vector2(8f, 4f),
            label, 13.5f, TextAlignmentOptions.Center, Color.white);
        return btn;
    }

    private Material CreateTintedMaterial(Color color)
    {
        Material mat;
        if (templateMaterial != null)
        {
            mat = new Material(templateMaterial);
        }
        else
        {
            Shader std = Shader.Find("Standard");
            mat = std != null ? new Material(std) : new Material(Shader.Find("Diffuse"));
        }
        mat.color = color;
        return mat;
    }

    private static T FindComponentByPath<T>(string path) where T : Component
    {
        GameObject go = GameObject.Find(path);
        return go != null ? go.GetComponent<T>() : null;
    }

    private static void DestroyChildIfPresent(Transform parent, string childName)
    {
        if (parent == null) return;
        Transform child = parent.Find(childName);
        if (child != null)
            DestroyImmediateOrRuntime(child.gameObject);
    }

    private static void DestroyImmediateOrRuntime(UnityEngine.Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
            Destroy(obj);
        else
            DestroyImmediate(obj);
    }
}
