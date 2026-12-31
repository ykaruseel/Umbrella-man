using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class QuestEvents : MonoBehaviour
{

    [Header("Jumpscares")]
    public GameObject pictureJumpscare;
    public GameObject shadowJumpscare;
    public GameObject bulbJumpscare;
    public GameObject doorJumpscare;


    [Header("Soft Boundaries")]
    public GameObject lesterStairsBlock;
    public GameObject basementBlock;
    [Header("Old Man - Additional Basement Barriers")]
    [SerializeField]
    private GameObject[] oldManExtraBasementBlocks;

    [Header("Quest 3")]
    public List<GameObject> objectsToEnable;

    public List<GameObject> objectsToDisable;

    public GameObject lesterDoor;

    public StudioEventEmitter emitterLester;

    public DoorController doorController;

    public CameraSequenceController cameraSequenceController;

    public MeshRenderer entranceDoorMR;

    public GameObject brokenDoor;

    [Header("Quest 5")]
    public GameObject tvToEndable;

    public GameObject tvToDisable;

    public List<PulseHighlight> pulseHighlights;

    public List<OutlineInteractable> outlineInteractables;

    [Header("Quest 7")]
    public List<Light> lightsToDisable;

    public PulseHighlight pulseHighlightsToEnable;
    
[Header("Power Outage Sequence")]
[SerializeField] private float powerFlickerDuration = 2.5f;

[Range(0f, 0.5f)]
[SerializeField] private float powerFlickerDepth = 0.3f;

[SerializeField] private float powerCommentDelay = 5f;

[SerializeField] private PlayerComments powerOutageComment;

private bool powerSequenceStarted;

public bool FlashlightPickupReady { get; private set; }


    [Header("Quest 9-11")]
    [SerializeField] private FMODUnity.EventReference umbrellaAppearSound;
    public PlayerController player;

    public Light knifemanLight;

    public StudioEventEmitter emitterKnifeman;

    public GameObject knifeMan;

    public GameObject umbrellaMan;

    public GameObject umbrellaManTarget;

    public NPC_Dialogue knifeManDialogue;

    public CameraFade cameraFade;

    public Camera playerCamera1;
    public Camera playerCamera2;

    public Camera cinematicCamera;

    public Transform retreatPoint;

    public static QuestEvents Instance;

    public List<DoorController> doors;

    public Flashlight flashlight;

    [Header("Quest 11")]
    public GameObject endGame;
    [Header("After Umbrella Cinematic")]
    [SerializeField]
private Collider intactEntranceDoorCollider;
[SerializeField] private Transform afterDreamSpawnPoint;

    public Light flickerLight;
    private Coroutine flickerCoroutine;
private float originalFlickerIntensity;

    public Volume postProcessVolume;
    private Coroutine umbrellaFearCoroutine;

    private bool normalEffectsSaved;

    private float normalVignette;
    private float normalExposure;
    private float normalContrast;
    private float normalLensDistortion;
    private float normalChromatic;
    private float normalGrain;
    private float normalGrainResponse;

    [Header("Item Collection Restriction")]
    [SerializeField]
    private GameObject itemCollectionSecondBasementBlocker;

    [Header("Gramophone Cleanup")]
    [SerializeField] private GameObject basementGramophone;

    [SerializeField] private GameObject basementGramophoneLight;

private void HideBasementGramophone()
{
    GramophoneRotation.GramophoneIsPlaying = false;

    if (basementGramophone != null)
        basementGramophone.SetActive(false);

    if (basementGramophoneLight != null)
        basementGramophoneLight.SetActive(false);

    Debug.Log("[Q11] Basement gramophone hidden.");
}

public void SetItemCollectionBasementRestriction(
    bool blocked)
{
    if (itemCollectionSecondBasementBlocker != null)
    {
        itemCollectionSecondBasementBlocker
            .SetActive(blocked);
    }
}
private void RestoreBasementDoorAfterChase()
{
    if (doors == null || doors.Count < 3)
    {
        Debug.LogWarning(
            "[Q11] Basement doors are not configured!"
        );
        return;
    }

    // Element 0 = Daniel's entrance door.
    // Elements 1 and 2 = basement doors.
    for (int i = 1; i <= 2; i++)
    {
        DoorController basementDoor = doors[i];

        if (basementDoor == null)
            continue;

        basementDoor.ResetDoor();

        Debug.Log(
            "[Q11] Restored basement door: " +
            basementDoor.gameObject.name
        );
    }
}


private void SaveNormalPostProcessing()
{
    if (postProcessVolume == null ||
        postProcessVolume.profile == null)
        return;

    var profile = postProcessVolume.profile;

    if (profile.TryGet(out Vignette vignette))
        normalVignette = vignette.intensity.value;

    if (profile.TryGet(out ColorAdjustments color))
    {
        normalExposure = color.postExposure.value;
        normalContrast = color.contrast.value;
    }

    if (profile.TryGet(out LensDistortion lens))
        normalLensDistortion = lens.intensity.value;

    if (profile.TryGet(out ChromaticAberration chromatic))
        normalChromatic = chromatic.intensity.value;

    if (profile.TryGet(out FilmGrain grain))
    {
        normalGrain = grain.intensity.value;
        normalGrainResponse = grain.response.value;
    }

    normalEffectsSaved = true;
}

private void RestoreNormalPostProcessing()
{
    if (!normalEffectsSaved ||
        postProcessVolume == null ||
        postProcessVolume.profile == null)
        return;

    var profile = postProcessVolume.profile;

    if (profile.TryGet(out Vignette vignette))
        vignette.intensity.value = normalVignette;

    if (profile.TryGet(out ColorAdjustments color))
    {
        color.postExposure.value = normalExposure;
        color.contrast.value = normalContrast;
    }

    if (profile.TryGet(out LensDistortion lens))
        lens.intensity.value = normalLensDistortion;

    if (profile.TryGet(out ChromaticAberration chromatic))
        chromatic.intensity.value = normalChromatic;

    if (profile.TryGet(out FilmGrain grain))
    {
        grain.intensity.value = normalGrain;
        grain.response.value = normalGrainResponse;
    }

    Debug.Log("[Q11] Fear effect restored to normal.");
}


    public GameObject DanielsModel;

    private void Awake()
    {
        Instance = this;
        SaveNormalPostProcessing();

        foreach (OutlineInteractable interactable in outlineInteractables)
        {
            if (interactable != null)
                interactable.isBlocked = true;
        }
        
        if (flickerLight != null)
        {
            originalFlickerIntensity = flickerLight.intensity;
        }
    
    }

    
    public void ApplyQuest3SceneState()
    {
        Debug.Log(
            "[QuestEvents] Applying Q3 world state."
        );
    if (intactEntranceDoorCollider != null)
    intactEntranceDoorCollider.enabled = true;
        // Stairwell and jumpscare objects.
        if (lesterStairsBlock != null)
            lesterStairsBlock.SetActive(false);

        if (shadowJumpscare != null)
            shadowJumpscare.SetActive(true);

        if (DanielsModel != null)
            DanielsModel.SetActive(false);

        // Restore the objects configured for Q3.
        foreach (GameObject obj in objectsToEnable)
        {
            if (obj != null)
                obj.SetActive(true);
        }

        foreach (GameObject obj in objectsToDisable)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        // Lester's old door configuration.
        if (lesterDoor != null)
        {
            lesterDoor.transform.localRotation =
                Quaternion.identity;

            DoorOutline doorOutline =
                lesterDoor.GetComponent<DoorOutline>();

            if (doorOutline != null)
            {
                doorOutline.Hide();
                doorOutline.enabled = false;
            }
        }

        if (emitterLester != null)
            emitterLester.Stop();

        // Restore the entrance door state.
        if (entranceDoorMR != null)
            entranceDoorMR.enabled = true;

        if (brokenDoor != null)
            brokenDoor.SetActive(false);

        if (doorController != null)
            doorController.DoorEvent();
    }


    public IEnumerator QuestEvent3()
    {
        Pause.canPause = false;
        if (lesterStairsBlock != null) lesterStairsBlock.SetActive(false);
        
        if (shadowJumpscare != null) shadowJumpscare.SetActive(true);

        MusicManager.Instance.StartTrackAtState("UMTheme", 0f);
        DanielsModel.SetActive(false);
        foreach (GameObject obj in objectsToEnable)
        {
            if (obj != null)
                obj.SetActive(true);
        }

        foreach (GameObject obj in objectsToDisable)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        lesterDoor.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        DoorOutline doorOutline = lesterDoor.GetComponent<DoorOutline>();
        doorOutline.Hide();
        doorOutline.enabled = false;

        var instance = emitterLester.EventInstance;

        if (instance.isValid())
        {
            float startVolume;
            instance.getVolume(out startVolume);
            float currentTime = 0;

            while (currentTime < 2f)
            {
                currentTime += Time.deltaTime;
                float newVolume = Mathf.Lerp(startVolume, 0f, currentTime / 2f);
                instance.setVolume(newVolume);
                yield return null;
            }

            instance.setVolume(0f);
            emitterLester.Stop();
        }

        if (player)
        {
            CharacterController cc = player.transform.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;

            player.SetCanMove(false);
            player.isCinematic = true;

            StartCoroutine(cameraFade.FadeOut());

            yield return new WaitForSeconds(1.25f);

            player.transform.position = new Vector3(-41.4f, -10.17f, -36.6f);
            player.transform.rotation = Quaternion.Euler(0f, 40f, 0f);
            player.SetRotation(40f, 0f);

            if (cc) cc.enabled = true;
            player.enabled = true;

            cameraSequenceController.StartThirdAnim();
        }

        doorController.DoorEvent();

        entranceDoorMR.enabled = true;
        brokenDoor.SetActive(false);
    }


    public void QuestEvent5()
    {
        tvToEndable.SetActive(true);
        tvToDisable.SetActive(false);

        if (basementBlock != null) basementBlock.SetActive(false);

        if (pictureJumpscare != null) pictureJumpscare.SetActive(true);
        
        if (bulbJumpscare != null) bulbJumpscare.SetActive(true);
        if (doorJumpscare != null) doorJumpscare.SetActive(true);


        if (bulbJumpscare != null) bulbJumpscare.SetActive(true);
        if (doorJumpscare != null) doorJumpscare.SetActive(true);

        foreach (GameObject obj in objectsToEnable)
        {
            if (obj != null)
                obj.tag = "Pickable";
        }

        foreach (OutlineInteractable interactable in outlineInteractables)
        {
            if (interactable != null)
                interactable.isBlocked = false;
        }

        foreach (PulseHighlight highlight in pulseHighlights)
        {
            if (highlight != null)
                highlight.Show();
        }
    }

public void QuestEvent7()
{
    if (powerSequenceStarted)
        return;

    powerSequenceStarted = true;

    StartCoroutine(PowerOutageRoutine());
}
private IEnumerator PowerOutageRoutine()
{
    FlashlightPickupReady = false;

    float[] originalIntensities =
        new float[lightsToDisable.Count];

    for (int i = 0; i < lightsToDisable.Count; i++)
    {
        if (lightsToDisable[i] != null)
        {
            originalIntensities[i] =
                lightsToDisable[i].intensity;
        }
    }

    float elapsed = 0f;

    float duration = Mathf.Max(
        0.1f,
        powerFlickerDuration
    );

    // Два плавных приглушения, без резких вспышек.
    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            elapsed / duration
        );

        float wave =
            (1f - Mathf.Cos(progress * Mathf.PI * 4f))
            * 0.5f;

        float multiplier =
            1f - wave * powerFlickerDepth;

        for (int i = 0; i < lightsToDisable.Count; i++)
        {
            Light light = lightsToDisable[i];

            if (light != null)
            {
                light.intensity =
                    originalIntensities[i] * multiplier;
            }
        }

        yield return null;
    }

    // Плавно уменьшаем яркость до нуля.
    elapsed = 0f;

    const float fadeDuration = 0.5f;

    while (elapsed < fadeDuration)
    {
        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            elapsed / fadeDuration
        );

        for (int i = 0; i < lightsToDisable.Count; i++)
        {
            Light light = lightsToDisable[i];

            if (light != null)
            {
                light.intensity = Mathf.Lerp(
                    originalIntensities[i],
                    0f,
                    progress
                );
            }
        }

        yield return null;
    }

    TurnOffPower();

    // Возвращаем исходные значения интенсивности.
    // Свет остаётся выключенным.
    for (int i = 0; i < lightsToDisable.Count; i++)
    {
        if (lightsToDisable[i] != null)
        {
            lightsToDisable[i].intensity =
                originalIntensities[i];
        }
    }

    yield return new WaitForSeconds(
        powerCommentDelay
    );

    if (powerOutageComment != null)
    {
        powerOutageComment.StartDialogue();

        while (powerOutageComment.IsDialogueActive())
        {
            yield return null;
        }
    }

    FlashlightPickupReady = true;

    // Подсвечиваем фонарик.
    if (pulseHighlightsToEnable != null)
    {
        pulseHighlightsToEnable.Show();

        OutlineInteractable outline =
            pulseHighlightsToEnable
                .GetComponent<OutlineInteractable>();

        if (outline != null)
        {
            outline.isBlocked = false;
        }
    }
}


        public void TurnOffPower()
    {
        foreach (Light light in lightsToDisable)
        {
            if (light != null)
                light.enabled = false;
        }

        Debug.Log("[Power] Electricity turned off.");
    }

    public IEnumerator QuestEvent9()
    {
                Debug.Log(
            "[QuestEvents] Q9 cinematic started."
        );
        Pause.canPause = false;

        player.SetCanMove(false);

        player.isCinematic = true;

        StartCoroutine(cameraFade.FadeOut());

        yield return new WaitForSeconds(1.25f);

        flashlight.SetBlocked(true);

        CharacterController cc = player.transform.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;

        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        player.SetRotation(180f, 0f);

        player.transform.position = retreatPoint.position;

        DanielsModel.SetActive(true);

        knifeMan.SetActive(true);

        cinematicCamera.gameObject.SetActive(true);
        playerCamera1.gameObject.SetActive(false);
        playerCamera2.gameObject.SetActive(false);
        knifeMan.transform.position = new Vector3(-13.768f, -13.51372f, -19.388f);

        GramophoneRotation.GramophoneIsPlaying = false;
        emitterKnifeman.Stop();

        StartCoroutine(cameraFade.FadeIn());

        yield return new WaitForSeconds(3f);

        StartCoroutine(cameraFade.FadeOut());

        yield return new WaitForSeconds(1.25f);

        knifeMan.transform.position = new Vector3(-13.905f, -13.51372f, -17.796f);
        player.transform.rotation = Quaternion.Euler(0f, -0.853f, 0f);
        player.SetRotation(-0.853f, 0f);

        playerCamera1.gameObject.SetActive(true);
        playerCamera2.gameObject.SetActive(true);
        cinematicCamera.gameObject.SetActive(false);

        yield return new WaitForSeconds(0.25f);

        DanielsModel.SetActive(false);

        StartCoroutine(cameraFade.FadeIn());

        yield return new WaitForSeconds(1.25f);

        knifeManDialogue.TriggerDialogue();

        knifemanLight.enabled = true;
    }

    public IEnumerator QuestEvent10()
    {
        player.SetChaseCameraNoise(true);
        CharacterController cc = player.transform.GetComponent<CharacterController>();
        if (cc) cc.enabled = true;
        player.SetCanMove(true);
        player.isCinematic = false;
        flashlight.SetBlocked(false);
        knifemanLight.enabled = false;

// Prepare Daniel's apartment entrance
// before KnifeMan starts chasing.
if (doorController != null)
{
    doorController.PrepareForChaseQTE();
}
else
{
    Debug.LogWarning(
        "[Q10] Apartment DoorController is missing!"
    );
}

        yield return new WaitForSeconds(2f);

        knifeManDialogue.gameObject.GetComponent<KnifeManAI>().StartChasing();

        foreach (DoorController door in doors)
        {
            if (door != null)
                door.isLockedWithQTE = true;
        }

        TutorialManager.Instance.ShowHint(HintType.Sprint);
    }

    

public IEnumerator QuestEvent11()
{
    Debug.Log("[Q11] Umbrella cinematic started");

    Pause.canPause = false;

    // Chase finished
knifeMan.SetActive(false);

if (doors != null)
{
    foreach (DoorController door in doors)
    {
        if (door != null)
            door.DisableChaseQTE();
    }
}

if (doorController != null)
    doorController.DisableChaseQTE();

    player.SetCanMove(false);
    player.isCinematic = true;

    // 1. Show the Umbrella Man FIRST
    FMODUnity.RuntimeManager.PlayOneShot(
        umbrellaAppearSound
    );

    umbrellaMan.SetActive(true);
    flickerLight.enabled = true;

    player.StartCinematicPan(
        umbrellaManTarget.transform,
        2f
    );

    yield return new WaitForSeconds(2f);

    if (flickerCoroutine != null)
    {
        StopCoroutine(flickerCoroutine);
    }

    if (flickerLight != null)
    {
        flickerCoroutine = StartCoroutine(
            LightFlickerRoutine()
        );
    }

umbrellaFearCoroutine = StartCoroutine(
    SmoothPostProcess(6f)
);

    player.ZoomIn(0.5f, 4f);

    yield return new WaitForSeconds(6f);

    // 2. Fade to black
    yield return StartCoroutine(cameraFade.FadeOut());
    HideBasementGramophone();
    player.SetChaseCameraNoise(false);
    RestoreBasementDoorAfterChase();

    
    if (flickerCoroutine != null)
    {
        StopCoroutine(flickerCoroutine);
        flickerCoroutine = null;
    }

    if (flickerLight != null)
    {
        flickerLight.enabled = false;
    }

    umbrellaMan.SetActive(false);

    // Stop the fear animation completely.
if (umbrellaFearCoroutine != null)
{
    StopCoroutine(umbrellaFearCoroutine);
    umbrellaFearCoroutine = null;
}

// Restore the normal visual appearance.
RestoreNormalPostProcessing();

    Debug.Log("[Q11] Umbrella cinematic finished");

    // 3. Teleport Daniel while screen is black
    if (afterDreamSpawnPoint != null)
    {
        CharacterController cc =
            player.GetComponent<CharacterController>();

        if (cc != null)
            cc.enabled = false;

        player.transform.position =
            afterDreamSpawnPoint.position;

        player.SetRotation(
            afterDreamSpawnPoint.eulerAngles.y,
            0f
        );

        if (cc != null)
            cc.enabled = true;
    }
    else
    {
        Debug.LogWarning(
            "[Q11] AfterDreamSpawnPoint is missing!"
        );
    }

    // Restore FOV
    player.ZoomOut(0.5f, 0.3f);
    // Restore the apartment after the dream.
    RestoreMorningLights();
    if (flickerLight != null)
    {
        flickerLight.intensity = originalFlickerIntensity;
        flickerLight.enabled = true;
    }

    if (flashlight != null)
{
    flashlight.SetBlocked(false);

    Debug.Log(
        "[Q11] Flashlight remains available after waking."
    );
}
    ShowBrokenEntranceDoor();
    // 4. NOW play the apartment + bed cinematic
    if (cameraSequenceController != null)
    {
        yield return StartCoroutine(
            cameraSequenceController.PlayDeferredFirstFly()
        );
    }
    else
    {
        yield return StartCoroutine(cameraFade.FadeIn());
    }

    Debug.Log("[Q11] Bed cinematic completed");



    // 6. Finish Q11 and activate Q2
    QuestManagerV2 manager = QuestManagerV2.Instance;

    if (manager != null &&
        manager.IsGoalRequired("8", GoalType.ReachPoint))
    {
        manager.ProcessAction("8", GoalType.ReachPoint);

        Debug.Log("[Q11] Completed. Activating Q2...");
    }
    else
    {
        Debug.LogWarning(
            "[Q11] Could not complete Q11 automatically."
        );
    }

    // 7. Restore gameplay
    player.isCinematic = false;
    player.SetCanMove(true);

    Pause.canPause = true;


}

public IEnumerator FinishDemoAfterLester()
{
    Debug.Log("[DEMO] Lester dialogue completed");

    Pause.canPause = false;

    player.SetCanMove(false);
    player.isCinematic = true;

    // Allow dialogue UI to finish closing.
    yield return new WaitForSeconds(0.3f);

    // Hide the final quest permanently.
    if (QuestManagerV2.Instance != null &&
        QuestManagerV2.Instance.questUI != null)
    {
        QuestManagerV2.Instance.questUI.HideForDemo();
    }

    // Fade to black.
    yield return StartCoroutine(cameraFade.FadeOut());

    // Show ending screen.
    if (endGame != null)
    {
        endGame.SetActive(true);
    }
    else
    {
        Debug.LogError(
            "[DEMO] EndGame reference is missing!"
        );
    }
}

    private IEnumerator LightFlickerRoutine()
    {
        if (flickerLight == null) yield break;

        flickerLight.enabled = true;

        float minDuration = 0.5f;
        float maxDuration = 1f;
        float decreaseFactor = 0.6f;

        float targetMin = 1.5f;
        float targetMax = 4f;

        while (flickerLight.enabled)
        {
            float startIntensity = flickerLight.intensity;
            float targetIntensity = Random.Range(targetMin, targetMax);

            float duration = Random.Range(minDuration, maxDuration);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                flickerLight.intensity = Mathf.Lerp(
                    startIntensity,
                    targetIntensity,
                    Mathf.SmoothStep(0f, 1f, t)
                );

                yield return null;
            }

            flickerLight.intensity = targetIntensity;

            minDuration *= decreaseFactor;
            maxDuration *= decreaseFactor;

            minDuration = Mathf.Max(minDuration, 0.05f);
            maxDuration = Mathf.Max(maxDuration, 0.1f);
        }
    }

    private IEnumerator SmoothPostProcess(float duration)
    {
        if (postProcessVolume == null || postProcessVolume.profile == null) yield break;

        postProcessVolume.profile.TryGet(out Vignette vignette);
        postProcessVolume.profile.TryGet(out ColorAdjustments colorAdjust);
        postProcessVolume.profile.TryGet(out LensDistortion lensDist);
        postProcessVolume.profile.TryGet(out ChromaticAberration chromAb);
        postProcessVolume.profile.TryGet(out FilmGrain grain);

        float startVignette = vignette != null ? vignette.intensity.value : 0;
        float startExposure = colorAdjust != null ? colorAdjust.postExposure.value : 0;
        float startContrast = colorAdjust != null ? colorAdjust.contrast.value : 0;
        float startDistortion = lensDist != null ? lensDist.intensity.value : 0;
        float startChrom = chromAb != null ? chromAb.intensity.value : 0;
        float startGrainInt = grain != null ? grain.intensity.value : 0;

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float curve = Mathf.SmoothStep(0, 1, t);

            if (vignette != null) vignette.intensity.value = Mathf.Lerp(startVignette, 0.6f, curve);

            if (colorAdjust != null)
            {
                colorAdjust.postExposure.value = Mathf.Lerp(startExposure, 3f, curve);
                colorAdjust.contrast.value = Mathf.Lerp(startContrast, 70f, curve);
            }

            if (lensDist != null) lensDist.intensity.value = Mathf.Lerp(startDistortion, 0.5f, curve);
            if (chromAb != null) chromAb.intensity.value = Mathf.Lerp(startChrom, 1f, curve);

            if (grain != null)
            {
                grain.intensity.value = Mathf.Lerp(startGrainInt, 1f, curve);
                grain.response.value = Mathf.Lerp(grain.response.value, 0f, curve);
            }

            yield return null;
        }
    }

    public void RestoreMorningLights()
    {
        foreach (Light light in lightsToDisable)
        {
            if (light != null)
                light.enabled = true;
        }

        Debug.Log("[Power] Morning lights restored.");
    }
    public void ShowBrokenEntranceDoor()
    {
        if (intactEntranceDoorCollider != null)
    intactEntranceDoorCollider.enabled = false;
        if (entranceDoorMR != null)
            entranceDoorMR.enabled = false;

        if (brokenDoor != null)
        {
            brokenDoor.SetActive(true);

            Debug.Log("[Door] Broken entrance door visible.");
        }
        else
        {
            Debug.LogWarning(
                "[Door] Broken Door reference is missing."
            );
        }
    }



public void OpenBasementForOldMan()
{
    Debug.Log(
        "[Q_OLD_MAN] Unlocking basement passages..."
    );

    // Original barrier already used by earlier quests.
    if (basementBlock != null)
    {
        basementBlock.SetActive(false);
    }
    else
    {
        Debug.LogWarning(
            "[Q_OLD_MAN] Basement Block is missing!",
            this
        );
    }

    // Additional physical colliders and restriction triggers.
    if (oldManExtraBasementBlocks != null)
    {
        foreach (GameObject block in oldManExtraBasementBlocks)
        {
            if (block == null)
                continue;

            block.SetActive(false);

            Debug.Log(
                "[Q_OLD_MAN] Disabled barrier: " +
                block.name
            );
        }
    }

    Debug.Log(
        "[Q_OLD_MAN] Basement unlock completed."
    );
}


}
