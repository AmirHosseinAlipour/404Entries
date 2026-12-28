using Unity.Cinemachine;
using UnityEngine;

public class AsgharRoomCamera : MonoBehaviour
{
    public static AsgharRoomCamera Instance { get; private set; }

    private const int RoomPriority = 20;
    private const string RoomCameraName = "VCam_Room (1)";
    private const string RoomMaskName = "Void (12)";
    private const float FramePadding = 0.1f;

    public CinemachineCamera roomCamera { get; private set; }

    private GameObject _roomMask;
    private Camera _outputCamera;
    private Rect _roomBounds;
    private bool _isInRoom;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        BindDoor("Enter_Trigger_Room (1)", true);
        BindDoor("Exit_Trigger_Room (1)", false);

        if (roomCamera == null)
        {
            var cameras = FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include);
            roomCamera = System.Array.Find(cameras, camera => camera.name == RoomCameraName);
        }

        if (roomCamera == null) return;
        roomCamera.Priority = 0;

        var transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var mask = System.Array.Find(transforms, item => item.name == RoomMaskName);
        if (mask == null) return;
        _roomMask = mask.gameObject;
        _roomBounds = MeasureOpening(mask, roomCamera.transform.position);
        _roomMask.SetActive(false);
    }

    private void BindDoor(string doorName, bool entering)
    {
        var door = GameObject.Find(doorName);
        if (door == null) return;

        if (door.TryGetComponent(out CameraSwitch legacySwitch))
        {
            if (roomCamera == null) roomCamera = legacySwitch.roomCamera;
            legacySwitch.enabled = false;
        }

        if (!door.TryGetComponent(out AsgharDoorTriggerForwarder forwarder))
            forwarder = door.AddComponent<AsgharDoorTriggerForwarder>();

        forwarder.isEnter = entering;
    }

    private static Rect MeasureOpening(Transform mask, Vector2 center)
    {
        float left = float.NegativeInfinity;
        float right = float.PositiveInfinity;
        float bottom = float.NegativeInfinity;
        float top = float.PositiveInfinity;

        foreach (var sprite in mask.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sprite.transform == mask) continue;

            Bounds bounds = sprite.bounds;
            if (bounds.size.x > bounds.size.y)
            {
                if (bounds.center.y < center.y) bottom = Mathf.Max(bottom, bounds.max.y);
                else top = Mathf.Min(top, bounds.min.y);
            }
            else
            {
                if (bounds.center.x < center.x) left = Mathf.Max(left, bounds.max.x);
                else right = Mathf.Min(right, bounds.min.x);
            }
        }

        return left < right && bottom < top &&
               !float.IsInfinity(left) && !float.IsInfinity(right) &&
               !float.IsInfinity(bottom) && !float.IsInfinity(top)
            ? Rect.MinMaxRect(left, bottom, right, top)
            : Rect.zero;
    }

    public void EnterRoom()
    {
        if (_isInRoom || roomCamera == null) return;
        _isInRoom = true;
        _outputCamera = Camera.main;
        if (_outputCamera != null && _roomBounds.width > 0f)
        {
            Vector2 center = _roomBounds.center;
            roomCamera.transform.position = new Vector3(center.x, center.y, _outputCamera.transform.position.z);
        }
        FitClassroom();
        // The authored camera can sit under a disabled group with legacy doorway triggers.
        if (roomCamera.transform.parent != null && !roomCamera.transform.parent.gameObject.activeInHierarchy)
            roomCamera.transform.SetParent(null, true);

        roomCamera.gameObject.SetActive(true);
        roomCamera.Priority = RoomPriority;

        if (_roomMask == null) return;
        _roomMask.SetActive(true);
        foreach (var sprite in _roomMask.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sprite.gameObject == _roomMask) continue;
            sprite.gameObject.layer = _roomMask.layer;
            Color color = sprite.color;
            color.a = 1f;
            sprite.color = color;
        }
    }

    private void Update()
    {
        if (_isInRoom) FitClassroom();
    }

    private void FitClassroom()
    {
        if (roomCamera == null || _outputCamera == null || _roomBounds.width <= 0f) return;

        roomCamera.Lens.OrthographicSize = Mathf.Max(
            _roomBounds.height * 0.5f,
            _roomBounds.width * 0.5f / _outputCamera.aspect) + FramePadding;
    }

    public void ExitRoom()
    {
        if (!_isInRoom) return;
        _isInRoom = false;
        if (roomCamera != null) roomCamera.Priority = 0;
        if (_roomMask != null) _roomMask.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        ExitRoom();
        Instance = null;
    }
}

public class AsgharDoorTriggerForwarder : MonoBehaviour
{
    public bool isEnter;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || AsgharRoomCamera.Instance == null) return;

        if (isEnter) AsgharRoomCamera.Instance.EnterRoom();
        else AsgharRoomCamera.Instance.ExitRoom();
    }
}
