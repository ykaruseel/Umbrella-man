using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using FMODUnity;

public sealed class ProveIdentityController : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField]
    private string questID = "Q_PROVE_IDENTITY";

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private ObjectInteraction interaction;
    [SerializeField] private Transform lester;
    [SerializeField] private Transform deliveryPoint;


    [SerializeField]
    private IdentityProofItem[] proofs;

    [Header("Apartment restriction")]
    [SerializeField] private GameObject exitBlocker;

    [Header("Transformation")]
    [SerializeField]
    private float transformationDistance = 1.8f;

    [SerializeField]
    private float materialChangeDelay = 0.45f;

    [SerializeField]
    private float transformationDuration = 1.2f;

    [SerializeField]
    private ParticleSystem transformationVfx;

    [SerializeField]
    private EventReference transformationSound;

    [Header("Final sequence")]
    [SerializeField]
    private UnityEvent onAllTransformed;

    private bool initialized;
    private bool busy;
    private bool allTransformed;

    private bool QuestActive =>
        QuestManagerV2.Instance != null &&
        QuestManagerV2.Instance.IsQuestActive(questID);

    private void Start()
    {
        foreach (IdentityProofItem proof in proofs)
        {
            if (proof != null)
                proof.SetAvailable(false);
        }

        if (exitBlocker != null)
            exitBlocker.SetActive(false);
    }

    private void Update()
{
    if (!QuestActive)
        return;

    if (!initialized)
        InitializeQuest();

    if (busy || allTransformed || Pause.isPaused)
        return;

    IdentityProofItem held = GetHeldProof();

    // Игрок должен держать один из нужных предметов.
    if (held == null ||
        held.IsTransformed ||
        !IsRegistered(held))
    {
        return;
    }

    // Лестер должен присутствовать у двери.
    if (lester == null ||
        !lester.gameObject.activeInHierarchy)
    {
        return;
    }

    if (deliveryPoint == null)
        return;

    // Проверяем расстояние до точки внутри квартиры.
    Vector3 offset =
        player.transform.position - deliveryPoint.position;

    // Высота игрока не влияет на проверку.
    offset.y = 0f;

    float distance = offset.magnitude;

    if (distance <= transformationDistance)
    {
        Debug.Log(
            "[ProveIdentity] Transformation started: " +
            held.TargetID
        );

        StartCoroutine(TransformRoutine(held));
    }
}
    private void InitializeQuest()
    {
        initialized = true;

        var completed =
            QuestManagerV2.Instance.GetCompletedGoals();

        foreach (IdentityProofItem proof in proofs)
        {
            if (proof == null)
                continue;

            if (completed.Contains(proof.TargetID))
                proof.TransformItem();
            else
                proof.SetAvailable(true);
        }

        if (exitBlocker != null)
            exitBlocker.SetActive(true);

        QuestManagerV2.Instance.RefreshCurrentQuestUI();

        Debug.Log("[ProveIdentity] Quest initialized.");

        CheckAllTransformed();
    }

    public bool TryHandleInteraction(Collider hit)
    {
        if (!QuestActive)
            return false;

        if (busy)
            return true;

        // Press E to drop the carried object.
        if (interaction.IsHoldingObject())
        {
            DropHeldProof();
            return true;
        }

        if (hit == null || allTransformed)
            return true;

        IdentityProofItem proof =
            hit.GetComponentInParent<IdentityProofItem>();

        if (proof == null ||
            !IsRegistered(proof) ||
            proof.IsTransformed)
        {
            return true;
        }

        if (!proof.CanTransform())
        {
            Debug.LogError(
                "[ProveIdentity] Materials not assigned: " +
                proof.name
            );

            return true;
        }

        proof.SetAvailable(false);

        interaction.PickupObject(proof.gameObject);

        proof.SetCarried(true);

        Debug.Log("[ProveIdentity] Picked up: " + proof.TargetID);

        return true;
    }

    public void DropHeldProof()
    {
        if (!interaction.IsHoldingObject())
            return;

        IdentityProofItem held = GetHeldProof();

        if (held != null)
            held.SetCarried(false);

        interaction.DropObject();

        if (held != null &&
            !held.IsTransformed &&
            QuestActive)
        {
            held.SetAvailable(true);
        }
    }

    private IdentityProofItem GetHeldProof()
    {
        GameObject held = interaction.GetHeldObject();

        return held != null
            ? held.GetComponent<IdentityProofItem>()
            : null;
    }

    private bool IsRegistered(IdentityProofItem proof)
    {
        foreach (IdentityProofItem item in proofs)
        {
            if (item == proof)
                return true;
        }

        return false;
    }

    private IEnumerator TransformRoutine(
        IdentityProofItem proof)
    {
        busy = true;

        bool previousCanPause = Pause.canPause;

        Pause.canPause = false;
        player.SetCanMove(false);
        player.isCinematic = true;
        player.ResetMovementVelocity();

        proof.SetAvailable(false);

        ParticleSystem effect = null;

        if (transformationVfx != null)
        {
            effect = Instantiate(
                transformationVfx,
                proof.VfxPoint.position,
                proof.VfxPoint.rotation,
                proof.VfxPoint
            );

            effect.Play();
        }

        if (!transformationSound.IsNull)
        {
            RuntimeManager.PlayOneShotAttached(
                transformationSound,
                proof.gameObject
            );
        }

        float delay = Mathf.Max(0f, materialChangeDelay);

        yield return new WaitForSeconds(delay);

        QuestManagerV2 manager =
            QuestManagerV2.Instance;

        if (!manager.IsGoalRequired(
        proof.TargetID,
        GoalType.ReachPoint))
{
    Debug.LogError(
        "[ProveIdentity] Quest target not found: " +
        proof.TargetID
    );
}
else if (proof.TransformItem())
{
    manager.ProcessAction(
        proof.TargetID,
        GoalType.ReachPoint
    );

    Debug.Log(
        "[ProveIdentity] Objective completed: " +
        proof.TargetID
    );
}

        yield return new WaitForSeconds(
            Mathf.Max(
                0f,
                transformationDuration - delay
            )
        );

        if (effect != null)
        {
            effect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );

            Destroy(effect.gameObject, 2f);
        }

        player.ResetMovementVelocity();
        player.isCinematic = false;
        player.SetCanMove(true);

        Pause.canPause = previousCanPause;

        busy = false;

        CheckAllTransformed();
    }

    private void CheckAllTransformed()
    {
        if (allTransformed || proofs.Length != 4)
            return;

        foreach (IdentityProofItem proof in proofs)
        {
            if (proof == null || !proof.IsTransformed)
                return;
        }

        allTransformed = true;

        Debug.Log("[ProveIdentity] All proofs transformed.");

        onAllTransformed?.Invoke();
    }

    public void ReleaseExit()
    {
        if (exitBlocker != null)
            exitBlocker.SetActive(false);
    }

    private void OnDrawGizmosSelected()
{
    if (deliveryPoint == null)
        return;

    Gizmos.color = Color.yellow;

    Gizmos.DrawWireSphere(
        deliveryPoint.position,
        transformationDistance
    );

    Gizmos.DrawSphere(
        deliveryPoint.position,
        0.08f
    );
}

}