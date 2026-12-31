using FMODUnity;
using UnityEngine;

public class Flashlight : MonoBehaviour
{
    public string ID;

    [SerializeField] private Light lightSource;
    [SerializeField] private GameObject flashLight;
    [SerializeField] private Transform triggerHandle;

    [SerializeField] private GameObject ghostTrigger;
    
    [SerializeField] private GameObject triggerToDisable;
    
    [Range(0, 1)][SerializeField] private float currentEnergy = 0f;
    [SerializeField] private float maxIntensity = 5f;
    [SerializeField] private float maxRange = 25f;
    [SerializeField] private float decayRate = 0.15f;
    [SerializeField] private float chargePerClick = 0.12f;
    [SerializeField] private float chargePerHold = 0.2f;
    [SerializeField] private float smoothness = 4f;
    [SerializeField] private float timerValue = 0.5f;
    [SerializeField] private float currentTimer;

    [Header("FMOD")]
    [SerializeField] private EventReference handleEvent;
    [SerializeField] private EventReference reelEvent;

    private FMOD.Studio.EventInstance reelInstance;

    [SerializeField] private Vector3 handleIdlePos;
    [SerializeField] private Vector3 handlePressedPos;

    [Header("Equip Animation")]
    [SerializeField] private float equipDuration = 0.35f;

    [SerializeField] private Vector3 hiddenOffset =
        new Vector3(0f, -0.5f, 0f);

    private Vector3 equippedLocalPosition;

    private float equipProgress;

    private bool equipPositionCached;

    private bool isEquipped = false;
    private bool isBlocked = false;

private void CacheEquipPosition()
{
    if (equipPositionCached || flashLight == null)
        return;

    equippedLocalPosition =
        flashLight.transform.localPosition;

    equipPositionCached = true;
}

private void UpdateEquipAnimation()
{
    if (flashLight == null ||
        !equipPositionCached)
        return;

    float target = isEquipped ? 1f : 0f;

    equipProgress = Mathf.MoveTowards(
        equipProgress,
        target,
        Time.deltaTime /
        Mathf.Max(0.01f, equipDuration)
    );

    float smooth = Mathf.SmoothStep(
        0f,
        1f,
        equipProgress
    );

    flashLight.transform.localPosition =
        Vector3.Lerp(
            equippedLocalPosition + hiddenOffset,
            equippedLocalPosition,
            smooth
        );

    if (isEquipped && !flashLight.activeSelf)
    {
        flashLight.SetActive(true);
    }

    if (!isEquipped &&
        equipProgress <= 0f &&
        flashLight.activeSelf)
    {
        flashLight.SetActive(false);
    }
}


    private void OnEnable()
    {
        if (QuestManagerV2.Instance != null &&
    QuestManagerV2.Instance.IsGoalRequired(
        ID,
        GoalType.ReturnItem))
{
    QuestManagerV2.Instance.ProcessAction(
        ID,
        GoalType.ReturnItem
    );
}

CacheEquipPosition();

isEquipped = true;
equipProgress = 0f;

flashLight.transform.localPosition =
    equippedLocalPosition + hiddenOffset;

flashLight.SetActive(true);
        
        if (ghostTrigger != null)
        {
            ghostTrigger.SetActive(true);
        }
        
        if (triggerToDisable != null)
        {
            triggerToDisable.SetActive(false);
        }
    }

    private void Start()
    {
        reelInstance = RuntimeManager.CreateInstance(reelEvent);
        reelInstance.start();

        RuntimeManager.AttachInstanceToGameObject(
            reelInstance,
            flashLight.transform,
            flashLight.GetComponent<Rigidbody>()
        );

        if (lightSource != null)
        {
            lightSource.intensity = 0;
            lightSource.type = LightType.Spot;
        }
    }

    private void Update()
{
    if (Time.timeScale == 0f)
        return;

    if (!isBlocked)
    {
        HandleInput();

        CalculateEnergy();

        ApplyVisuals();

        UpdateSound();
    }

    UpdateEquipAnimation();
}

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            isEquipped = !isEquipped;
        }

        if (!isEquipped) return;

        //if (Input.GetMouseButton(0))
        //{
        //    currentEnergy += chargePerHold * Time.deltaTime;

        //    triggerHandle.localPosition = Vector3.Lerp(
        //        triggerHandle.localPosition,
        //        handlePressedPos,
        //        Time.deltaTime * 25f
        //    );
        //}
        //else
        //{
        //    triggerHandle.localPosition = Vector3.Lerp(
        //        triggerHandle.localPosition,
        //        handleIdlePos,
        //        Time.deltaTime * 12f
        //    );
        //}

        if (currentTimer > 0)
        {
            currentTimer -= Time.deltaTime;

            if (currentTimer >= (timerValue / 2f))
            {
                triggerHandle.localPosition = Vector3.Lerp(
                    triggerHandle.localPosition,
                    handlePressedPos,
                    (timerValue - currentTimer) / (timerValue / 2f)
            );
            }
            else
            {
                triggerHandle.localPosition = Vector3.Lerp(
                    triggerHandle.localPosition,
                    handleIdlePos,
                    (timerValue / 2f - currentTimer) / (timerValue / 2f)
                );
            }
        }

        if (Input.GetMouseButtonDown(0) && currentTimer <= 0)
        {
            currentEnergy += chargePerClick;

            currentTimer = timerValue;

            RuntimeManager.PlayOneShot(handleEvent, flashLight.transform.position);
        }
    }

    private void UpdateSound()
    {
        if (isBlocked) return;
        float target = isEquipped ? currentEnergy : 0f;
        reelInstance.setParameterByName("Intensity", target);
    }

    private void CalculateEnergy()
    {
        if (currentEnergy > 0)
        {
            currentEnergy -= decayRate * Time.deltaTime;
        }

        currentEnergy = Mathf.Clamp01(currentEnergy);
    }

    private void ApplyVisuals()
    {
        float targetIntensity = isEquipped
            ? currentEnergy * maxIntensity
            : 0f;

        float targetRange = isEquipped
            ? currentEnergy * maxRange
            : 0f;

        lightSource.intensity = Mathf.Lerp(
            lightSource.intensity,
            targetIntensity,
            Time.deltaTime * smoothness
        );

        lightSource.range = Mathf.Lerp(
            lightSource.range,
            targetRange,
            Time.deltaTime * smoothness
        );
    }

    public void SetBlocked(bool state)
    {
        isBlocked = state;
        if (isBlocked)
        {
            currentEnergy = 0;
            lightSource.intensity = 0;
            reelInstance.setParameterByName("Intensity", 0f);
        }
    }

    public void ResetState()
    {
        currentEnergy = 0;
        isEquipped = false;
        equipProgress = 0f;

        if (flashLight != null)
        {
            CacheEquipPosition();

            flashLight.transform.localPosition =
                equippedLocalPosition + hiddenOffset;

            flashLight.SetActive(false);
        }
        lightSource.intensity = 0;
    }

    private void OnDisable()
    {
        reelInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        reelInstance.release();
    }

    public void HideForMorning()
{
    isBlocked = true;
    isEquipped = false;
    equipProgress = 0f;

    if (flashLight != null)
    {
        CacheEquipPosition();

        flashLight.transform.localPosition =
            equippedLocalPosition + hiddenOffset;

        flashLight.SetActive(false);
    }
    currentEnergy = 0f;

    if (flashLight != null)
        flashLight.SetActive(false);

    if (lightSource != null)
        lightSource.intensity = 0f;

    if (reelInstance.isValid())
        reelInstance.setParameterByName("Intensity", 0f);

    Debug.Log("[Flashlight] Hidden after the dream.");
}
}
