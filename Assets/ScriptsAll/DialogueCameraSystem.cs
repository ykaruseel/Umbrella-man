using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

// Dialogue shots use cuts. Non-dialogue camera blends (intro etc.) are restored afterwards.
public class DialogueCameraSystem : MonoBehaviour
{
    [Header("Player Camera (Standard Perspective)")]
    public CinemachineCamera playerCamera;

    [Header("Character Cameras (0 = Daniel, 1 = Lester/Margot)")]
    public CinemachineCamera[] characterCameras = new CinemachineCamera[2];

    [Header("B-Roll Cameras (Random Shots)")]
    public CinemachineCamera[] bRollCameras;

    [Header("Randomness Settings")]
    [Range(0, 100)] public int bRollChancePercent = 30;
    public int minLinesBetweenBRoll = 2;

    [Header("Dialogue cuts (Cinemachine 3)")]
    [SerializeField] private bool useHardCuts = true;
    [SerializeField] private CinemachineBrain brain;

    private int linesSinceLastBRoll;
    private bool isDialogueActive;
    private bool overrideApplied;
    private CinemachineBlendDefinition originalBlend;
    private CinemachineBlenderSettings originalCustomBlends;
    private Coroutine restoreCoroutine;

    private void Start() => TurnOffAllCameras();

    public void StartDialogue()
    {
        if (restoreCoroutine != null)
        {
            StopCoroutine(restoreCoroutine);
            restoreCoroutine = null;
        }
        if (useHardCuts) ApplyCutMode();
        isDialogueActive = true;
        linesSinceLastBRoll = minLinesBetweenBRoll;
        if (playerCamera != null) playerCamera.Priority = 0;
    }

    private void ApplyCutMode()
    {
        if (overrideApplied) return;
        if (brain == null && Camera.main != null)
            brain = Camera.main.GetComponent<CinemachineBrain>();
        if (brain == null) brain = FindFirstObjectByType<CinemachineBrain>();
        if (brain == null)
        {
            Debug.LogWarning("[DialogueCameraSystem] CinemachineBrain missing; cuts cannot be enforced.", this);
            return;
        }
        originalBlend = brain.DefaultBlend;
        originalCustomBlends = brain.CustomBlends;
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        brain.CustomBlends = null;
        // Stop an already ongoing blend when dialogue starts.
        brain.ActiveBlend = null;
        overrideApplied = true;
    }

    public void NextLine(string speakerName)
    {
        if (!isDialogueActive) return;
        TurnOffAllCameras();
        linesSinceLastBRoll++;

        if (bRollCameras != null && bRollCameras.Length > 0 &&
            linesSinceLastBRoll >= Mathf.Max(1, minLinesBetweenBRoll) &&
            Random.Range(0, 100) < bRollChancePercent)
        {
            var shot = bRollCameras[Random.Range(0, bRollCameras.Length)];
            if (shot != null)
            {
                shot.Priority = 100;
                linesSinceLastBRoll = 0;
                return;
            }
        }

        int idx =
        (speakerName == "Lester" ||
        speakerName == "Old Margo" ||
        speakerName == "Old Man")
            ? 1
            : 0;
        if (characterCameras != null && idx < characterCameras.Length && characterCameras[idx] != null)
            characterCameras[idx].Priority = 100;
        else if (characterCameras != null && characterCameras.Length > 0 && characterCameras[0] != null)
            characterCameras[0].Priority = 100;
    }

    public void EndDialogue()
    {
        isDialogueActive = false;
        TurnOffAllCameras();
        if (playerCamera != null) playerCamera.Priority = 100;
        // Keep Cut through the coming LateUpdate camera switch, then restore the intro blend.
        if (restoreCoroutine != null) StopCoroutine(restoreCoroutine);
        restoreCoroutine = StartCoroutine(RestoreAfterCameraSwitch());
    }

    private IEnumerator RestoreAfterCameraSwitch()
    {
        yield return new WaitForEndOfFrame();
        if (!isDialogueActive) RestoreCutMode();
        restoreCoroutine = null;
    }

    private void RestoreCutMode()
    {
        if (!overrideApplied) return;
        if (brain != null)
        {
            brain.DefaultBlend = originalBlend;
            brain.CustomBlends = originalCustomBlends;
        }
        overrideApplied = false;
    }

    private void OnDisable()
    {
        isDialogueActive = false;
        RestoreCutMode();
    }

    private void TurnOffAllCameras()
    {
        if (characterCameras != null)
            foreach (var cam in characterCameras) if (cam != null) cam.Priority = 0;
        if (bRollCameras != null)
            foreach (var cam in bRollCameras) if (cam != null) cam.Priority = 0;
    }
}
