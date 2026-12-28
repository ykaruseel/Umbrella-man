using System.Collections;
using FMODUnity;
using UnityEngine;

public sealed class CheckWhosThereController : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField]
    private string questID = "Q_CHECK_WHO";

    [SerializeField]
    private string completionTargetID = "CHECK_WHO_COMPLETE";

    [Header("Existing systems")]
    [SerializeField] private PlayerController player;
    [SerializeField] private CameraFade cameraFade;
    [SerializeField] private CameraSequenceController cameraSequence;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Wake up")]
    [SerializeField] private Transform wakeSpawnPoint;
    [SerializeField] private float blackScreenDuration = 1.5f;
    [SerializeField] private float delayBeforeKnock = 10f;

    [Header("Apartment at night")]
    [SerializeField] private Material nightSkybox;
    [SerializeField] private GameObject[] enableAtNight;
    [SerializeField] private GameObject[] disableAtNight;

    [Header("Daniel's entrance door")]
    [SerializeField]
    private CheckWhoNormalDoor entranceDoor;

    [SerializeField]
    private OutlineInteractable doorOutline;

    [Header("Old broken door objects")]
    [SerializeField]
    private GameObject[] brokenDoorObjects;

    [Header("Lester")]
    [SerializeField] private GameObject lesterAtDanielDoor;
    [SerializeField] private Transform lesterStandPoint;
    [SerializeField] private Animator lesterAnimator;

    [Header("Daniel cinematic model")]
    [SerializeField] private GameObject danielModel;
    [SerializeField] private Transform danielStandPoint;

    [Header("Dialogue cameras")]
    [SerializeField]
    private DialogueCameraSystem dialogueCameraSystem;

    [Header("FMOD")]
    [SerializeField] private EventReference knockEvent;

    [Header("Wake-up monologue")]
    [SerializeField]
    private DialogueLine[] wakeMonologue =
    {
        L("Daniel",
            "It turned out the old man had started the fire " +
            "himself after pouring kerosene all over the basement."),

        L("Daniel",
            "Everything burned down, including his apartment... " +
            "and him. When I asked the firefighters about the man " +
            "with the umbrella, they told me they hadn't found " +
            "anyone else in the basement."),

        L("Daniel",
            "No remains. No trace of anyone."),

        L("Daniel",
            "They can call me crazy all they want, " +
            "but I know what I saw."),

        L("Daniel",
            "So what does all this mean? According to the old man, " +
            "the man with the umbrella wants me dead?"),

        L("Daniel",
            "But what does my fear have to do with any of it?"),

        L("Daniel",
            "God... I wish my mother were here.")
    };

    [Header("Dialogue through closed door")]
    [SerializeField]
    private DialogueLine[] throughDoorDialogue =
    {
        L("Daniel", "Who is it?"),

        L("Lester",
            "Hey, it's me, Lester. Can you open the door?")
    };

    [Header("Dialogue after opening")]
    [SerializeField]
    private DialogueLine[] mainDialogue =
    {
        L("Lester",
            "Hey, listen, it looks like it's about to rain outside. " +
            "Could you... Wait. Who are you?"),

        L("Daniel", "What?"),

        L("Lester", "You don't live here. Who are you?"),

        L("Daniel",
            "Lester, what's going on? It's me, Daniel."),

        L("Lester",
            "There's no Daniel living here. This is Mr. D's apartment."),

        L("Daniel",
            "That's impossible. This is my apartment. " +
            "And who the hell is Mr. D? " +
            "Lester, what kind of joke is this?"),

        L("Lester",
            "Mr. D's lived here ever since... I can't even remember. " +
            "Around the time that incident with that woman happened."),

        L("Daniel",
            "Alright, wait. I'll prove it to you. " +
            "I'll find something that shows I live here."),

        L("Lester", "Alright. I'll wait here.")
    };


    [Header("Dream scene startup")]
[SerializeField]
private bool startDreamSequenceOnLoad;

[SerializeField]
private bool testWakeDirectlyInEditor;

[Header("First person wake-up")]
[SerializeField] private float wakeDuration = 1.6f;
[SerializeField] private float wakeCameraDrop = 0.65f;
[SerializeField] private float wakeStartPitch = -35f;


    private bool introStarted;
    private bool waitingForKnock;
    private bool readyForInteraction;
    private bool dialogueStarted;
    private bool finished;

    private CharacterController cc;

    public bool ShouldBlockDoor =>
        introStarted && !finished;

    private static DialogueLine L(
        string speaker,
        string sentence)
    {
        return new DialogueLine
        {
            speakerName = speaker,
            sentence = sentence
        };
    }

    private void Start()
{
    if (!startDreamSequenceOnLoad)
        return;

    if (QuestDebugConsole.IsCheckpointRestorePending)
        return;

    bool arrivedFromEscape =
        SceneTransitionState.HasPendingTransition &&
        SceneTransitionState.SpawnPointID ==
        "DanielDreamWake";

    if (arrivedFromEscape)
    {
        SceneTransitionState.Clear();
        BeginAfterEscape();
    }
#if UNITY_EDITOR
    else if (testWakeDirectlyInEditor)
    {
        BeginAfterEscape();
    }
#endif
}

private IEnumerator PlayFirstPersonWake()
{
    if (player.virtualCam == null)
    {
        yield return cameraFade.FadeIn();
        yield break;
    }

    Transform cam = player.virtualCam.transform;

    Vector3 standingPosition = cam.localPosition;

    Vector3 sleepingPosition =
        standingPosition + Vector3.down * wakeCameraDrop;

    player.GetRotation(out float yaw, out _);

    cam.localPosition = sleepingPosition;
    player.SetRotation(yaw, wakeStartPitch);

    yield return cameraFade.FadeIn();

    float elapsed = 0f;
    float duration = Mathf.Max(0.01f, wakeDuration);

    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;

        float t = Mathf.SmoothStep(
            0f, 1f,
            Mathf.Clamp01(elapsed / duration)
        );

        cam.localPosition = Vector3.Lerp(
            sleepingPosition,
            standingPosition,
            t
        );

        player.SetRotation(
            yaw,
            Mathf.Lerp(wakeStartPitch, 0f, t)
        );

        yield return null;
    }

    cam.localPosition = standingPosition;
    player.SetRotation(yaw, 0f);
}


    private void Awake()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        if (dialogueManager == null)
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();

        if (player != null)
            cc = player.GetComponent<CharacterController>();

        if (lesterAtDanielDoor != null)
            lesterAtDanielDoor.SetActive(false);

        // Do not change the existing entrance door here.
        // Earlier quests still need it.
    }

    private void Update()
    {
        // Support a direct Q_CHECK_WHO debug checkpoint.
        if (!introStarted &&
            QuestManagerV2.Instance != null &&
            QuestManagerV2.Instance.IsQuestActive(questID))
        {
            PrepareDebugCheckpoint();
        }
    }

    private bool ReferencesReady()
    {
        bool ready =
            player != null &&
            cc != null &&
            cameraFade != null &&
            dialogueManager != null &&
            wakeSpawnPoint != null &&
            entranceDoor != null &&
            lesterAtDanielDoor != null &&
            lesterStandPoint != null &&
            lesterAnimator != null &&
            danielModel != null &&
            danielModel != player.gameObject &&
            danielStandPoint != null &&
            dialogueCameraSystem != null &&
            QuestManagerV2.Instance != null;

        if (!ready)
        {
            Debug.LogError(
                "[CheckWho] Missing required references!",
                this
            );
        }

        return ready;
    }

    public void BeginAfterEscape()
    {
        if (introStarted || finished)
            return;

        if (!ReferencesReady())
            return;

        introStarted = true;

        StartCoroutine(WakeRoutine());
    }

 private IEnumerator WakeRoutine()
{
    LockPlayer();

    waitingForKnock = true;
    readyForInteraction = false;

    QuestManagerV2 manager =
        QuestManagerV2.Instance;

    if (manager.questUI != null)
    {
        manager.questUI.HideDuringTransition();
    }

    SetDoorHighlight(false);

    // Keep the screen black.
    cameraFade.SetFadeImageActive(true);
    cameraFade.SetFadeAlpha(1f);

    // Prepare everything before showing the scene.
    PrepareApartment();

    // Teleport immediately while the screen is black.
    TeleportPlayer(wakeSpawnPoint);

    Debug.Log("[CheckWho] Player placed at WakeSpawnPoint.");

    yield return new WaitForSeconds(
        blackScreenDuration
    );

    // First-person wake-up animation.
    yield return PlayFirstPersonWake();

    Debug.Log("[CheckWho] Wake-up cinematic finished.");

    DialogueCameraSystem previousCameraSystem =
        dialogueManager.currentCameraSystem;

    // Monologue without cinematic camera switching.
    dialogueManager.currentCameraSystem = null;

    dialogueManager.StartDialogue(wakeMonologue);

    while (dialogueManager.IsDialogueActive())
    {
        yield return null;
    }

    // Wait until the dialogue UI disappears.
    while (dialogueManager.dialoguePanel != null &&
           dialogueManager.dialoguePanel.activeInHierarchy)
    {
        yield return null;
    }

    dialogueManager.currentCameraSystem =
        previousCameraSystem;

    Debug.Log("[CheckWho] Wake-up monologue completed.");

    // Lester is waiting behind the entrance door.
    SpawnLester();

    waitingForKnock = false;
    readyForInteraction = true;

    // Activate the quest in DanielDream.
    if (!manager.ActivateQuestByID(questID, true))
    {
        Debug.LogError(
            "[CheckWho] Quest not found: " + questID
        );

        UnlockPlayer();
        yield break;
    }

    SetDoorHighlight(true);

    UnlockPlayer();

    Debug.Log("[CheckWho] Quest activated: " + questID);

    // Knock immediately after the monologue.
    PlayKnock();
}
    private void PrepareApartment()
    {
        if (nightSkybox != null)
        {
            RenderSettings.skybox = nightSkybox;
            DynamicGI.UpdateEnvironment();
        }

        if (enableAtNight != null)
        {
            foreach (GameObject go in enableAtNight)
            {
                if (go != null)
                    go.SetActive(true);
            }
        }

        if (disableAtNight != null)
        {
            foreach (GameObject go in disableAtNight)
            {
                if (go != null)
                    go.SetActive(false);
            }
        }

        // Remove the broken entrance door.
        if (brokenDoorObjects != null)
        {
            foreach (GameObject door in brokenDoorObjects)
            {
                if (door != null)
                    door.SetActive(false);
            }
        }

        // Restore the normal entrance door.
        entranceDoor.gameObject.SetActive(true);

        entranceDoor.SetClosedImmediately();

        Debug.Log("[CheckWho] Normal entrance door restored.");

        lesterAtDanielDoor.SetActive(false);

        danielModel.SetActive(false);

        SetDoorHighlight(false);
    }

    private void TeleportPlayer(Transform target)
    {
        cc.enabled = false;

        player.transform.SetPositionAndRotation(
            target.position,
            Quaternion.Euler(0f, target.eulerAngles.y, 0f)
        );

        player.SetRotation(target.eulerAngles.y, 0f);

        player.ResetMovementVelocity();

        Physics.SyncTransforms();

        cc.enabled = true;
    }

    private void SpawnLester()
    {
        lesterAtDanielDoor.transform.SetPositionAndRotation(
            lesterStandPoint.position,
            lesterStandPoint.rotation
        );

        lesterAtDanielDoor.SetActive(true);

        lesterAnimator.SetBool("Talk", false);
    }

    public bool TryInteract()
    {
        // Before this story sequence, the old door
        // interaction must continue to work normally.
        if (!introStarted)
            return false;

        // After the quest, return ownership to the old door.
        if (finished)
            return true;

        // Prevent opening before the knock.
        if (waitingForKnock ||
            !readyForInteraction ||
            dialogueStarted)
        {
            return true;
        }

        if (QuestManagerV2.Instance == null ||
            !QuestManagerV2.Instance.IsQuestActive(questID))
        {
            return true;
        }

        if (dialogueManager.IsDialogueActive())
            return true;

        dialogueStarted = true;

        StartCoroutine(DoorDialogueRoutine());

        return true;
    }

    private IEnumerator DoorDialogueRoutine()
    {
        LockPlayer();

        SetDoorHighlight(false);

        DialogueCameraSystem previousCameraSystem =
            dialogueManager.currentCameraSystem;

        // Use the Lester model standing at Daniel's door,
        // rather than the original Lester in Apartment 307.
        dialogueManager.SetTemporaryLester(
            lesterAtDanielDoor.transform,
            lesterAnimator
        );

        // PHASE 1:
        // Closed door, first-person camera.
        dialogueManager.currentCameraSystem = null;

        dialogueManager.StartDialogue(throughDoorDialogue);

        while (dialogueManager.IsDialogueActive())
        {
            yield return null;
        }

        // PHASE 2:
        // Open the existing entrance door.
        yield return entranceDoor.OpenForCheckWhoDialogue();

        // Show Daniel's cinematic model.
        Vector3 oldDanielPosition =
            danielModel.transform.position;

        Quaternion oldDanielRotation =
            danielModel.transform.rotation;

        bool oldDanielActive =
            danielModel.activeSelf;

        danielModel.transform.SetPositionAndRotation(
            danielStandPoint.position,
            danielStandPoint.rotation
        );

        danielModel.SetActive(true);
        CinematicPoseLock poseLock =
            danielModel.GetComponent<CinematicPoseLock>();

        if (poseLock == null)
            poseLock = danielModel.AddComponent<CinematicPoseLock>();

        poseLock.Begin(danielStandPoint);

        // PHASE 3:
        // Three cinematic angles.
        dialogueManager.currentCameraSystem =
            dialogueCameraSystem;

        dialogueCameraSystem.StartDialogue();

        dialogueManager.StartDialogue(mainDialogue);

        while (dialogueManager.IsDialogueActive())
        {
            yield return null;
        }

        // DialogueManager automatically ends its
        // DialogueCameraSystem when the final line finishes.
        dialogueManager.currentCameraSystem =
            previousCameraSystem;

        dialogueManager.RestoreOriginalLester();

        // Wait for the camera switch to gameplay.
        yield return new WaitForEndOfFrame();
        poseLock.End();
        danielModel.SetActive(false);

        danielModel.transform.SetPositionAndRotation(
            oldDanielPosition,
            oldDanielRotation
        );

        danielModel.SetActive(oldDanielActive);

        lesterAnimator.SetBool("Talk", false);

        // IMPORTANT:
        // Lester remains at Daniel's door.
        // The door remains open for Prove who you are.
        finished = true;
        readyForInteraction = false;

        UnlockPlayer();

        if (QuestManagerV2.Instance.IsGoalRequired(
                completionTargetID,
                GoalType.TalkToNPC))
        {
            QuestManagerV2.Instance.ProcessAction(
                completionTargetID,
                GoalType.TalkToNPC
            );

            Debug.Log(
                "[CheckWho] Completed. Starting Prove who you are."
            );
        }
        else
        {
            Debug.LogError(
                "[CheckWho] CHECK_WHO_COMPLETE is not configured!",
                this
            );
        }
    }

    private void SetDoorHighlight(bool available)
    {
        if (doorOutline == null)
            return;

        doorOutline.isBlocked = !available;

        if (!available)
            doorOutline.Hide();
    }

    private void PlayKnock()
    {
        if (knockEvent.IsNull)
        {
            Debug.LogWarning(
                "[CheckWho] Knock FMOD Event is not assigned.",
                this
            );

            return;
        }

        RuntimeManager.PlayOneShot(
            knockEvent,
            entranceDoor.transform.position
        );
    }

    private void LockPlayer()
    {
        Pause.canPause = false;

        player.SetCanMove(false);
        player.isCinematic = true;

        player.ResetMovementVelocity();
    }

    private void UnlockPlayer()
    {
        player.ResetMovementVelocity();

        player.isCinematic = false;
        player.SetCanMove(true);

        Pause.canPause = true;
    }

    public void PrepareDebugCheckpoint()
    {
        if (introStarted || finished)
            return;

        if (!ReferencesReady())
            return;

        introStarted = true;

        PrepareApartment();

        SpawnLester();

        readyForInteraction = true;

        cameraFade.SetFadeAlpha(0f);
        cameraFade.SetFadeImageActive(false);

        SetDoorHighlight(true);

        UnlockPlayer();

        Debug.Log(
            "[CheckWho] Debug checkpoint ready.",
            this
        );
    }
}
