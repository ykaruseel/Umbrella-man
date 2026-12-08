using FMODUnity;
using FMOD.Studio;
using System.Collections;
using UnityEngine;

// Opens the Lester door without teleporting/ungrounding the real player.
// Closing is called by NPC_Dialogue before it completes Q2 and unlocks controls.
public class LesterDoor : MonoBehaviour
{
    public PlayerController player;
    public Transform retreatPoint; // Legacy field: intentionally UNUSED (unsafe when below floor).
    [SerializeField] private Transform door;

    [Header("FMOD")]
    [SerializeField] private EventReference knockSound;
    [SerializeField] private EventReference doorSoundEvent;

    [SerializeField] private NPC_Dialogue lester;
    [Header("Dialogue Cameras")]
    public DialogueCameraSystem cameraSystem;

    [Header("Door Movement")]
    [SerializeField, Min(0.1f)] private float doorOpenTime = 1f;
    [SerializeField, Min(0.1f)] private float doorCloseTime = 1f;
    [SerializeField, Min(0f)] private float waitBeforeOpen = 2f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool sequenceStarted;
    private bool doorOpened;
    private GameObject danielModel;
    private bool danielOriginalActive;
    [Header("Daniel position during Lester dialogue")]
    [SerializeField] private Transform danielStandPoint;

    private Vector3 danielOriginalPosition;
    private Quaternion danielOriginalRotation;
    private bool danielPoseSaved;
    private DialogueManager currentDialogue;
    private DialogueCameraSystem previousCameraSystem;

    public void Interact()
    {
        if (sequenceStarted || player == null || door == null || lester == null) return;
        if (QuestManagerV2.Instance == null || !QuestManagerV2.Instance.IsQuestActive("Q2")) return;

        OptionalPhoneQuestController phone = FindFirstObjectByType<OptionalPhoneQuestController>();
        if (phone != null) phone.CancelIfUnanswered();

        sequenceStarted = true;
        gameObject.tag = "Untagged";
        closedRotation = door.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, -90f, 0f);
        StartCoroutine(OpenDoor());
    }

    private IEnumerator OpenDoor()
    {
        player.SetCanMove(false);
        player.isCinematic = true;
        // CRITICAL: Leave CharacterController enabled and DO NOT move to retreatPoint.
        // That legacy move can place the player under the corridor floor.

        PlayKnock();
        yield return new WaitForSeconds(waitBeforeOpen);
        yield return RotateDoor(closedRotation, openRotation, doorOpenTime, true);
        doorOpened = true;

        if (cameraSystem != null)
        {
            currentDialogue = FindFirstObjectByType<DialogueManager>();
            if (currentDialogue != null)
            {
                previousCameraSystem = currentDialogue.currentCameraSystem;
                currentDialogue.currentCameraSystem = cameraSystem;
            }
            cameraSystem.StartDialogue();
        }

        
if (QuestEvents.Instance != null)
{
    danielModel = QuestEvents.Instance.DanielsModel;

    if (danielModel != null &&
        danielModel != player.gameObject)
    {
        danielOriginalActive = danielModel.activeSelf;

        danielOriginalPosition =
            danielModel.transform.position;

        danielOriginalRotation =
            danielModel.transform.rotation;

        danielPoseSaved = true;

        if (danielStandPoint != null)
        {
            danielModel.transform.SetPositionAndRotation(
                danielStandPoint.position,
                danielStandPoint.rotation
            );
        }
        else
        {
            Debug.LogWarning(
                "[LesterDoor] Daniel Stand Point missing.",
                this
            );
        }

        danielModel.SetActive(true);
    }
}


Debug.Log(
    "[LesterDoor] Starting dialogue with: " +
    lester.gameObject.name,
    this
);

lester.TriggerDialogue();

DialogueManager dm = currentDialogue != null
    ? currentDialogue
    : FindFirstObjectByType<DialogueManager>();

if (dm == null || !dm.IsDialogueActive())
{
    Debug.LogError(
        "[LesterDoor] Dialogue FAILED to start! " +
        "Restoring controls.",
        this
    );

    if (cameraSystem != null)
        cameraSystem.EndDialogue();

    yield return StartCoroutine(CloseAfterDialogue());

    player.isCinematic = false;
    player.SetCanMove(true);

    gameObject.tag = "LesterDoor";
    sequenceStarted = false;

    yield break;
}

Debug.Log(
    "[LesterDoor] Dialogue started successfully.",
    this
);


    }

    // Called only after DialogueManager.IsDialogueActive() becomes false.
    public IEnumerator CloseAfterDialogue()
    {
        if (!sequenceStarted || !doorOpened) yield break;
        if (currentDialogue != null) currentDialogue.currentCameraSystem = previousCameraSystem;

        yield return RotateDoor(door.localRotation, closedRotation, doorCloseTime, false);
        door.localRotation = closedRotation;
        doorOpened = false;

        
        if (danielModel != null &&
            danielModel != player.gameObject &&
            danielPoseSaved)
        {
            danielModel.SetActive(false);

            danielModel.transform.SetPositionAndRotation(
                danielOriginalPosition,
                danielOriginalRotation
            );

            danielModel.SetActive(danielOriginalActive);
            danielPoseSaved = false;
        }


        Debug.Log("[LesterDoor] Door closed; safe to complete Q2 and restore movement.", this);
    }

    private void PlayKnock()
    {
        if (!knockSound.IsNull)
            RuntimeManager.PlayOneShotAttached(knockSound, gameObject);
    }

    private IEnumerator RotateDoor(Quaternion from, Quaternion to, float duration, bool opening)
    {
        EventInstance instance = default;
        if (!doorSoundEvent.IsNull)
        {
            instance = RuntimeManager.CreateInstance(doorSoundEvent);
            RuntimeManager.AttachInstanceToGameObject(instance, door);
            instance.setParameterByName("Door", opening ? 1f : 0f);
            instance.start();
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            door.localRotation = Quaternion.Slerp(from, to, a);
            yield return null;
        }
        door.localRotation = to;

        if (instance.isValid())
        {
            instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            instance.release();
        }
    }
}
