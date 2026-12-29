using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ClassEntrance : MonoBehaviour
{
    public AsgharManager gameManager;
    public TeacherController teacher;

    private Collider2D _door;
    private MusicChange _musicChange;
    private bool _insideIsLeft;
    private bool _started;

    private void Awake()
    {
        _door = GetComponent<Collider2D>();
        _musicChange = GetComponent<MusicChange>();
        _insideIsLeft = gameManager == null || gameManager.RespawnPoint == null ||
                        gameManager.RespawnPoint.transform.position.x < _door.bounds.center.x;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || gameManager == null || gameManager._win) return;

        bool inside = (other.bounds.center.x < _door.bounds.center.x) == _insideIsLeft;
        if (_started)
        {
            if (!inside) gameManager.TryExitWithDocument();
            return;
        }

        // Brushing the trigger and returning to the hallway must leave the entrance open.
        if (!inside || teacher == null ||
            (TaskManager.Instance != null && TaskManager.Instance.IsTaskCompleted(teacher.TaskOrderNumber))) return;

        _started = true;
        _door.isTrigger = false;
        teacher.StartLooking();
        if (_musicChange != null) _musicChange.PlayThemeMusic();
    }
}
