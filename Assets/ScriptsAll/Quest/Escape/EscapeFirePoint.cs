using UnityEngine;

public sealed class EscapeFirePoint : MonoBehaviour
{
    [Header("Fire timing")]
    [SerializeField] private float ignitionDelay = 0f;
    [SerializeField] private float smallDuration = 5f;
    [SerializeField] private float mediumDuration = 5f;

    [Header("Fire size")]
    [SerializeField] private float smallScale = 0.4f;
    [SerializeField] private float mediumScale = 0.7f;
    [SerializeField] private float largeScale = 1f;

    [SerializeField] private Transform visualRoot;

    [Header("Colliders")]
    [SerializeField] private BoxCollider damageZone;
    [SerializeField] private BoxCollider blockingCollider;
    [SerializeField] private bool blocksPassage;

    private Vector3 originalScale;
    private ParticleSystem[] particles;

    private bool initialized;
    private int currentStage = -1;
    private float effectiveIgnitionDelay;

    public int CurrentStage => currentStage;

    public int CurrentDamage
    {
        get
        {
            switch (currentStage)
            {
                case 1: return 17;
                case 2: return 25;
                case 3: return 50;
                default: return 0;
            }
        }
    }

    private void Initialize()
    {
        if (initialized)
            return;

        if (visualRoot == null)
            visualRoot = transform;

        originalScale = visualRoot.localScale;

        particles =
            visualRoot.GetComponentsInChildren<
                ParticleSystem>(true);

        foreach (ParticleSystem ps in particles)
        {
            var main = ps.main;
            main.scalingMode =
                ParticleSystemScalingMode.Hierarchy;
        }

        effectiveIgnitionDelay = ignitionDelay;
        initialized = true;
    }

    public void IgniteForCutscene()
    {
        Initialize();

        if (currentStage > 0 &&
            gameObject.activeInHierarchy)
            return;

        SetScale(smallScale);
        SetStage(1);
    }

    public void BeginGameplay(bool preserveExistingFire)
    {
        Initialize();

        if (preserveExistingFire &&
            currentStage > 0 &&
            gameObject.activeInHierarchy)
        {
            effectiveIgnitionDelay = 0f;
            return;
        }

        effectiveIgnitionDelay = ignitionDelay;

        ResetFire();
    }

    public void ResetFire()
    {
        Initialize();

        currentStage = -1;
        SetStage(0);
    }

    public void UpdateFire(float elapsedTime)
    {
        Initialize();

        float localTime =
            elapsedTime - effectiveIgnitionDelay;

        if (localTime < 0f)
        {
            SetStage(0);
            return;
        }

        float smallTime =
            Mathf.Max(0.01f, smallDuration);

        float mediumTime =
            Mathf.Max(0.01f, mediumDuration);

        if (localTime < smallTime)
        {
            SetStage(1);

            float t = localTime / smallTime;

            SetScale(Mathf.Lerp(
                smallScale,
                mediumScale,
                t
            ));
        }
        else if (localTime < smallTime + mediumTime)
        {
            SetStage(2);

            float t =
                (localTime - smallTime) / mediumTime;

            SetScale(Mathf.Lerp(
                mediumScale,
                largeScale,
                t
            ));
        }
        else
        {
            SetStage(3);
            SetScale(largeScale);
        }
    }

    private void SetScale(float scale)
    {
        visualRoot.localScale =
            originalScale * scale;
    }

    private void SetStage(int stage)
    {
        if (currentStage == stage)
            return;

        bool wasBurning = currentStage > 0;

        currentStage = stage;

        if (stage == 0)
        {
            if (damageZone != null)
                damageZone.enabled = false;

            if (blockingCollider != null)
                blockingCollider.enabled = false;

            foreach (ParticleSystem ps in particles)
            {
                ps.Stop(
                    false,
                    ParticleSystemStopBehavior
                        .StopEmittingAndClear
                );
            }

            visualRoot.localScale = originalScale;

            gameObject.SetActive(false);

            return;
        }

        gameObject.SetActive(true);

        if (damageZone != null)
            damageZone.enabled = true;

        if (blockingCollider != null)
        {
            blockingCollider.enabled = blocksPassage;
        }

        // Start particles ONLY when the fire ignites.
        // Do not clear or restart them between stages.
        if (!wasBurning)
        {
            foreach (ParticleSystem ps in particles)
            {
                if (ps.gameObject.activeInHierarchy)
                    ps.Play(false);
            }
        }

        Debug.Log(
            $"[EscapeFire] {name}: " +
            $"Stage {stage}, damage {CurrentDamage}",
            this
        );
    }

    public bool ContainsPlayer(Collider playerCollider)
    {
        if (currentStage <= 0 ||
            damageZone == null ||
            !damageZone.enabled ||
            !gameObject.activeInHierarchy ||
            playerCollider == null)
        {
            return false;
        }

        return Physics.ComputePenetration(
            damageZone,
            damageZone.transform.position,
            damageZone.transform.rotation,
            playerCollider,
            playerCollider.transform.position,
            playerCollider.transform.rotation,
            out _,
            out _
        );
    }
}
