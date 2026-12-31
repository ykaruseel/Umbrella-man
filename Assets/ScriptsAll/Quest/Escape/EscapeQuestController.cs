using System.Collections;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed class EscapeQuestController : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField] private string questID = "Q_ESCAPE";
    [SerializeField] private string completionTargetID =
        "ESCAPE_COMPLETE";

    [Header("Player")]
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private CameraFade cameraFade;

    [Header("Existing basement fire")]
    [SerializeField] private OldManQuestController oldManQuest;
    [SerializeField] private EscapeFirePoint[] firePoints;
    [SerializeField] private StudioEventEmitter fireLoopEmitter;

    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float damageInterval = 2.5f;
    [SerializeField] private float invulnerabilityTime = 1f;
    [SerializeField] private float deathDelay = 1.5f;

    [Header("Optional HP text")]
    [SerializeField] private TMP_Text healthText;

    [Header("Existing Umbrella Man")]
    [SerializeField] private GameObject umbrellaMan;
    [SerializeField] private Transform umbrellaLookTarget;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private LayerMask sightBlockingLayers;
    [SerializeField] private float viewDistance = 15f;

    [Header("Post processing")]
    [SerializeField] private Volume escapeVolume;

    [SerializeField]
private PostProcessingController firePostProcessing;

[SerializeField]
private PostProcessingPreset firePreset;

[SerializeField]
private Volume fearVolume;

[SerializeField]
private PostProcessingController fearPostProcessing;

[SerializeField]
private PostProcessingPreset fearPreset;

[Header("Fire Effect")]
[SerializeField] private float fireBlendDuration = 2.5f;

[Range(0f, 1f)]
[SerializeField] private float initialFireWeight = 0.65f;

[Header("Fear Effect")]
[SerializeField] private float fearAttackDuration = 0.35f;

[SerializeField] private float fearReleaseDuration = 0.8f;

[SerializeField] private float fearMinimumHold = 0.6f;

[SerializeField] private float fearSoundCooldown = 2f;

[Range(0f, 1f)]
[SerializeField] private float fearMaxWeight = 1f;

[Range(5f, 80f)]
[SerializeField] private float fearViewAngle = 30f;

private bool lookingAtUmbrella;

private float lastFearSoundTime;


    [SerializeField] private Color orangeTint =
        new Color(0.94f, 0.70f, 0.53f);

    [SerializeField] private float dizzinessDuration = 45f;

    [Header("Final animation")]
    [SerializeField] private float collapseDuration = 3f;
    [SerializeField] private float collapsePitch = 65f;
    [SerializeField] private float collapseDrop = 0.7f;

    [Header("Optional FMOD events")]
    [SerializeField] private EventReference damageSound;
    [SerializeField] private EventReference deathSound;
    [SerializeField] private EventReference umbrellaSound;

        [Header("Damage feedback")]
    [SerializeField] private HitEffect hitEffect;

    [Header("Next story scene")]
    [SerializeField]
    private string nextSceneName = "DanielDream";

    private CharacterController cc;


    private bool started;
    private bool running;
    private bool previousCanPause;

    private bool umbrellaAppeared;
    private bool umbrellaSeen;

    private int health;
    private float elapsed;
    private float nextDamageTime;
    private float fearUntil;

    private Vector3 originalCameraPosition;

    public bool IsRunning =>
        running && IsQuestActive() && !Pause.isPaused;

    public int CurrentHealth => health;

    private bool IsQuestActive()
    {
        return QuestManagerV2.Instance != null &&
            QuestManagerV2.Instance.IsQuestActive(questID);
    }

    private void Awake()
    {
        if (player == null)
        {
            player =
                FindFirstObjectByType<PlayerController>();
        }

        if (player != null)
            cc = player.GetComponent<CharacterController>();

        if (escapeVolume != null)
            escapeVolume.weight = 0f;

        if (fearVolume != null)
            fearVolume.weight = 0f;

        if (healthText != null)
            healthText.gameObject.SetActive(false);

        // Do NOT disable existing basement fire here.
        // OldManQuestController manages the previous quest.
    }

    private void Update()
    {
        if (!started && IsQuestActive())
        {
            BeginEscape();
        }

        if (!IsRunning)
            return;

        elapsed += Time.deltaTime;

        UpdateFire();
        CheckDamage();

        if (!IsRunning)
            return;

        CheckUmbrellaVisibility();
        UpdatePostProcessing();
    }

    private void BeginEscape()
    {
        if (player == null ||
            cc == null ||
            respawnPoint == null ||
            cameraFade == null ||
            oldManQuest == null ||
            firePoints == null ||
            firePoints.Length == 0)
        {
            Debug.LogError(
                "[Escape] Missing required references!",
                this
            );

            enabled = false;
            return;
        }

        started = true;

        previousCanPause = Pause.canPause;

        if (gameplayCamera == null)
            gameplayCamera = player.playerCam;

        if (player.virtualCam != null)
        {
            originalCameraPosition =
                player.virtualCam.transform.localPosition;
        }

        // Prepare the existing BasementFireSequence.
        oldManQuest.PrepareFireForEscape();
        if (firePostProcessing != null &&
    firePreset != null)
{
    firePostProcessing.ApplyPreset(firePreset);
}

if (fearPostProcessing != null &&
    fearPreset != null)
{
    fearPostProcessing.ApplyPreset(fearPreset);
}

        ResetAttempt(true);

        running = true;

        if (fireLoopEmitter != null &&
            !fireLoopEmitter.IsPlaying())
        {
            fireLoopEmitter.Play();
        }

        Debug.Log("[Escape] Started. HP: 100.", this);
    }

    private void ResetAttempt(
    bool preserveExistingFire = false)
    {
        health = maxHealth;
        elapsed = 0f;

        nextDamageTime =
            Time.time + invulnerabilityTime;

        fearUntil = 0f;

        umbrellaAppeared = false;
        umbrellaSeen = false;
        lookingAtUmbrella = false;

lastFearSoundTime = float.NegativeInfinity;


        if (umbrellaMan != null)
            umbrellaMan.SetActive(false);

        foreach (EscapeFirePoint point in firePoints)
        {
            if (point != null)
                point.BeginGameplay(preserveExistingFire);
        }

        UpdateFire();
        if (escapeVolume != null)
            escapeVolume.weight = 0f;

        if (fearVolume != null)
            fearVolume.weight = 0f;

        if (hitEffect != null)
            hitEffect.ResetEffect();

        if (healthText != null)
        {
            healthText.gameObject.SetActive(true);
            healthText.text = $"{health} HP";
        }
    }

    private void UpdateFire()
    {
        foreach (EscapeFirePoint point in firePoints)
        {
            if (point != null)
                point.UpdateFire(elapsed);
        }
    }

    private void CheckDamage()
    {
        if (Time.time < nextDamageTime)
            return;

        int highestDamage = 0;

        foreach (EscapeFirePoint point in firePoints)
        {
            if (point == null)
                continue;

            if (point.ContainsPlayer(cc))
            {
                highestDamage = Mathf.Max(
                    highestDamage,
                    point.CurrentDamage
                );
            }
        }

        if (highestDamage > 0)
            TakeDamage(highestDamage);
    }

    public void TakeDamage(int amount)
    {
        if (!IsRunning ||
            amount <= 0 ||
            Time.time < nextDamageTime)
        {
            return;
        }

        nextDamageTime = Time.time + Mathf.Max(
            damageInterval,
            invulnerabilityTime
        );

        health = Mathf.Max(0, health - amount);
        if (hitEffect != null)
    hitEffect.TakeDamageEffect();

        if (healthText != null)
            healthText.text = $"{health} HP";

        if (!damageSound.IsNull)
        {
            RuntimeManager.PlayOneShotAttached(
                damageSound,
                player.gameObject
            );
        }

        Debug.Log(
            $"[Escape] Damage: {amount}. HP: {health}",
            this
        );

        if (health <= 0)
        {
            running = false;
            StartCoroutine(DeathRoutine());
        }
    }

    private IEnumerator DeathRoutine()
    {
        LockPlayer();

        if (!deathSound.IsNull)
        {
            RuntimeManager.PlayOneShotAttached(
                deathSound,
                player.gameObject
            );
        }

        yield return cameraFade.FadeOut();

        yield return new WaitForSeconds(deathDelay);

        // Restore the existing basement fire setup.
        oldManQuest.PrepareFireForEscape();

        TeleportPlayer(respawnPoint);

        ResetAttempt();

        yield return cameraFade.FadeIn();

        nextDamageTime =
            Time.time + invulnerabilityTime;

        UnlockPlayer();

        running = true;

        Debug.Log("[Escape] Respawned. HP: 100.", this);
    }

    private void TeleportPlayer(Transform target)
    {
        cc.enabled = false;

        player.transform.SetPositionAndRotation(
            target.position,
            Quaternion.Euler(
                0f,
                target.eulerAngles.y,
                0f
            )
        );

        player.SetRotation(target.eulerAngles.y, 0f);
        player.ResetMovementVelocity();

        if (player.virtualCam != null)
        {
            player.virtualCam.transform.localPosition =
                originalCameraPosition;
        }

        Physics.SyncTransforms();

        cc.enabled = true;
    }

    public void AppearUmbrellaMan()
    {
        if (!IsRunning ||
            umbrellaAppeared ||
            umbrellaMan == null)
        {
            return;
        }

        umbrellaAppeared = true;

        umbrellaMan.SetActive(true);

        Debug.Log("[Escape] Umbrella Man appeared.", this);
    }
private bool IsUmbrellaVisible()
{
    if (!umbrellaAppeared ||
        umbrellaMan == null ||
        !umbrellaMan.activeInHierarchy ||
        gameplayCamera == null ||
        umbrellaLookTarget == null)
    {
        return false;
    }

    Vector3 target = umbrellaLookTarget.position;

    Vector3 viewport =
        gameplayCamera.WorldToViewportPoint(target);

    if (viewport.z <= 0f ||
        viewport.x < 0f ||
        viewport.x > 1f ||
        viewport.y < 0f ||
        viewport.y > 1f)
    {
        return false;
    }

    Vector3 direction =
        target - gameplayCamera.transform.position;

    float distance = direction.magnitude;

    if (distance > viewDistance)
        return false;

    float angle = Vector3.Angle(
        gameplayCamera.transform.forward,
        direction
    );

    if (angle > fearViewAngle)
        return false;

    bool blocked = Physics.Raycast(
        gameplayCamera.transform.position,
        direction.normalized,
        distance,
        sightBlockingLayers,
        QueryTriggerInteraction.Ignore
    );

    return !blocked;
}
  private void CheckUmbrellaVisibility()
{
    bool visible = IsUmbrellaVisible();

    if (visible && !lookingAtUmbrella)
    {
        fearUntil = Time.time + fearMinimumHold;

        if (Time.time - lastFearSoundTime >=
            fearSoundCooldown)
        {
            if (!umbrellaSound.IsNull)
            {
                RuntimeManager.PlayOneShot(
                    umbrellaSound,
                    umbrellaLookTarget.position
                );
            }

            lastFearSoundTime = Time.time;
        }

        Debug.Log("[Escape] Umbrella eye contact.");
    }

    lookingAtUmbrella = visible;
}    


private void UpdatePostProcessing()
{
    if (escapeVolume != null)
    {
        float startupProgress = Mathf.Clamp01(
            elapsed /
            Mathf.Max(0.01f, fireBlendDuration)
        );

        float dizzinessProgress = Mathf.Clamp01(
            elapsed /
            Mathf.Max(1f, dizzinessDuration)
        );

        float fireWeight = Mathf.Lerp(
            initialFireWeight,
            1f,
            dizzinessProgress
        );

        escapeVolume.weight =
            Mathf.SmoothStep(
                0f,
                fireWeight,
                startupProgress
            );
    }

    if (fearVolume != null)
    {
        bool fearActive =
            lookingAtUmbrella ||
            Time.time < fearUntil;

        float targetWeight = fearActive
            ? fearMaxWeight
            : 0f;

        float duration = fearActive
            ? fearAttackDuration
            : fearReleaseDuration;

        fearVolume.weight = Mathf.MoveTowards(
            fearVolume.weight,
            targetWeight,
            Time.deltaTime /
            Mathf.Max(0.01f, duration)
        );
    }
}    public void ReachExit()
    {
        if (!IsRunning)
            return;

        running = false;
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError(
                "[Escape] Scene is not in Build Profiles: " +
                nextSceneName
            );
            return;
        }

        StartCoroutine(CollapseRoutine());
    }

    private IEnumerator CollapseRoutine()
    {
        LockPlayer();

        player.GetRotation(
            out float yaw,
            out float pitch
        );

        Vector3 cameraStart =
            player.virtualCam != null
                ? player.virtualCam.transform.localPosition
                : Vector3.zero;

        float initialFireWeight =
            escapeVolume != null
                ? escapeVolume.weight
                : 0f;

        float initialFearWeight =
            fearVolume != null
                ? fearVolume.weight
                : 0f;

        cameraFade.SetFadeAlpha(0f);
        cameraFade.SetFadeImageActive(true);

        float duration =
            Mathf.Max(0.1f, collapseDuration);

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(timer / duration)
            );

            player.SetRotation(
                yaw,
                Mathf.Lerp(pitch, collapsePitch, t)
            );

            if (player.virtualCam != null)
            {
                player.virtualCam.transform.localPosition =
                    cameraStart
                    + Vector3.down * collapseDrop * t;
            }

            if (escapeVolume != null)
            {
                escapeVolume.weight = Mathf.Lerp(
                    initialFireWeight,
                    1f,
                    t
                );
            }

            if (fearVolume != null)
            {
                fearVolume.weight = Mathf.Lerp(
                    initialFearWeight,
                    0f,
                    t
                );
            }

            cameraFade.SetFadeAlpha(t);

            yield return null;
        }

        cameraFade.SetFadeAlpha(1f);

        foreach (EscapeFirePoint point in firePoints)
        {
            if (point != null)
                point.ResetFire();
        }

        if (umbrellaMan != null)
            umbrellaMan.SetActive(false);

        if (escapeVolume != null)
            escapeVolume.weight = 0f;
        
        if (fearVolume != null)
            fearVolume.weight = 0f;

        if (hitEffect != null)
            hitEffect.ResetEffect();

        if (fireLoopEmitter != null)
            fireLoopEmitter.Stop();

        if (healthText != null)
            healthText.gameObject.SetActive(false);

        oldManQuest.FinishEscapeFire();

        if (player.virtualCam != null)
        {
            player.virtualCam.transform.localPosition =
                originalCameraPosition;
        }

        if (QuestManagerV2.Instance != null &&
    QuestManagerV2.Instance.IsGoalRequired(
        completionTargetID,
        GoalType.ReachPoint))
{
    QuestManagerV2 manager = QuestManagerV2.Instance;

if (manager != null &&
    manager.IsGoalRequired(
        completionTargetID,
        GoalType.ReachPoint))
{
    manager.ProcessAction(
        completionTargetID,
        GoalType.ReachPoint,
        true
    );

    SceneTransitionState.Prepare(
        "DanielDreamWake",
        "Q_CHECK_WHO",
        false
    );

    Debug.Log("[Escape] Loading DanielDream.");

    yield return SceneManager.LoadSceneAsync(
        nextSceneName,
        LoadSceneMode.Single
    );
}

        }

        // Keep the screen black and controls locked.
        // The next quest will handle Daniel's awakening.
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

        Pause.canPause = previousCanPause;
    }
}
