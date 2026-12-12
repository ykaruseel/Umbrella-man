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

    [Header("Colliders")]
    [SerializeField] private BoxCollider damageZone;
    [SerializeField] private BoxCollider blockingCollider;
    [SerializeField] private bool blocksPassage;

    private Vector3 originalScale;
    private ParticleSystem[] particles;

    private bool initialized;
    private int currentStage = -1;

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

        originalScale = transform.localScale;

        particles =
            GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem ps in particles)
        {
            var main = ps.main;

            main.scalingMode =
                ParticleSystemScalingMode.Hierarchy;
        }

        initialized = true;
    }

    public void ResetFire()
    {
        Initialize();
        SetStage(0);
    }

    public void UpdateFire(float elapsedTime)
    {
        Initialize();

        float localTime = elapsedTime - ignitionDelay;

        if (localTime < 0f)
        {
            SetStage(0);
        }
        else if (localTime < smallDuration)
        {
            SetStage(1);
        }
        else if (localTime <
                 smallDuration + mediumDuration)
        {
            SetStage(2);
        }
        else
        {
            SetStage(3);
        }
    }

    private void SetStage(int stage)
    {
        if (currentStage == stage)
            return;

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

            transform.localScale = originalScale;

            gameObject.SetActive(false);

            return;
        }

        float scale = stage == 1
            ? smallScale
            : stage == 2
                ? mediumScale
                : largeScale;

        transform.localScale = originalScale * scale;

        gameObject.SetActive(true);

        if (damageZone != null)
            damageZone.enabled = true;

        if (blockingCollider != null)
        {
            blockingCollider.enabled =
                blocksPassage;
        }

        foreach (ParticleSystem ps in particles)
        {
            ps.Clear(false);
            ps.Play(false);
        }

        Debug.Log(
            $"[EscapeFire] {gameObject.name}: " +
            $"Stage {stage}, Damage {CurrentDamage}",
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