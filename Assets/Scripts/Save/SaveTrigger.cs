using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class SaveTrigger : MonoBehaviour
{
    [SerializeField] private string checkpointId;
    [SerializeField] private bool isDefaultCheckpoint;
    [SerializeField] private Transform spawnPoint;

    private readonly HashSet<Collider2D> playerContacts = new();

    public string CheckpointId => checkpointId;
    public bool IsDefaultCheckpoint => isDefaultCheckpoint;
    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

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
