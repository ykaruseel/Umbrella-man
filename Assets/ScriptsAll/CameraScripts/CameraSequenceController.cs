using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class CameraSequenceController : MonoBehaviour
{
    [SerializeField] private Camera cam1;
    [SerializeField] private Camera cam2;
    [SerializeField] private Camera cam3;
    [SerializeField] private Camera cam4;

    [SerializeField] private Camera cam5;

    [SerializeField] private CameraFade fade;

    [Header("Opening Cinematic")]
    [SerializeField]
    private bool playFirstFlyAtStartup = false;

    public IntroText introText;

    private CameraPathFly fly1;
    private CameraPathFly fly2;
    private CameraPathFly fly3;

    [SerializeField] private PlayerController playerController;

    [SerializeField]
    private TrashQuestIntroSequence trashQuestIntroSequence;

    [SerializeField] private float defaultFOV = 50f;

    private const string FOV = "CameraFOV";

    private bool intro;
    [SerializeField]
    private GameObject skipHint;
    [SerializeField]
    private float skipHintVisibleTime = 2f;

    [SerializeField]
    private float skipHintFadeDuration = 0.5f;

    private CanvasGroup skipHintCanvasGroup;

    private bool finalTransitionStarted = false;

    private bool deferredFirstFlyPlayed = false;
    private bool deferredFirstFlyFinished = false;  

    private bool returningFromBackyard = false;

    [Header("Intro Video")]
    
[SerializeField]
private IntroVideoSequence introVideoSequence;

[Header("World TV Intro")]
[SerializeField]
private IntroTVWorldSequence worldTVIntro;

    private void Awake()
    {
        returningFromBackyard =
            SceneTransitionState.HasPendingTransition &&
            SceneTransitionState.SpawnPointID ==
            "MainSceneEntranceFromBackyard";
    }
        

void Start()
{

if (QuestDebugConsole.IsCheckpointRestorePending)
{
    Debug.Log(
        "[CameraSequence] Debug checkpoint detected. " +
        "Skipping normal intro."
    );

    intro = false;
    finalTransitionStarted = true;

    // Hide the old intro skip UI.
    if (skipHint != null)
    {
        skipHint.SetActive(false);
    }

    // Stop intro camera setup.
    DisableAllCameras();

    // Restore the normal gameplay cameras.
    if (cam3 != null)
        cam3.gameObject.SetActive(true);

    if (cam4 != null)
        cam4.gameObject.SetActive(true);

    // Remove the black intro fade.
    if (fade != null)
    {
        fade.SetFadeAlpha(0f);
        fade.SetFadeImageActive(false);
    }

    // Restore ordinary gameplay.
    if (playerController != null)
    {
        playerController.isCinematic = false;
        playerController.SetCanMove(true);
    }

    Pause.canPause = true;

    return;
}

     if (returningFromBackyard)
    {
        Debug.Log(
            "[CameraSequence] Returned from Backyard. " +
            "Skipping opening cinematic."
        );

        intro = false;
        finalTransitionStarted = true;

        if (skipHint != null)
        {
            skipHint.SetActive(false);
        }

        DisableAllCameras();

        if (cam3 != null)
            cam3.gameObject.SetActive(true);

        if (cam4 != null)
            cam4.gameObject.SetActive(true);

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.EnsureMusicPlaying();
        }

        return;
    }
    Pause.canPause = false;
    intro = true;

    finalTransitionStarted = false;

    if (skipHint != null)
    {
        skipHint.SetActive(true);

        skipHintCanvasGroup =
            skipHint.GetComponent<CanvasGroup>();

        if (skipHintCanvasGroup != null)
        {
            skipHintCanvasGroup.alpha = 1f;

            StartCoroutine(
                HideSkipHintRoutine()
            );
        }
    }

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetVolumeImmediate(0f);
        }

        playerController.isCinematic = true;
        playerController.SetCanMove(false);    

        float savedFOV = PlayerPrefs.GetFloat(FOV, defaultFOV);

        cam1.fieldOfView = savedFOV;
        cam2.fieldOfView = savedFOV;
        cam5.fieldOfView = savedFOV;

        fly1 = cam1.GetComponent<CameraPathFly>();
        fly2 = cam2.GetComponent<CameraPathFly>();
        fly3 = cam5.GetComponent<CameraPathFly>();
        
        DisableAllCameras();

        // Skip both old opening cameras.
        // Start directly with Daniel sitting on the sofa.
        BeginFinalTransition(true);

    }

void OnFirstFinished()
{
    fly1.OnPathFinished -= OnFirstFinished;
    StartCoroutine(SwitchToSecond());
}
    IEnumerator SwitchToSecond()
    {
        yield return fade.FadeOut();

        cam1.gameObject.SetActive(false);
        cam2.gameObject.SetActive(true);

        fly2.OnPathFinished += OnSecondFinished;

        yield return fade.FadeIn();
    }

    void OnSecondFinished()
    {
        fly2.OnPathFinished -= OnSecondFinished;

        BeginFinalTransition();
    }


IEnumerator SwitchToFinal(bool skipFadeOut = false)
{
    if (skipFadeOut)
    {
        fade.SetFadeImageActive(true);
        fade.SetFadeAlpha(1f);
    }
    else
    {
        yield return fade.FadeOut();
    }

    // Disable the old cinematic fly cameras.
    if (cam1 != null) cam1.gameObject.SetActive(false);
    if (cam2 != null) cam2.gameObject.SetActive(false);

    playerController.isCinematic = true;
    playerController.SetCanMove(false);
    Pause.canPause = false;

    // Prepare seated gameplay camera position.
    if (trashQuestIntroSequence != null)
    {
        trashQuestIntroSequence.PrepareSeatedPose();
    }

    intro = false;

    // IMPORTANT:
    // Disable gameplay cameras during the world intro.
    if (cam3 != null) cam3.gameObject.SetActive(false);
    if (cam4 != null) cam4.gameObject.SetActive(false);

    // Play the 3D TV cutscene.
    if (worldTVIntro != null)
    {
        Debug.Log("[INTRO] Starting 3D TV cutscene");

        yield return StartCoroutine(
            worldTVIntro.PlaySequence()
        );

        Debug.Log("[INTRO] 3D TV cutscene finished");
    }
    else
    {
        Debug.LogWarning(
            "[INTRO] World TV intro is not assigned!"
        );
    }

    // The world intro ends on a black screen.
    // Now return to the normal gameplay cameras.
    if (cam3 != null) cam3.gameObject.SetActive(true);
    if (cam4 != null) cam4.gameObject.SetActive(true);

    // Restore normal music.
    if (MusicManager.Instance != null)
    {
        MusicManager.Instance.EnsureMusicPlaying();
        MusicManager.Instance.FadeToVolume(1f, 1.2f);
    }

    // Reveal the seated gameplay camera.
    yield return fade.FadeIn();

    // Daniel stands up, looks at bottles,
    // and starts the Collect the Trash quest.
    if (trashQuestIntroSequence != null)
    {
        yield return StartCoroutine(
            trashQuestIntroSequence.PlaySequence()
        );
    }
    else
    {
        if (QuestManagerV2.Instance != null)
        {
            QuestManagerV2.Instance.StartQuestSequence();
        }

        playerController.isCinematic = false;
        playerController.SetCanMove(true);
        Pause.canPause = true;
    }

    StartCoroutine(ShowInitialTutorialHints());
}
    private IEnumerator ShowInitialTutorialHints()
    {
        if (TutorialManager.Instance == null)
            yield break;

        TutorialManager.Instance.ShowHint(
            HintType.Move
        );

        // Ждём, пока первая подсказка успеет показаться и исчезнуть.
        yield return new WaitForSeconds(8f);

        TutorialManager.Instance.ShowHint(
            HintType.Interact
        );
    }
    void DisableAllCameras()
    {
        cam1.gameObject.SetActive(false);
        cam2.gameObject.SetActive(false);
        cam3.gameObject.SetActive(false);
        cam4.gameObject.SetActive(false);
        cam5.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (intro &&
            !finalTransitionStarted &&
            Input.GetKeyDown(KeyCode.E))
        {
            SkipOpeningCinematic();
        }
    }

    public void StartThirdAnim()
    {
        Pause.canPause = false;
        DisableAllCameras();

        cam5.gameObject.SetActive(true);
        StartCoroutine(fade.FadeIn());

        fly3.OnPathFinished += OnThirdFinished;
    }

    private void OnThirdFinished()
    {
        fly3.OnPathFinished -= OnThirdFinished;
        StartCoroutine(ThirdAnimFinish());
    }

    private IEnumerator ThirdAnimFinish()
    {
        yield return fade.FadeOut();
        
        //cam5.gameObject.SetActive(false);

        cam5.enabled = false;

        cam3.gameObject.SetActive(true);
        cam4.gameObject.SetActive(true);

        yield return fade.FadeIn();

        yield return cam5.GetComponent<IntroText>().SequenceRoutine(0f);

        playerController.isCinematic = false;
        playerController.SetCanMove(true);
        Pause.canPause = true;

    }

    private void SkipOpeningCinematic()
    {
        if (!intro || finalTransitionStarted)
            return;

        BeginFinalTransition();
    }


private void BeginFinalTransition(bool skipFadeOut = false)
    {
        if (finalTransitionStarted)
            return;

        finalTransitionStarted = true;
        intro = false;

        if (skipHint != null)
        {
            skipHint.SetActive(false);
        }

        if (fly1 != null)
        {
            fly1.OnPathFinished -= OnFirstFinished;
        }

        if (fly2 != null)
        {
            fly2.OnPathFinished -= OnSecondFinished;
        }

        StopAllCoroutines();

StartCoroutine(SwitchToFinal(skipFadeOut));
    }

        private IEnumerator HideSkipHintRoutine()
    {
        yield return new WaitForSeconds(
            skipHintVisibleTime
        );

        if (skipHintCanvasGroup == null)
            yield break;

        float elapsed = 0f;
        float startAlpha =
            skipHintCanvasGroup.alpha;

        while (elapsed < skipHintFadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / skipHintFadeDuration
            );

            skipHintCanvasGroup.alpha =
                Mathf.Lerp(
                    startAlpha,
                    0f,
                    t
                );

            yield return null;
        }

        skipHintCanvasGroup.alpha = 0f;

        skipHint.SetActive(false);
    }

    
private void OnDeferredFirstFlyFinished()
{
    deferredFirstFlyFinished = true;
}



public IEnumerator PlayDeferredFirstFly()
{
    if (deferredFirstFlyPlayed)
        yield break;

    if (cam1 == null || cam2 == null ||
        cam3 == null || cam4 == null ||
        fade == null)
    {
        Debug.LogWarning(
            "[CameraSequence] Missing camera references."
        );
        yield break;
    }

    if (fly1 == null)
        fly1 = cam1.GetComponent<CameraPathFly>();

    if (fly2 == null)
        fly2 = cam2.GetComponent<CameraPathFly>();

    if (fly1 == null || fly2 == null ||
        fly1.points == null || fly1.points.Count < 4 ||
        fly2.points == null || fly2.points.Count < 4)
    {
        Debug.LogWarning(
            "[CameraSequence] Deferred paths are not configured."
        );
        yield break;
    }

    deferredFirstFlyPlayed = true;

    // Hide gameplay cameras.
    yield return StartCoroutine(fade.FadeOut());

    DisableAllCameras();

    // First cinematic: camera fly.
    yield return StartCoroutine(
        PlayDeferredCamera(cam1, fly1)
    );

    // Second cinematic: bed sequence.
    yield return StartCoroutine(
        PlayDeferredCamera(cam2, fly2)
    );

    // Return to gameplay cameras.
    cam3.gameObject.SetActive(true);
    cam4.gameObject.SetActive(true);

    yield return StartCoroutine(fade.FadeIn());

    Debug.Log(
        "[CameraSequence] Deferred cinematic completed."
    );
}

private IEnumerator PlayDeferredCamera(
    Camera targetCamera,
    CameraPathFly path)
{
    bool finished = false;

    System.Action onFinished = () =>
    {
        finished = true;
    };

    path.OnPathFinished += onFinished;

    targetCamera.gameObject.SetActive(true);

    yield return StartCoroutine(fade.FadeIn());

    float timeout = 120f;

    while (!finished && timeout > 0f)
    {
        timeout -= Time.deltaTime;
        yield return null;
    }

    path.OnPathFinished -= onFinished;

    if (!finished)
    {
        Debug.LogWarning(
            "[CameraSequence] Deferred camera timed out."
        );
    }

    yield return StartCoroutine(fade.FadeOut());

    targetCamera.gameObject.SetActive(false);
}

}
