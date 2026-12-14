using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class SaveTrigger : MonoBehaviour
{
    [SerializeField] private string checkpointId;
    [SerializeField] private bool isDefaultCheckpoint;
    [SerializeField] private Transform spawnPoint;

    private const float MiniMapCameraDistance = 5.311005f;
    private readonly HashSet<Collider2D> playerContacts = new();
    private float? cachedGameplaySpawnZ;

    public string CheckpointId => checkpointId;
    public bool IsDefaultCheckpoint => isDefaultCheckpoint;

    public Vector3 SpawnPosition
    {
        get
        {
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            pos.z = Application.isPlaying
                ? ResolveGameplaySpawnZ(pos.z)
                : (transform.parent != null ? transform.parent.position.z : pos.z);
            return pos;
        }
    }

    private float ResolveGameplaySpawnZ(float fallbackZ)
    {
        if (cachedGameplaySpawnZ.HasValue)
        {
            return cachedGameplaySpawnZ.Value;
        }

        // Checkpoints live at the Grid/tilemap Z (+1 on SpawnPoint), whereas MiniMapCamera is a child
        // of Player looking along +Z and must stay behind the floor's WallMiniMap at the floor base Z.
        Transform root = transform.root;
        int minimapLayer = LayerMask.NameToLayer("MiniMap");
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform t = children[i];
            if (t == null) continue;
            if ((minimapLayer >= 0 && t.gameObject.layer == minimapLayer && t.name == "WallMiniMap") ||
                t.name == "WallMiniMap")
            {
                cachedGameplaySpawnZ = t.position.z - MiniMapCameraDistance;
                return cachedGameplaySpawnZ.Value;
            }
        }

        cachedGameplaySpawnZ = transform.parent != null ? transform.parent.position.z : fallbackZ;
        return cachedGameplaySpawnZ.Value;
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        spawnPoint = transform.Find("SpawnPoint");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || (!other.CompareTag("Player") &&
            (other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player"))))
            return;

        if (playerContacts.Add(other) && playerContacts.Count == 1)
            SaveManager.Instance.EnterCheckpoint(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (playerContacts.Remove(other) && playerContacts.Count == 0)
            SaveManager.Instance.ExitCheckpoint(this);
    }

    private void OnDisable()
    {
        if (playerContacts.Count != 0)
            SaveManager.CancelCheckpointVisit(this);
        playerContacts.Clear();
    }

    internal void SuppressSpawnContacts(Collider2D[] playerColliders)
    {
        var trigger = GetComponent<BoxCollider2D>();
        foreach (var collider in playerColliders)
        {
            if (collider.enabled && collider.gameObject.activeInHierarchy && trigger.Distance(collider).isOverlapped)
                playerContacts.Add(collider);
        }
    }

    private void OnDrawGizmos()
    {
        var trigger = GetComponent<BoxCollider2D>();
        if (trigger == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0f, 0.85f, 1f, 0.25f);
        Gizmos.DrawCube(trigger.offset, trigger.size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(trigger.offset, trigger.size);
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawWireSphere(SpawnPosition, 0.2f);
    }
}
