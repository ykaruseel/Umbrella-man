using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class BasementSmellTrigger : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField]
    private OldManQuestController oldManQuest;

    private bool wasTriggered;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (oldManQuest == null)
        {
            oldManQuest =
                FindFirstObjectByType<OldManQuestController>();
        }

        Debug.Log(
            "[BasementSmell] Trigger initialized.",
            this
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player != null)
        {
            Debug.Log(
                "[BasementSmell] Player entered trigger.",
                this
            );
        }

        TryActivate(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryActivate(other);
    }

    private void TryActivate(Collider other)
    {
        if (wasTriggered)
            return;

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player == null)
            return;

        if (QuestManagerV2.Instance == null)
            return;

        if (!QuestManagerV2.Instance.IsQuestActive("Q_OLD_MAN"))
            return;

        if (oldManQuest == null)
        {
            Debug.LogWarning(
                "[BasementSmell] OldManQuestController missing!",
                this
            );

            return;
        }

        wasTriggered = true;

        Debug.Log(
            "[BasementSmell] Activating kerosene comment.",
            this
        );

        oldManQuest.NotifyEnteredBasement();
    }
}