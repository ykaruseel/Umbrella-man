using UnityEngine;
using System.Collections;
using FMODUnity;

[DisallowMultipleComponent]
public class NPC_Dialogue : MonoBehaviour
{
    public DialogueLine[] dialogueLines;
    public GameObject interactionPrompt;

    [Header("FMOD")]
    [SerializeField] private EventReference knockSound;

    private DialogueManager dialogueManager;
    private QuestManager questManager;
    private PlayerController playerController;
    private bool dialogueTriggered;
    private string npcID;

    [Header("Demo transition")]
    [SerializeField] private bool endDemoAfterLester = true;
    [Header("Lester scene (only assign on Lester NPC)")]
    [SerializeField] private LesterDoor lesterDoorToClose;

    private void Start()
    {
        npcID = gameObject.name;
        dialogueManager = FindFirstObjectByType<DialogueManager>();
        questManager = QuestManager.instance;
        playerController = FindFirstObjectByType<PlayerController>();
    }

    public void PlayKnock()
    {
        if (!knockSound.IsNull)
            RuntimeManager.PlayOneShotAttached(knockSound, gameObject);
    }

    public void TriggerDialogue()
    {

        if (string.IsNullOrEmpty(npcID))
            npcID = gameObject.name;

        QuestManagerV2 qm = QuestManagerV2.Instance;

        bool q2Active = qm != null &&
            qm.IsQuestActive("Q2");

        bool goalRequired = qm != null &&
            qm.IsGoalRequired(npcID, GoalType.TalkToNPC);

        Debug.Log(
            $"[NPC_Dialogue] Object: {gameObject.name}, " +
            $"NPC ID: {npcID}, " +
            $"Q2 active: {q2Active}, " +
            $"Goal required: {goalRequired}, " +
            $"Already triggered: {dialogueTriggered}, " +
            $"Lines: {(dialogueLines == null ? 0 : dialogueLines.Length)}",
            this
        );

        if (QuestManagerV2.Instance == null ||
            !QuestManagerV2.Instance.IsGoalRequired(npcID, GoalType.TalkToNPC) ||
            dialogueTriggered)
            return;

        if (dialogueManager == null) dialogueManager = FindFirstObjectByType<DialogueManager>();
        if (dialogueManager == null) return;
        if (dialogueLines == null || dialogueLines.Length == 0)
{
    Debug.LogError(
        "[NPC_Dialogue] No dialogue lines assigned!",
        this
    );

    return;
}
        dialogueTriggered = true;
        if (questManager != null)
            questManager.SendMessage("StopMusicForDialogue", SendMessageOptions.DontRequireReceiver);
        if (playerController != null) playerController.SetCanMove(false);
        dialogueManager.StartDialogue(dialogueLines);
        StartCoroutine(HandleDialogueSequence());
    }

    private IEnumerator HandleDialogueSequence()
    {
        while (dialogueManager != null && dialogueManager.IsDialogueActive())
            yield return null;

        QuestManagerV2 manager = QuestManagerV2.Instance;
        bool isFinalLesterDialogue = manager != null &&
            manager.IsQuestActive("Q2") &&
            manager.IsGoalRequired(npcID, GoalType.TalkToNPC);

        // CLOSE FIRST. Only then complete Q2 / let the player walk again.
        if (isFinalLesterDialogue)
        {
            LesterDoor door = lesterDoorToClose;
            if (door == null) door = FindFirstObjectByType<LesterDoor>();
            if (door != null)
                yield return StartCoroutine(door.CloseAfterDialogue());
            else
                Debug.LogWarning("[NPC_Dialogue] LesterDoor missing; cannot close his door.", this);
        }

        if (manager != null && manager.IsGoalRequired(npcID, GoalType.TalkToNPC))
            manager.ProcessAction(npcID, GoalType.TalkToNPC);

        if (isFinalLesterDialogue && endDemoAfterLester)
        {
            if (QuestEvents.Instance != null)
                yield return StartCoroutine(QuestEvents.Instance.FinishDemoAfterLester());
            yield break;
        }

        if (playerController != null)
        {
            // Legacy LesterDoor disabled CharacterController; restore if a scene does too.
            CharacterController cc = playerController.GetComponent<CharacterController>();
            if (cc != null && !cc.enabled) cc.enabled = true;
            playerController.isCinematic = false;
            playerController.SetCanMove(true);
        }

        if (isFinalLesterDialogue)
        {
            Pause.canPause = true;
            yield break;
        }

        // Preserve old prototype behaviour for non-Lester NPCs.
        if (questManager != null)
        {
            questManager.UpdateQuestProgress("door", ObjectiveType.Interact);
            questManager.ForceUpdateQuestText("Follow the light");
        }
    }
}
