using Unity.Cinemachine;
using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    public AsgharManager gameManager;
    public TeacherController teacher;
    public Collider2D door;
    [SerializeField] private Collider2D door2;
    public CinemachineCamera roomCamera;
    private MusicChange musicChange;
    private bool _hasExited = false;

    private void Awake()
    {
        musicChange = GetComponent<MusicChange>();
        if (gameManager != null) gameManager.RegisterExit(this);
    }

    internal void OpenDoors()
    {
        if (TryGetComponent(out Collider2D exit)) exit.isTrigger = true;
        if (door != null) door.isTrigger = true;
        if (door2 != null) door2.isTrigger = true;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void OpenForDevelopmentSkip()
    {
        _hasExited = true;
        OpenDoors();
        if (gameManager != null) gameManager.StopForDevelopmentSkip();
    }
#endif

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || gameManager == null || teacher == null) return;

        float gateX = GetComponent<Collider2D>().bounds.center.x;
        bool outside = (other.bounds.center.x < gateX) != (teacher.transform.position.x < gateX);
        if (outside) gameManager.TryExitWithDocument();
    }

    internal void Finish()
    {
        if (_hasExited) return;

        _hasExited = true;
        gameManager.WinGame();
        OpenDoors();
        if (teacher != null)
        {
            teacher.StopLooking();
            teacher.CompleteMission();
        }

        if (roomCamera != null && roomCamera != AsgharRoomCamera.Instance?.roomCamera)
            roomCamera.Priority = 0;
        if (AsgharRoomCamera.Instance != null) AsgharRoomCamera.Instance.ExitRoom();
        if (musicChange != null) musicChange.PlayMainMusic();
    }
}
