using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Only available in the Editor / Development Build. F8 opens the testing console.
// A checkpoint always reloads MainScene first, so coroutines and quest state do not leak.
[DefaultExecutionOrder(-2000)]
public sealed class QuestDebugConsole : MonoBehaviour
{
    [Serializable]
    public class ObjectPose
    {
        public Transform objectToPlace;
        public Transform targetPose;
    }

    [Serializable]
    public class Checkpoint
    {
        public string label = "Checkpoint";
        public string questID = "Q_MARGOT";
        [Tooltip("Player floor-level spawn in MainScene, near the quest")]
        public Transform playerSpawn;
        [Tooltip("World objects required for this stage; also ensure their physics is correct")]
        public GameObject[] enableObjects;
        [Tooltip("Old cutscenes, barriers, quest-only props to switch off")]
        public GameObject[] disableObjects;
        [Tooltip("Optional: reset door / prop poses to editor-defined anchors")]
        public ObjectPose[] placeObjects;
        [Tooltip("Optional hand-authored checkpoint logic, e.g. scene state setup")]
        public UnityEvent onPrepared;
    }

    [Header("Debug startup: deactivate these before their Start() runs")]
    [SerializeField] private GameObject[] disableIntroWhenJumping;
    [Header("Checkpoints in MainScene")]
    [SerializeField] private Checkpoint[] checkpoints = Array.Empty<Checkpoint>();
    [Header("Ground snapping: select FLOOR layers only")]
    [SerializeField] private LayerMask walkableFloorLayers = ~0;
    [SerializeField, Min(0.5f)] private float probeHeight = 2f;
    [SerializeField, Min(1f)] private float probeDistance = 6f;
    [Header("Console")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F8;

    private static int pendingIndex = -1;

    public static bool IsCheckpointRestorePending
    {
        get
        {
    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            return pendingIndex >= 0;
    #else
            return false;
    #endif
        }
    }

    private bool visible;
    private bool confirmFastComplete;
    private Vector2 scroll;
    private Rect consoleRect = new Rect(16, 16, 450, 470);
    private CursorLockMode priorCursorMode;
    private bool priorCursorVisibility;
    private PlayerController frozenConsolePlayer;

    private void Awake()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (pendingIndex >= 0)
        {
            if (disableIntroWhenJumping != null)
                foreach (GameObject root in disableIntroWhenJumping)
                    if (root != null) root.SetActive(false);
        }
#else
        enabled = false;
#endif
    }

    private void Start()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (pendingIndex >= 0)
            StartCoroutine(ApplyPendingCheckpoint());
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Input.GetKeyDown(toggleKey)) ShowConsole(!visible);
#endif
    }

    private void ShowConsole(bool show)
    {
        if (visible == show) return;
        visible = show;
        confirmFastComplete = false;
        if (show)
        {
            priorCursorMode = Cursor.lockState;
            priorCursorVisibility = Cursor.visible;
            frozenConsolePlayer = FindFirstObjectByType<PlayerController>();
            // Never interrupt or unlock a running cutscene.
            DialogueManager dm = FindFirstObjectByType<DialogueManager>();
            if ((frozenConsolePlayer != null && frozenConsolePlayer.isCinematic) ||
                (dm != null && dm.IsDialogueActive()))
            {
                visible = false;
                Debug.LogWarning("[QuestDebug] Open console only when the player is free, not in a dialogue/cutscene.", this);
                return;
            }
            if (frozenConsolePlayer != null) frozenConsolePlayer.SetCanMove(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            if (frozenConsolePlayer != null) frozenConsolePlayer.SetCanMove(true);
            frozenConsolePlayer = null;
            Cursor.lockState = priorCursorMode;
            Cursor.visible = priorCursorVisibility;
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnGUI()
    {
        if (!visible) return;
        consoleRect = GUI.Window(GetInstanceID(), consoleRect, DrawWindow, "UMBRELLA - QUEST DEBUG (F8)");
    }

    private void DrawWindow(int id)
    {
        GUILayout.Label("Jump = reload scene + prepare checkpoint + activate QuestData");
        GUILayout.Label("Use from a clean MainScene. Never save gameplay with this open.");
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(290));
        for (int i = 0; i < checkpoints.Length; i++)
        {
            Checkpoint cp = checkpoints[i];
            if (cp == null) continue;
            string label = string.IsNullOrWhiteSpace(cp.label) ? cp.questID : cp.label;
            if (GUILayout.Button($"{label}   [{cp.questID}]", GUILayout.Height(30)))
                JumpTo(i);
        }
        GUILayout.EndScrollView();
        GUILayout.Space(8);
        if (GUILayout.Button("Fast-complete CURRENT quest (debug only)", GUILayout.Height(27)))
        {
            if (!confirmFastComplete) confirmFastComplete = true;
            else
            {
                confirmFastComplete = false;
                if (QuestManagerV2.Instance != null)
                    QuestManagerV2.Instance.DebugCompleteCurrentQuest();
            }
        }
        if (confirmFastComplete)
            GUILayout.Label("Press again to confirm. This DOES NOT simulate all scene side-effects!");
        if (GUILayout.Button("Close (F8)", GUILayout.Height(26))) ShowConsole(false);
        GUI.DragWindow(new Rect(0, 0, 450, 22));
    }

    private void JumpTo(int index)
    {
        if (index < 0 || index >= checkpoints.Length) return;
        Checkpoint cp = checkpoints[index];
        if (cp == null || string.IsNullOrWhiteSpace(cp.questID) || cp.playerSpawn == null)
        {
            Debug.LogError("[QuestDebug] Checkpoint must have Quest ID and Player Spawn.", this);
            return;
        }
        pendingIndex = index;
        Time.timeScale = 1f;
        Pause.isPaused = false;
        ShowConsole(false);
        Scene scene = SceneManager.GetActiveScene();
        Debug.Log($"[QuestDebug] Reloading '{scene.name}' for {cp.questID}...");
        SceneManager.LoadScene(scene.name, LoadSceneMode.Single);
    }

    private IEnumerator ApplyPendingCheckpoint()
    {
        // Every Awake/Start has now run; QuestUIV2.Start() may reset its alpha.
        yield return null;
        int index = pendingIndex;
        pendingIndex = -1;
        if (index < 0 || index >= checkpoints.Length) yield break;
        Checkpoint cp = checkpoints[index];
        if (cp == null || cp.playerSpawn == null) yield break;
        if (cp.disableObjects != null)
            foreach (GameObject go in cp.disableObjects)
                if (go != null) go.SetActive(false);
        if (cp.enableObjects != null)
            foreach (GameObject go in cp.enableObjects)
                if (go != null) go.SetActive(true);
        if (cp.placeObjects != null)
            foreach (ObjectPose pose in cp.placeObjects)
                if (pose != null && pose.objectToPlace != null && pose.targetPose != null)
                    pose.objectToPlace.SetPositionAndRotation(pose.targetPose.position, pose.targetPose.rotation);

        Physics.SyncTransforms();
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || !TryPlacePlayer(player, cp.playerSpawn))
        {
            Debug.LogError("[QuestDebug] No valid grounded player spawn; checkpoint NOT activated.", this);
            yield break;
        }
        Pause.canPause = true;
        Pause.isPaused = false;
        Time.timeScale = 1f;
        player.isCinematic = false;
        player.SetCanMove(true);
        if (QuestManagerV2.Instance == null ||
            !QuestManagerV2.Instance.ActivateQuestByID(cp.questID, true))
        {
            Debug.LogError($"[QuestDebug] Quest '{cp.questID}' not in Quest Sequence.", this);
            yield break;
        }
        cp.onPrepared?.Invoke();
        Debug.Log($"[QuestDebug] Loaded grounded checkpoint: {cp.label} ({cp.questID})", this);
    }

    private bool TryPlacePlayer(PlayerController player, Transform spawn)
    {
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc == null) return false;
        bool originallyEnabled = cc.enabled;
        cc.enabled = false;
        Vector3 origin = spawn.position + Vector3.up * probeHeight;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, probeDistance,
            walkableFloorLayers, QueryTriggerInteraction.Ignore);
        float closestDistance = float.PositiveInfinity;
        bool found = false;
        Vector3 grounded = spawn.position;
        foreach (RaycastHit hit in hits)
        {
            if (Vector3.Dot(hit.normal, Vector3.up) < 0.65f) continue;
            if (hit.distance >= closestDistance) continue;
            closestDistance = hit.distance;
            // CharacterController bottom = transform.y + center.y - height/2 (scale 1).
            grounded.y = hit.point.y + cc.height * 0.5f - cc.center.y + cc.skinWidth + 0.03f;
            found = true;
        }
        if (found)
        {
            player.transform.SetPositionAndRotation(grounded, Quaternion.Euler(0, spawn.eulerAngles.y, 0));
            player.SetRotation(spawn.eulerAngles.y, 0f);
        }
        cc.enabled = originallyEnabled;
        return found;
    }
#endif
}
