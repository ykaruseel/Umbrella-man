using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class QuestManagerV2 : MonoBehaviour
{
    
    public static QuestManagerV2 Instance;

    public PlayerController playerController;
    public QuestUIV2 questUI;
    [SerializeField] private List<QuestData> questSequence;
    [SerializeField] private int currentQuestIndex = 0;

    [SerializeField] private EventReference questCompletedSound;

    [SerializeField]
    private bool autoStartQuestSequence = false;
    private bool sequenceStarted = false;

    private bool isAdvancingQuest = false;

    private void RequestQuestAdvance()
    {
        if (isAdvancingQuest)
            return;

        StartCoroutine(ActivateNextQuest());
    }
    private void UpdateQuestMusic(QuestData quest)
    {
        if (quest == null)
            return;

        if (MusicManager.Instance == null)
        {
            Debug.LogError("[QuestManagerV2] MusicManager not found.");
            return;
        }

        if (quest.questID == "Q_COLLECT_TRASH")
        {
            MusicManager.Instance.StartTrackAtState("Tommy", 1f);
        }

        if (quest.questID == "Q3")
        {
            MusicManager.Instance.StartTrackAtState("UMTheme", 0f);
        }
    }


    public void AdvanceCompletedQuest()
    {
        if (!sequenceStarted)
            return;

        if (currentQuestIndex >= questSequence.Count)
            return;

        QuestData current =
            questSequence[currentQuestIndex];

        if (!current.isCompleted)
            return;

        RequestQuestAdvance();
    }

    private void Awake()
    {
        Instance = this;

        InitializeQuests();

        if (autoStartQuestSequence)
        {
            StartQuestSequence();
        }
    }

    private void InitializeQuests()
    {
        if (questSequence == null)
            return;

        foreach (QuestData quest in questSequence)
        {
            if (quest != null)
                quest.Initialize(false);
        }
    }


    public void StartQuestSequence(bool showQuestUI = true)
    {
        if (sequenceStarted)
            return;

        if (questSequence == null ||
            questSequence.Count == 0)
            return;

        sequenceStarted = true;

        currentQuestIndex = 0;

        questSequence[currentQuestIndex].Initialize(true);
        ApplyQuestSceneState(
            questSequence[currentQuestIndex]
        );

        UpdateQuestMusic(questSequence[currentQuestIndex]);

        if (showQuestUI && questUI != null)
        {
            questUI.ShowNewQuest(
                questSequence[currentQuestIndex]
            );
        }
    }


    public bool IsGoalRequired(
    string id,
    GoalType type)
    {
        if (!sequenceStarted)
            return false;

        if (currentQuestIndex >= questSequence.Count)
            return false;

        QuestData current =
            questSequence[currentQuestIndex];

        return
            current.isActive &&
            current.type == type &&
            current.targetID.Contains(id);
    }

    public void ProcessAction(
    string id,
    GoalType type,
    bool deferQuestAdvance = false)
{
    if (!sequenceStarted)
        return;

    if (currentQuestIndex >= questSequence.Count)
        return;

    QuestData current =
        questSequence[currentQuestIndex];

    if (current.isActive &&
        current.type == type)
    {
        current.CheckTarget(id);

        questUI.UpdateProgressUI(current);

        if (current.isCompleted)
        {
            if (current.questID == "Q5")
            {
                    MusicManager.Instance.SetTrackState("UMTheme", 1f);
                }

            if (!deferQuestAdvance)
            {
                RequestQuestAdvance();
            }
        }
    }
}
    public bool IsQuestActive(string id)
    {
    if (!sequenceStarted)
        return false;

    if (currentQuestIndex < 0 ||
        currentQuestIndex >= questSequence.Count)
        return false;

    QuestData current =
        questSequence[currentQuestIndex];

    return
        current.isActive &&
        id == current.questID;
    }

  private IEnumerator ActivateNextQuest()
{
    isAdvancingQuest = true;

    yield return null;

    int completedQuestIndex = currentQuestIndex;

QuestData completedQuest =
    questSequence[completedQuestIndex];

bool failedIdentityQuest =
    completedQuest.questID == "Q_PROVE_IDENTITY";

// Особое визуальное завершение Prove Who You Are.
if (failedIdentityQuest && questUI != null)
{
    yield return questUI.ShowFailedQuestRoutine(
        completedQuest
    );
}

currentQuestIndex++;

if (currentQuestIndex >= questSequence.Count)
{
    isAdvancingQuest = false;
    yield break;
}

QuestData nextQuest =
    questSequence[currentQuestIndex];

nextQuest.isActive = true;
bool internalGramophoneStep =
    (completedQuest.questID == "Q6" &&
     nextQuest.questID == "Q7") ||

    (completedQuest.questID == "Q7" &&
     nextQuest.questID == "Q8") ||

    (completedQuest.questID == "Q8" &&
     nextQuest.questID == "Q9");


ApplyQuestSceneState(nextQuest);

if (!failedIdentityQuest &&
    !internalGramophoneStep &&
    !questCompletedSound.IsNull)
{
    RuntimeManager.PlayOneShot(
        questCompletedSound
    );
}

if (questUI != null)
{
    if (failedIdentityQuest ||
    internalGramophoneStep ||
    nextQuest.questID == "Q_CHECK_WHO" ||
    nextQuest.questID == "Q_PROVE_IDENTITY")
{
    questUI.ShowNewQuest(nextQuest);
}
    else
    {
        StartCoroutine(
            questUI.CompleteAndSwitchRoutine(
                completedQuest,
                nextQuest
            )
        );
    }
}

    switch (nextQuest.questID)
    {
        case "Q_PHONE":
        {
            OptionalPhoneQuestController phone =
                FindFirstObjectByType<
                    OptionalPhoneQuestController>();

            if (phone != null)
            {
                phone.BeginAfterWake();
            }
            else
            {
                Debug.LogError(
                    "[QuestManagerV2] Phone controller not found!"
                );
            }

            break;
        }

        case "Q2":
        {
            // Lester becomes available after the phone quest.
            if (QuestEvents.Instance != null &&
                QuestEvents.Instance.lesterDoor != null)
            {
                DoorOutline outline =
                    QuestEvents.Instance.lesterDoor
                        .GetComponent<DoorOutline>();

                if (outline != null)
                    outline.enabled = true;
            }

            break;
        }

        case "Q3":
            StartCoroutine(
                QuestEvents.Instance.QuestEvent3()
            );
            break;

        case "Q5":
            QuestEvents.Instance.QuestEvent5();
            break;

            case "Q7":
                MusicManager.Instance.StopTrack("UMTheme", false);
                GramophoneRotation.GramophoneIsPlaying = true;
                QuestEvents.Instance.QuestEvent7();
                break;

            case "Q9":
                MusicManager.Instance.StartTrackAtState("UMTheme", 4f);

                StartCoroutine(
                QuestEvents.Instance.QuestEvent9()
            );
            break;

        case "Q10":
                MusicManager.Instance.SetTrackState("UMTheme", 3f);

                StartCoroutine(
                QuestEvents.Instance.QuestEvent10()
            );
            break;

        case "Q11":
                MusicManager.Instance.StopTrack("UMTheme", false);

                StartCoroutine(
                QuestEvents.Instance.QuestEvent11()
            );
            break;
    }

    isAdvancingQuest = false;
}

    public void SetCurrentQuestText(string text)
    {
        if (questUI != null)
        {
            questUI.SetQuestText(
                text,
                true
            );
        }
    }


    public void RefreshCurrentQuestUI()
    {
        if (!sequenceStarted)
            return;

        if (currentQuestIndex < 0 ||
            currentQuestIndex >= questSequence.Count)
            return;

        if (questUI != null)
        {
            questUI.UpdateProgressUI(
                questSequence[currentQuestIndex]
            );
        }
    }

    public int GetCurrentQuest()
    {
        return currentQuestIndex;
    }

    public List<string> GetCompletedGoals()
    {
        if (currentQuestIndex < questSequence.Count)
        {
            return questSequence[currentQuestIndex].GetCompletedTargetsList();
        }
        return new List<string>();
    }

    public void SetQuestFromLoad(int index, List<string> completedGoals)
    {
        sequenceStarted = true;
        isAdvancingQuest = false;
        currentQuestIndex = index;

        for (int i = 0; i < questSequence.Count; i++)
        {
            questSequence[i].Initialize(i == currentQuestIndex);
        }

        if (currentQuestIndex < questSequence.Count)
        {
            UpdateQuestMusic(questSequence[currentQuestIndex]);
            ApplyQuestSceneState(
                questSequence[currentQuestIndex]
            );

            questSequence[currentQuestIndex].RestoreProgress(completedGoals);
            questUI.ShowNewQuest(questSequence[currentQuestIndex]);
        }
    }

    public bool ActivateQuestByID(
    string questID,
    bool showQuestUI = false)
    {
        if (questSequence == null ||
            questSequence.Count == 0)
        {
            return false;
        }

        int index = questSequence.FindIndex(
            quest =>
                quest != null &&
                quest.questID == questID
        );

        if (index < 0)
        {
            Debug.LogError(
                $"[QuestManagerV2] Quest '{questID}' " +
                "was not found in Quest Sequence."
            );

            return false;
        }

        sequenceStarted = true;
        isAdvancingQuest = false;
        currentQuestIndex = index;

        for (int i = 0; i < questSequence.Count; i++)
        {
            if (questSequence[i] != null)
            {
                questSequence[i].Initialize(
                    i == currentQuestIndex
                );
            }
        }

        UpdateQuestMusic(questSequence[currentQuestIndex]);
        ApplyQuestSceneState(
    questSequence[currentQuestIndex]
);

        if (questUI != null)
        {
            if (showQuestUI)
            {
                questUI.ShowNewQuest(
                    questSequence[currentQuestIndex]
                );
            }
            else
            {
                questUI.SetQuestText(
                    questSequence[currentQuestIndex]
                        .GetTitleWithProgress(),
                    false
                );
            }
        }

        Debug.Log(
            $"[QuestManagerV2] Activated quest: " +
            $"{questSequence[currentQuestIndex].questID}"
        );

        return true;
    }

    // Add INSIDE the QuestManagerV2 class (before its final closing brace).
// This is DEV ONLY. It completes QuestData targets through the existing ProcessAction path.
// It does not simulate physical scene effects or quest-specific cutscenes.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
public bool DebugCompleteCurrentQuest()
{
    if (!sequenceStarted || isAdvancingQuest ||
        questSequence == null || currentQuestIndex < 0 ||
        currentQuestIndex >= questSequence.Count)
        return false;

    QuestData quest = questSequence[currentQuestIndex];
    if (quest == null || !quest.isActive || quest.targetID == null ||
        quest.targetID.Count == 0)
        return false;

    foreach (string target in new List<string>(quest.targetID))
        ProcessAction(target, quest.type, true);

    if (!quest.isCompleted)
    {
        Debug.LogWarning("[QuestDebug] Quest was not completed; check target count / requiredAmount.");
        return false;
    }

    AdvanceCompletedQuest(); // Normal next-quest UI and ActivateNextQuest path.
    Debug.Log("[QuestDebug] Fast-completed " + quest.questID +
              ". Visual and world-state events may be missing!");
    return true;
}
#endif



private void ApplyQuestSceneState(QuestData quest)
{
    if (quest == null)
        return;
    if (QuestEvents.Instance != null)
{
    QuestEvents.Instance
        .SetItemCollectionBasementRestriction(
            quest.questID == "Q5"
        );
}

    if (quest.questID == "Q_OLD_MAN" || quest.questID == "Q_ESCAPE")
    {
        if (QuestEvents.Instance != null)
        {
            QuestEvents.Instance.OpenBasementForOldMan();
        }
        else
        {
            Debug.LogWarning(
                "[QuestManagerV2] QuestEvents not found."
            );
        }
    }
}

}