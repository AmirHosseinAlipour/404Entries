using UnityEngine;

public class Madrak : MonoBehaviour
{
    public GameObject New_RespawnPoint;
    public GameObject GameobjectToTrigger;
    public AsgharManager Manager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || Manager == null ||
            !Manager.TryCollectDocument(New_RespawnPoint)) return;

        if (GameobjectToTrigger != null && GameobjectToTrigger.TryGetComponent(out Collider2D exit))
            exit.isTrigger = true;

        Destroy(gameObject);
    }
}
