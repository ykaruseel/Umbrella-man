using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

public class ProveIdentityFinale : MonoBehaviour
{
    [Header("Quest")]
    [SerializeField] private string currentQuestID =
        "Q_PROVE_IDENTITY";

    [SerializeField] private string completionTargetID =
        "PROVE_IDENTITY_COMPLETE";

    [SerializeField] private string nextQuestID =
        "Q_FIND_PLACE";

    [Header("References")]
    [SerializeField] private ProveIdentityController identityController;
    [SerializeField] private PlayerController player;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Lester")]
    [SerializeField] private Transform lester;
    [SerializeField] private Animator lesterAnimator;

    [Header("Cameras")]
    [SerializeField] private CinemachineBrain brain;
    [SerializeField] private CinemachineCamera finaleCamera;
    [SerializeField] private CinemachineCamera lesterShot;

    [Header("Wall")]
    [SerializeField] private Transform wallShot;
    [SerializeField] private Transform wallLookTarget;
    [SerializeField] private GameObject wallWriting;
    [SerializeField] private Light wallRevealLight;

    [Header("Timing")]
    [SerializeField] private float cameraBlendDuration = 0.8f;
    [SerializeField] private float wallTravelDuration = 2f;
    [SerializeField] private float wallHoldDuration = 2.5f;

    [Range(0f, 1f)]
    [SerializeField] private float revealMoment = 0.35f;

    [SerializeField] private float wallFieldOfView = 55f;

    [Header("Dialogue")]
    [SerializeField] private DialogueLine[] finalDialogue =
    {
        new DialogueLine
        {
            speakerName = "Lester",
            sentence = "That's what I thought."
        },
        new DialogueLine
        {
            speakerName = "Daniel",
            sentence = "This can't be happening."
        },
        new DialogueLine
        {
            speakerName = "Lester",
            sentence =
                "I think you're supposed to be somewhere else. Look at the wall."
        }
    };

    private bool finaleStarted;
    private bool wallRevealed;

    private void Awake()
    {
        if (finaleCamera != null)
            finaleCamera.Priority = 0;

        if (wallWriting != null)
            wallWriting.SetActive(false);

        if (wallRevealLight != null)
            wallRevealLight.enabled = false;
    }

    public void BeginFinale()
    {
        if (finaleStarted)
            return;

        if (QuestManagerV2.Instance == null ||
            !QuestManagerV2.Instance.IsQuestActive(currentQuestID))
        {
            return;
        }

        if (identityController == null ||
            player == null ||
            dialogueManager == null ||
            lester == null ||
            brain == null ||
            finaleCamera == null ||
            lesterShot == null ||
            wallShot == null ||
            wallLookTarget == null ||
            wallWriting == null ||
            wallRevealLight == null ||
            finalDialogue == null ||
            finalDialogue.Length == 0)
        {
            Debug.LogError(
                "[ProveIdentityFinale] Missing references!"
            );

            return;
        }

        finaleStarted = true;

        StartCoroutine(FinaleRoutine());
    }

    private IEnumerator FinaleRoutine()
    {
        Debug.Log("[ProveIdentityFinale] Finale started.");

        bool previousCanPause = Pause.canPause;

        Pause.canPause = false;

        // Освобождаем руку от последнего предмета.
        identityController.DropHeldProof();

        // Блокируем управление.
        player.SetCanMove(false);
        player.isCinematic = true;
        player.ResetMovementVelocity();

        // Сохраняем оригинальные настройки Cinemachine.
        var previousBlend = brain.DefaultBlend;
        var previousCustomBlends = brain.CustomBlends;

        brain.CustomBlends = null;

        brain.DefaultBlend = new CinemachineBlendDefinition(
            CinemachineBlendDefinition.Styles.EaseInOut,
            cameraBlendDuration
        );

        // Начинаем с уже существующего ракурса Лестера.
        finaleCamera.transform.SetPositionAndRotation(
            lesterShot.transform.position,
            lesterShot.transform.rotation
        );

        finaleCamera.Lens = lesterShot.Lens;
        finaleCamera.Priority = 150;

        yield return new WaitForEndOfFrame();
        yield return new WaitForSeconds(cameraBlendDuration);

        // Не позволяем старой системе диалога менять камеры.
        DialogueCameraSystem previousCameraSystem =
            dialogueManager.currentCameraSystem;

        dialogueManager.currentCameraSystem = null;

        dialogueManager.SetTemporaryLester(
            lester,
            lesterAnimator
        );

        // Финальный диалог.
        dialogueManager.StartDialogue(finalDialogue);

        while (dialogueManager.IsDialogueActive())
        {
            yield return null;
        }

        // Ждём исчезновения субтитров.
        while (dialogueManager.dialoguePanel != null &&
               dialogueManager.dialoguePanel.activeInHierarchy)
        {
            yield return null;
        }

        dialogueManager.RestoreOriginalLester();

        dialogueManager.currentCameraSystem =
            previousCameraSystem;

        // Поворот Лестера и движение камеры.
        yield return StartCoroutine(MoveCameraToWall());

        // Даём игроку прочитать надпись.
        yield return new WaitForSeconds(wallHoldDuration);

        // Возвращаем камеру игрока.
        finaleCamera.Priority = 0;

        yield return new WaitForEndOfFrame();

        yield return new WaitForSeconds(cameraBlendDuration);

        // Возвращаем настройки камеры.
        brain.DefaultBlend = previousBlend;
        brain.CustomBlends = previousCustomBlends;

        player.ResetMovementVelocity();
        player.isCinematic = false;
        player.SetCanMove(true);

        Pause.canPause = previousCanPause;

        // Завершаем последний технический этап квеста.
        QuestManagerV2 manager = QuestManagerV2.Instance;

        manager.ProcessAction(
            completionTargetID,
            GoalType.ReachPoint
        );

        // Ждём активации следующего квеста.
        float timeout = 8f;

        while (!manager.IsQuestActive(nextQuestID) &&
               timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        if (manager.IsQuestActive(nextQuestID))
        {
            identityController.ReleaseExit();

            Debug.Log(
                "[ProveIdentityFinale] Find Your Place activated."
            );
        }
        else
        {
            Debug.LogError(
                "[ProveIdentityFinale] Next quest was not activated!"
            );
        }
    }

    private IEnumerator MoveCameraToWall()
    {
        Vector3 startPosition =
            finaleCamera.transform.position;

        Quaternion startRotation =
            finaleCamera.transform.rotation;

        Vector3 endPosition = wallShot.position;

        Quaternion endRotation = wallShot.rotation;

        Quaternion lesterStartRotation = lester.rotation;

        Vector3 direction =
            wallLookTarget.position - lester.position;

        direction.y = 0f;

        Quaternion lesterEndRotation = lesterStartRotation;

        if (direction.sqrMagnitude > 0.001f)
        {
            lesterEndRotation = Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );
        }

        float startFov = finaleCamera.Lens.FieldOfView;

        float duration = Mathf.Max(0.01f, wallTravelDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            finaleCamera.transform.position =
                Vector3.Lerp(
                    startPosition,
                    endPosition,
                    smoothT
                );

            finaleCamera.transform.rotation =
                Quaternion.Slerp(
                    startRotation,
                    endRotation,
                    smoothT
                );

            lester.rotation = Quaternion.Slerp(
                lesterStartRotation,
                lesterEndRotation,
                smoothT
            );

            var lens = finaleCamera.Lens;

            lens.FieldOfView = Mathf.Lerp(
                startFov,
                wallFieldOfView,
                smoothT
            );

            finaleCamera.Lens = lens;

            if (!wallRevealed && t >= revealMoment)
            {
                RevealWall();
            }

            yield return null;
        }

        lester.rotation = lesterEndRotation;

        finaleCamera.transform.SetPositionAndRotation(
            endPosition,
            endRotation
        );

        RevealWall();
    }

    private void RevealWall()
    {
        if (wallRevealed)
            return;

        wallRevealed = true;

        wallWriting.SetActive(true);
        wallRevealLight.enabled = true;

        Debug.Log("[ProveIdentityFinale] Wall revealed.");
    }
}