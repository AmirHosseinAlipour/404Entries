using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CheckpointIds
{
    static CheckpointIds()
    {
        EditorSceneManager.sceneOpened += (scene, _) => RememberSceneOwners(scene, true);
        EditorSceneManager.sceneSaved += scene => RememberSceneOwners(scene, true);
        EditorSceneManager.sceneSaving += (scene, path) => EnsureUniqueIds(GetCheckpoints(scene), path, false);

        PrefabStage.prefabStageOpened += stage => RememberPrefabOwners(stage, true);
        PrefabStage.prefabSaving += root =>
        {
            var stage = PrefabStageUtility.GetPrefabStage(root);
            if (stage != null)
                EnsurePrefabIds(root, stage.assetPath);
        };
        PrefabStage.prefabSaved += root =>
        {
            var stage = PrefabStageUtility.GetPrefabStage(root);
            if (stage != null)
                RememberPrefabOwners(stage, true);
        };

        EditorApplication.delayCall += () =>
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                RememberSceneOwners(SceneManager.GetSceneAt(i), false);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
                RememberPrefabOwners(stage, false);
        };
    }

    private static List<SaveTrigger> GetCheckpoints(Scene scene)
    {
        var checkpoints = new List<SaveTrigger>();
        foreach (var root in scene.GetRootGameObjects())
            checkpoints.AddRange(root.GetComponentsInChildren<SaveTrigger>(true));
        return checkpoints;
    }

    private static List<SaveTrigger> GetNestedCheckpoints(GameObject root)
    {
        var checkpoints = new List<SaveTrigger>(root.GetComponentsInChildren<SaveTrigger>(true));
        // A reusable checkpoint prefab gets its ID where it is placed.
        checkpoints.RemoveAll(checkpoint => checkpoint.gameObject == root);
        return checkpoints;
    }

    private static string OwnerKey(string path, string checkpointId)
        => "404Entries.SaveCheckpoint." + path + "." + checkpointId.ToLowerInvariant();

    private static string OwnerId(SaveTrigger checkpoint, bool prefabStage)
        => prefabStage ? checkpoint.GetEntityId().ToString() : GlobalObjectId.GetGlobalObjectIdSlow(checkpoint).ToString();

    private static void RememberSceneOwners(Scene scene, bool overwrite)
    {
        if (scene.isLoaded && !string.IsNullOrEmpty(scene.path))
            RememberOwners(GetCheckpoints(scene), scene.path, false, overwrite);
    }

    private static void RememberPrefabOwners(PrefabStage stage, bool overwrite)
        => RememberOwners(GetNestedCheckpoints(stage.prefabContentsRoot), stage.assetPath, true, overwrite);

    private static void RememberOwners(List<SaveTrigger> checkpoints, string path, bool prefabStage, bool overwrite)
    {
        foreach (var checkpoint in checkpoints)
        {
            if (string.IsNullOrWhiteSpace(checkpoint.CheckpointId)) continue;
            string key = OwnerKey(path, checkpoint.CheckpointId);
            if (overwrite || string.IsNullOrEmpty(SessionState.GetString(key, "")))
                SessionState.SetString(key, OwnerId(checkpoint, prefabStage));
        }
    }

    private static bool IsSavedOwner(SaveTrigger checkpoint, string path, bool prefabStage)
        => !string.IsNullOrWhiteSpace(checkpoint.CheckpointId) &&
            SessionState.GetString(OwnerKey(path, checkpoint.CheckpointId), "") == OwnerId(checkpoint, prefabStage);

    private static void EnsurePrefabIds(GameObject root, string path)
        => EnsureUniqueIds(GetNestedCheckpoints(root), path, true);

    private static void EnsureUniqueIds(List<SaveTrigger> checkpoints, string path, bool prefabStage)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Keep the existing ID on the saved owner when Duplicate copies it.
        checkpoints.Sort((left, right) => IsSavedOwner(right, path, prefabStage).CompareTo(IsSavedOwner(left, path, prefabStage)));

        bool hasDefault = false;
        foreach (var checkpoint in checkpoints)
        {
            if (checkpoint.IsDefaultCheckpoint && hasDefault)
                Debug.LogWarning("[Save] Set only one Default Checkpoint in " + Path.GetFileNameWithoutExtension(path) + ".", checkpoint);
            hasDefault |= checkpoint.IsDefaultCheckpoint;

            if (!string.IsNullOrWhiteSpace(checkpoint.CheckpointId) && seen.Add(checkpoint.CheckpointId))
                continue;

            var serialized = new SerializedObject(checkpoint);
            string id = Guid.NewGuid().ToString("N");
            serialized.FindProperty("checkpointId").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(checkpoint);
            seen.Add(id);
        }
    }
}
