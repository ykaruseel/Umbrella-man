using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class EscapeQuestTrigger : MonoBehaviour
{
    public enum TriggerType
    {
        UmbrellaAppearance,
        Exit
    }

    [SerializeField]
    private EscapeQuestController escapeQuest;

    [SerializeField]
    private TriggerType triggerType;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryActivate(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryActivate(other);
    }

    private void TryActivate(Collider other)
    {
        if (escapeQuest == null ||
            !escapeQuest.IsRunning)
        {
            return;
        }

        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player == null)
            return;

        switch (triggerType)
        {
            case TriggerType.UmbrellaAppearance:

                escapeQuest.AppearUmbrellaMan();

                break;

            case TriggerType.Exit:

                escapeQuest.ReachExit();

                break;
        }
    }
}