using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public class SaveManager : MonoBehaviour
{
    public const string SaveFileName = "gamesave.json";
    private const string GameplayScene = "Prototype";
    private const string MenuScene = "MainMenu";
    private static SaveManager instance;

    private SaveData pendingLoad;
    private string checkpointId;
    private readonly HashSet<SaveTrigger> occupiedCheckpoints = new();
    private SaveTrigger visitedCheckpoint;
    private bool ready;
    private bool initializedScene;
    private bool changingScene;
    private bool hasUnsavedProgress;
    private SaveFeedback feedback;

    public static SaveManager Instance
    {
        get
        {
            if (instance == null)
                instance = new GameObject("SaveManager").AddComponent<SaveManager>();
            return instance;
        }
    }

    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public bool HasFile => File.Exists(SavePath);
    public bool HasValidSave => TryRead(SavePath, out _);
    public bool HasUnsavedProgress => hasUnsavedProgress || BaseProfessors.IsAnyMinigameActive ||
        Amozesh.IsAnyDialogueActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        _ = Instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        // With scene reload disabled, Play can begin without a sceneLoaded event.
        if (!initializedScene)
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (Keyboard.current?.jKey.wasPressedThisFrame == true && TryDeleteSave())
            ReturnToMainMenu();
    }
#endif

    internal static bool TryRead(string path, out SaveData data)
    {
        data = null;
        if (!File.Exists(path)) return false;

        try
        {
            var candidate = new SaveData();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), candidate);
            if (candidate.playerID < 0 || candidate.playerID > 1 || candidate.taskCompleted == null)
                return false;

            if (candidate.version == 0 &&
                (candidate.taskCompleted.Length == SaveData.TaskCount ||
                 candidate.taskCompleted.Length == SaveData.TaskCount + 1))
            {
                // Older saves used the same task order with one extra flag in Prototype.
                Array.Resize(ref candidate.taskCompleted, SaveData.TaskCount);
                candidate.checkpointId = string.Empty;
                candidate.version = SaveData.CurrentVersion;
            }

            if (candidate.version != SaveData.CurrentVersion ||
                candidate.taskCompleted.Length != SaveData.TaskCount ||
                (!string.IsNullOrEmpty(candidate.checkpointId) && string.IsNullOrWhiteSpace(candidate.checkpointId)))
                return false;

            data = candidate;
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            return false;
        }
    }

    internal static void WriteSave(string path, SaveData data)
    {
        string temporaryPath = path + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try
        {
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data));
            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    internal void EnterCheckpoint(SaveTrigger checkpoint)
    {
        if (!ready || changingScene || !occupiedCheckpoints.Add(checkpoint)) return;
        if (visitedCheckpoint == null)
            Feedback.PlayRestroomFlush();
        if (visitedCheckpoint == null || checkpoint.IsDefaultCheckpoint)
            visitedCheckpoint = checkpoint;
    }

    internal void ExitCheckpoint(SaveTrigger checkpoint) => occupiedCheckpoints.Remove(checkpoint);

    internal static void CancelCheckpointVisit(SaveTrigger checkpoint)
    {
        // Disabling or unloading the trigger does not count as leaving it.
        if (instance == null || !instance.occupiedCheckpoints.Remove(checkpoint) ||
            instance.occupiedCheckpoints.Count != 0) return;

        instance.visitedCheckpoint = null;
        instance.feedback?.StopRestroomFlush();
    }

    private void LateUpdate()
    {
        if (!ready || changingScene || occupiedCheckpoints.Count != 0 || visitedCheckpoint == null) return;

        var checkpoint = visitedCheckpoint;
        visitedCheckpoint = null;
        feedback?.StopRestroomFlush();
        if (string.IsNullOrWhiteSpace(checkpoint.CheckpointId))
        {
            Debug.LogWarning("[Save] Checkpoint has no ID. Save its scene or prefab before playing.", checkpoint);
            Feedback.ShowMessage("ذخیرهٔ بازی ناموفق بود");
            return;
        }

        checkpointId = checkpoint.CheckpointId;
        SaveProgress(playAutosaveSound: false);
    }

    internal void MarkProgressUnsaved() => hasUnsavedProgress = true;

    internal void SaveProgress(bool playAutosaveSound = true)
    {
        if (!ready || changingScene || SceneManager.GetActiveScene().name != GameplayScene) return;

        hasUnsavedProgress = true;
        var tasks = TaskManager.Instance;
        if (tasks == null || tasks.taskCompleted?.Length != SaveData.TaskCount)
        {
            Debug.LogError("[Save] Gameplay task count does not match the save format.");
            Feedback.ShowMessage("ذخیرهٔ بازی ناموفق بود");
            return;
        }

        var data = new SaveData
        {
            version = SaveData.CurrentVersion,
            taskCompleted = tasks.taskCompleted,
            playerID = SelectionPlayer.instance == null ? 0 : SelectionPlayer.instance.PlayerID,
            checkpointId = checkpointId ?? FindCheckpoint(null)?.CheckpointId ?? string.Empty
        };

        try
        {
            WriteSave(SavePath, data);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
        {
            Debug.LogWarning("[Save] Could not write save: " + ex.Message);
            Feedback.ShowMessage("ذخیرهٔ بازی ناموفق بود");
            return;
        }

        hasUnsavedProgress = false;
        Feedback.ShowSaved(playAutosaveSound);
    }

    private SaveFeedback Feedback => feedback != null ? feedback : feedback = SaveFeedback.GetOrCreate(this);

    public void Confirm(string message, Action confirm, Action cancel = null)
    {
        Feedback.Confirm(message, confirm, cancel);
    }

    internal bool CancelConfirmation() => feedback != null && feedback.CancelConfirmation();

    public bool TryLoadSave()
    {
        if (changingScene) return false;
        if (!TryRead(SavePath, out var data))
        {
            Feedback.ShowMessage("ذخیرهٔ معتبری پیدا نشد");
            return false;
        }

        changingScene = true;
        pendingLoad = data;
        SelectionPlayer.UseSavedCharacter(data.playerID);
        Time.timeScale = 1;
        SceneManager.LoadScene(GameplayScene);
        return true;
    }

    public void StartNewGame()
    {
        if (changingScene) return;
        changingScene = true;
        Time.timeScale = 1;
        SceneManager.LoadScene(GameplayScene);
    }

    public bool TryDeleteSave()
    {
        try
        {
            File.Delete(SavePath);
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Debug.LogWarning("[Save] Could not delete save: " + ex.Message);
            Feedback.ShowMessage("حذف ذخیره ناموفق بود");
            return false;
        }
    }

    public void ReturnToMainMenu()
    {
        if (changingScene) return;
        changingScene = true;
        if (SelectionPlayer.instance != null)
        {
            Destroy(SelectionPlayer.instance.gameObject);
            SelectionPlayer.instance = null;
        }
        Time.timeScale = 1;
        SceneManager.LoadScene(MenuScene);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene != SceneManager.GetActiveScene()) return;

        initializedScene = true;
        checkpointId = null;
        visitedCheckpoint = null;
        occupiedCheckpoints.Clear();
        feedback?.StopRestroomFlush();
        ready = false;
        hasUnsavedProgress = true;
        BaseProfessors.IsAnyMinigameActive = false;
        BaseProfessors.ActiveProfessor = null;

        var load = pendingLoad;
        pendingLoad = null;
        changingScene = false;

        if (scene.name != GameplayScene) return;
        MusicChange.RestoreMainMusicGlobal();
        if (load == null)
            ready = true;
        else
            StartCoroutine(RestoreAfterStart(scene, load));
    }

    private IEnumerator RestoreAfterStart(Scene scene, SaveData data)
    {
        yield return null;
        if (scene != SceneManager.GetActiveScene()) yield break;

        var player = GameObject.FindWithTag("Player");
        var tasks = TaskManager.Instance;
        if (player == null || tasks == null || tasks.taskCompleted?.Length != data.taskCompleted.Length)
        {
            Debug.LogError("[Save] Could not restore gameplay. Player or task configuration is missing.");
            Feedback.ShowMessage("بارگذاری بازی ناموفق بود");
            ready = true;
            yield break;
        }

        tasks.RestoreProgress(data.taskCompleted);
        GameManager.Instance?.RefreshTaskTriggers();

        var checkpoint = FindCheckpoint(data.checkpointId);
        if (checkpoint != null)
        {
            checkpointId = checkpoint.CheckpointId;
            if (player.TryGetComponent<PlayerController>(out var controller))
                controller.Respawn(checkpoint.SpawnPosition);
            else
                player.transform.position = checkpoint.SpawnPosition;
        }

        EnsureMinimapReady(player);

        Physics2D.SyncTransforms();
        var colliders = player.GetComponentsInChildren<Collider2D>();
        foreach (var trigger in FindObjectsByType<SaveTrigger>())
            if (trigger.gameObject.scene == scene)
                trigger.SuppressSpawnContacts(colliders);

        hasUnsavedProgress = false;
        ready = true;
    }

    private static void EnsureMinimapReady(GameObject player)
    {
        if (CameraMaskSwitcher.Instance != null)
        {
            CameraMaskSwitcher.Instance.roomVcam = null;
            if (CameraMaskSwitcher.Instance.mainCamera != null && CameraMaskSwitcher.Instance.normalMask != 0)
            {
                CameraMaskSwitcher.Instance.mainCamera.cullingMask = CameraMaskSwitcher.Instance.normalMask;
            }
        }

        if (player != null)
        {
            Camera[] playerCameras = player.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < playerCameras.Length; i++)
            {
                Camera cam = playerCameras[i];
                if (cam != null && cam.name.Contains("MiniMap"))
                {
                    cam.gameObject.SetActive(true);
                    cam.enabled = true;
                    cam.transform.localPosition = Vector3.zero;
                    cam.transform.localRotation = Quaternion.identity;
                }
            }
        }

        GameObject minimap = GameObject.Find("MiniMapCanvas") ?? GameObject.Find("MiniMap_Canvas") ?? GameObject.Find("MiniMap");
        if (minimap == null)
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && (canvases[i].name == "MiniMapCanvas" || canvases[i].name == "MiniMap_Canvas"))
                {
                    minimap = canvases[i].gameObject;
                    break;
                }
            }
        }

        if (minimap != null)
        {
            minimap.SetActive(true);
            UIUtils.SetAlpha(minimap, 1f);
        }
    }

    private static SaveTrigger FindCheckpoint(string id)
    {
        var scene = SceneManager.GetActiveScene();
        SaveTrigger fallback = null;
        foreach (var trigger in FindObjectsByType<SaveTrigger>())
        {
            if (!trigger.isActiveAndEnabled || trigger.gameObject.scene != scene ||
                string.IsNullOrWhiteSpace(trigger.CheckpointId))
                continue;
            if (string.Equals(trigger.CheckpointId, id, StringComparison.OrdinalIgnoreCase))
                return trigger;
            if (trigger.IsDefaultCheckpoint &&
                (fallback == null || string.CompareOrdinal(trigger.CheckpointId, fallback.CheckpointId) < 0))
                fallback = trigger;
        }
        return fallback;
    }
}
