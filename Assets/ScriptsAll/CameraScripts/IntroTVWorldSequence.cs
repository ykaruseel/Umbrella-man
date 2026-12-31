
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Video;
using FMODUnity;

public class IntroTVWorldSequence : MonoBehaviour
{
    [Serializable]
    public class IntroLine
    {
        [TextArea(2, 4)]
        public string subtitle;

        public float duration = 5f;

        [Range(0, 3)]
        public int shotIndex;

        public float cameraMoveTime = 2f;
    }

    [Header("Televisions")]
    [SerializeField] private GameObject originalTV;
    [SerializeField] private GameObject introTV;
    [SerializeField] private Renderer tvScreen;
    [SerializeField] private Material screenOnMaterial;
    [SerializeField] private Material screenOffMaterial;

    [Header("Video")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private float prepareTimeout = 15f;

    [Header("Lighting")]
    [SerializeField] private Light tvSpotlight;
    [SerializeField] private Light tvPointLight;

    [Header("Cameras")]
    [SerializeField] private Camera cinematicCamera;
    [SerializeField] private Transform[] shots = new Transform[4];

    [Header("Daniel")]
    [SerializeField] private GameObject danielVisual;

    [Header("Subtitle Typing")]
[SerializeField] private float subtitleTypingSpeed = 0.035f;

[SerializeField] private float subtitleMinReadTime = 0.7f;


    [Header("TV Audio")]
    [SerializeField] private EventReference tvAmbienceEvent;
    [SerializeField] private Transform tvAudioPosition;

    private FMOD.Studio.EventInstance tvAmbienceInstance;
    [Header("Dialogue")]
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private GameObject subtitleBackground;
    [SerializeField] private EventReference voiceEvent;
    [SerializeField] private float newsLeadIn = 2f;
    [SerializeField] private float gapBetweenLines = 0.3f;
    private FMOD.Studio.EventInstance voiceInstance;
    [SerializeField] private Transform voicePosition;
    [SerializeField] private IntroLine[] lines =
    {
        new IntroLine {
            subtitle = "A couple of days ago, Tommy Ray died.",
            duration = 4f, shotIndex = 1
        },
        new IntroLine {
            subtitle = "We worked for the same company, lived in the same building, and were good friends.",
            duration = 6f, shotIndex = 2
        },
        new IntroLine {
            subtitle = "This morning, on my way to work, I walked to his apartment out of habit, expecting us to leave together.",
            duration = 8f, shotIndex = 3
        },
        new IntroLine {
            subtitle = "Then I remembered he was gone.",
            duration = 4f, shotIndex = 3
        },
        new IntroLine {
            subtitle = "Tommy and I had more in common than I'd like to admit... and that's what scares me.",
            duration = 7f, shotIndex = 3
        },
        new IntroLine {
            subtitle = "I think I've had enough TV for one night.",
            duration = 4f, shotIndex = 3
        }
    };

    [Header("Transitions")]
    [SerializeField] private CameraFade fade;
    [SerializeField] private float tvOffHold = 1f;

    private bool hasPlayed;
    private string videoError;
    private bool originalTVWasActive;
    private Material previousScreenMaterial;
    private float spotIntensity;
    private float pointIntensity;


[Header("Skip Intro")]
[SerializeField] private GameObject skipButtonUI;

private bool skipRequested;
private bool sequenceRunning;

private Coroutine currentCameraMove;

public void RequestSkip()
{
    if (!sequenceRunning)
        return;

    skipRequested = true;
    Debug.Log("[IntroTV] Skip requested.");
}

private void Update()
{
    if (sequenceRunning &&
        Input.GetKeyDown(KeyCode.Space))
    {
        RequestSkip();
    }
}

private IEnumerator TypeIntroSubtitle(
    string sentence,
    float totalDuration)
{
    subtitleText.richText = true;

    subtitleText.text = sentence ?? "";

    subtitleText.maxVisibleCharacters = 0;

    subtitleText.ForceMeshUpdate();

    int characterCount =
        subtitleText.textInfo.characterCount;

    float duration = Mathf.Max(
        0.1f,
        totalDuration
    );

    float typingDuration = Mathf.Min(
        characterCount * subtitleTypingSpeed,
        Mathf.Max(
            0.01f,
            duration - subtitleMinReadTime
        )
    );

    float elapsed = 0f;

    while (elapsed < duration && !skipRequested)
    {
        elapsed += Time.unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            elapsed /
            Mathf.Max(0.01f, typingDuration)
        );

        subtitleText.maxVisibleCharacters =
            Mathf.FloorToInt(
                characterCount * progress
            );

        yield return null;
    }

    subtitleText.maxVisibleCharacters =
        int.MaxValue;
}


private IEnumerator WaitOrSkip(float seconds)
{
    float elapsed = 0f;

    while (!skipRequested && elapsed < seconds)
    {
        elapsed += Time.unscaledDeltaTime;
        yield return null;
    }
}


    private void Awake()
    {
        if (introTV != null)
            introTV.SetActive(false);

        if (cinematicCamera != null)
            cinematicCamera.gameObject.SetActive(false);

        if (danielVisual != null)
            danielVisual.SetActive(false);

        if (subtitleText != null)
            subtitleText.text = "";

        if (subtitleBackground != null)
            subtitleBackground.SetActive(false);

        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
        }

        if (tvSpotlight != null)
            spotIntensity = tvSpotlight.intensity;

        if (tvPointLight != null)
            pointIntensity = tvPointLight.intensity;

        if (skipButtonUI != null)
             skipButtonUI.SetActive(false);
    }

    private void StartVoice()
    {
        StopVoice();

        if (voiceEvent.IsNull)
        {
            Debug.LogError("[IntroTV] Voice Event is not assigned.");
            return;
        }

        if (voicePosition == null)
        {
            Debug.LogError("[IntroTV] Voice Position is not assigned.");
            return;
        }

        voiceInstance = RuntimeManager.CreateInstance(voiceEvent);

        FMOD.RESULT positionResult = voiceInstance.set3DAttributes(
            RuntimeUtils.To3DAttributes(voicePosition.position)
        );

        Debug.Log("[IntroTV] Set 3D position: " + positionResult);

        FMOD.RESULT startResult = voiceInstance.start();

        Debug.Log("[IntroTV] Voice started: " + startResult);
    }

    private void StopVoice()
    {
        if (!voiceInstance.isValid())
            return;

        voiceInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        voiceInstance.release();
        voiceInstance = default;
    }
    private void StartTVSound()
    {
        StopTVSound();

        if (tvAmbienceEvent.IsNull)
        {
            Debug.LogWarning("[IntroTV] TV ambience event is not assigned.");
            return;
        }

        if (tvAudioPosition == null)
        {
            Debug.LogWarning("[IntroTV] TV audio position is not assigned.");
            return;
        }

        tvAmbienceInstance = RuntimeManager.CreateInstance(tvAmbienceEvent);

        RuntimeManager.AttachInstanceToGameObject(
            tvAmbienceInstance,
            tvAudioPosition
        );

        tvAmbienceInstance.start();
    }

    private void StopTVSound()
    {
        if (!tvAmbienceInstance.isValid())
            return;

        tvAmbienceInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        tvAmbienceInstance.release();
        tvAmbienceInstance = default;
    }

    private void ClearIntroSubtitles()
    {
        StopVoice();

        if (subtitleText != null)
            subtitleText.text = string.Empty;

        if (subtitleBackground != null)
            subtitleBackground.SetActive(false);

        if (subtitleText != null)
        {
            subtitleText.text = string.Empty;

            subtitleText.maxVisibleCharacters =
                int.MaxValue;
        }
    }
    public IEnumerator PlaySequence()
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.StartTrackAtState("Tommy", 0f);
        }
        else
        {
            Debug.LogError("[IntroTV] MusicManager not found.");
        }
        if (hasPlayed)
            yield break;

        if (originalTV == null || introTV == null ||
            tvScreen == null || videoPlayer == null ||
            cinematicCamera == null || fade == null ||
            shots == null || shots.Length < 4 ||
            subtitleText == null)
        {
            Debug.LogError(
                "[IntroTV] Missing references in Inspector."
            );
            yield break;
        }

        for (int i = 0; i < 4; i++)
        {
            if (shots[i] == null)
            {
                Debug.LogError("[IntroTV] Missing shot " + i);
                yield break;
            }
        }

        hasPlayed = true;
        skipRequested = false;
        sequenceRunning = true;

        if (skipButtonUI != null)
            skipButtonUI.SetActive(false);

        // Remember the original television state.
        originalTVWasActive = originalTV.activeSelf;

        // Intro begins under the existing black fade.
        fade.SetFadeImageActive(true);
        fade.SetFadeAlpha(1f);

        originalTV.SetActive(false);
        introTV.SetActive(true);
        StartTVSound();

        previousScreenMaterial = tvScreen.sharedMaterial;

        if (screenOnMaterial != null)
            tvScreen.sharedMaterial = screenOnMaterial;

        if (danielVisual != null)
            danielVisual.SetActive(true);

        if (tvSpotlight != null)
        {
            tvSpotlight.intensity = spotIntensity;
            tvSpotlight.enabled = true;
        }

        if (tvPointLight != null)
        {
            tvPointLight.intensity = pointIntensity;
            tvPointLight.enabled = true;
        }

        cinematicCamera.transform.SetPositionAndRotation(
            shots[0].position,
            shots[0].rotation
        );

        cinematicCamera.gameObject.SetActive(true);

        videoError = null;
        videoPlayer.errorReceived += OnVideoError;

        // Prepare the video before showing the TV.
        videoPlayer.Prepare();

        float preparationTime = 0f;

        while (!skipRequested &&
            !videoPlayer.isPrepared &&
            string.IsNullOrEmpty(videoError) &&
            preparationTime < prepareTimeout)
        {
            preparationTime += Time.unscaledDeltaTime;
            yield return null;
        }

        
if (videoPlayer.isPrepared &&
    string.IsNullOrEmpty(videoError))
{
    videoPlayer.waitForFirstFrame = true;
    videoPlayer.Play();

    Debug.Log("[IntroTV] Waiting for first video frame...");

    float firstFrameTimeout = 5f;
    float elapsed = 0f;

    while (!skipRequested &&
            videoPlayer.frame < 0 &&
           string.IsNullOrEmpty(videoError) &&
           elapsed < firstFrameTimeout)
    {
        elapsed += Time.unscaledDeltaTime;
        yield return null;
    }

    if (videoPlayer.frame >= 0)
    {
        // Keep the first frame visible while the scene fades in.
        videoPlayer.Pause();

        Debug.Log(
            "[IntroTV] First frame ready: " +
            videoPlayer.frame
        );
    }
    else
    {
        Debug.LogWarning(
            "[IntroTV] First frame was not confirmed."
        );
    }
}
else
{
    Debug.LogWarning(
        "[IntroTV] Video could not be prepared."
    );
}


        yield return fade.FadeIn();

if (videoPlayer.isPrepared && videoPlayer.isPaused)
{
    videoPlayer.Play();
}

// Let the news report establish the scene.
yield return WaitOrSkip(newsLeadIn);

        // Daniel's internal monologue.
        foreach (IntroLine line in lines)
        {
            if (skipRequested)
                break;

            if (line == null)
                continue;

            if (line.shotIndex >= 0 &&
                line.shotIndex < shots.Length &&
                shots[line.shotIndex] != null)
            {
                if (currentCameraMove != null)
                {
                    StopCoroutine(currentCameraMove);
                }

                currentCameraMove = StartCoroutine(
                    MoveCameraTo(
                        shots[line.shotIndex],
                        line.cameraMoveTime
                    )
                );
            }

            if (subtitleBackground != null)
    subtitleBackground.SetActive(true);

StartVoice();

yield return StartCoroutine(
    TypeIntroSubtitle(
        line.subtitle,
        line.duration
    )
);
            ClearIntroSubtitles();

            if (skipRequested)
                break;

            yield return WaitOrSkip(gapBetweenLines);

            StopVoice();

            subtitleText.text = "";

            if (subtitleBackground != null)
                subtitleBackground.SetActive(false);

            yield return new WaitForSeconds(gapBetweenLines);
        }

        // The last line has finished: TV OFF.
        ClearIntroSubtitles();
        TurnOffTV();

        yield return new WaitForSeconds(tvOffHold);

        // Hide the model swap with a black screen.
        yield return fade.FadeOut();
        if (currentCameraMove != null)
        {
            StopCoroutine(currentCameraMove);
            currentCameraMove = null;
        }
        cinematicCamera.gameObject.SetActive(false);

        if (danielVisual != null)
            danielVisual.SetActive(false);

        introTV.SetActive(false);
        originalTV.SetActive(originalTVWasActive);

        if (previousScreenMaterial != null)
            tvScreen.sharedMaterial = previousScreenMaterial;

        videoPlayer.errorReceived -= OnVideoError;

        Debug.Log("[IntroTV] World intro finished.");
        StopVoice();
        StopTVSound();

        if (skipButtonUI != null)
            skipButtonUI.SetActive(false);
        ClearIntroSubtitles();
        sequenceRunning = false;
    }

    private IEnumerator MoveCameraTo(
        Transform target,
        float duration)
    {
        if (duration <= 0f)
        {
            cinematicCamera.transform.SetPositionAndRotation(
                target.position,
                target.rotation
            );
            yield break;
        }

        Vector3 startPosition =
            cinematicCamera.transform.position;

        Quaternion startRotation =
            cinematicCamera.transform.rotation;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            cinematicCamera.transform.position =
                Vector3.Lerp(
                    startPosition,
                    target.position,
                    t
                );

            cinematicCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    target.rotation,
                    t
                );

            yield return null;
        }

        cinematicCamera.transform.SetPositionAndRotation(
            target.position,
            target.rotation
        );
    }

    private void TurnOffTV()
    {
        StopTVSound();
        if (videoPlayer != null)
            videoPlayer.Stop();

        if (screenOffMaterial != null && tvScreen != null)
            tvScreen.sharedMaterial = screenOffMaterial;

        if (tvSpotlight != null)
            tvSpotlight.enabled = false;

        if (tvPointLight != null)
            tvPointLight.enabled = false;

        Debug.Log("[IntroTV] TV switched OFF.");
    }

    private void OnVideoError(
        VideoPlayer source,
        string message)
    {
        videoError = message;
        Debug.LogError("[IntroTV] " + message);
    }
}
