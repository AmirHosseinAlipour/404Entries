using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TouchButton : MonoBehaviour
{
    private Button _button;
    private RectTransform _buttonRect;
    private Canvas _canvas;
    private bool _isSubscribed;

    private static readonly Dictionary<InputAction, int> _actionRefCounts = new Dictionary<InputAction, int>();

    [Header("Input")]
    public InputActionReference touchPositionAction;
    public InputActionReference touchPressAction;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _actionRefCounts.Clear();
    }

    private void Awake()
    {
        EnsureReferences();
    }

    private void Start()
    {
        EnsureReferences();
    }

    private void EnsureReferences()
    {
        if (_button == null)
            _button = GetComponent<Button>();

        if (_buttonRect == null)
            _buttonRect = GetComponent<RectTransform>();

        if (_button == null)
            _button = GetComponentInChildren<Button>();

        if (_canvas == null)
            _canvas = GetComponentInParent<Canvas>(true);
    }

    private void OnEnable()
    {
        EnsureReferences();
        if (_button == null || touchPressAction == null || touchPositionAction == null)
        {
            return;
        }

        if (!_isSubscribed)
        {
            AcquireAction(touchPressAction.action);
            AcquireAction(touchPositionAction.action);

            if (touchPressAction.action != null)
            {
                touchPressAction.action.started += OnTouchStarted;
                touchPressAction.action.canceled += OnTouchEnded;
            }
            _isSubscribed = true;
        }
    }

    private void OnDisable()
    {
        if (!_isSubscribed) return;
        _isSubscribed = false;

        if (touchPressAction != null && touchPressAction.action != null)
        {
            touchPressAction.action.started -= OnTouchStarted;
            touchPressAction.action.canceled -= OnTouchEnded;
            ReleaseAction(touchPressAction.action);
        }

        if (touchPositionAction != null && touchPositionAction.action != null)
        {
            ReleaseAction(touchPositionAction.action);
        }
    }

    private static void AcquireAction(InputAction action)
    {
        if (action == null) return;
        _actionRefCounts.TryGetValue(action, out int count);
        _actionRefCounts[action] = count + 1;
        if (!action.enabled)
        {
            action.Enable();
        }
    }

    private static void ReleaseAction(InputAction action)
    {
        if (action == null) return;
        if (!_actionRefCounts.TryGetValue(action, out int count)) return;

        count--;
        if (count <= 0)
        {
            _actionRefCounts.Remove(action);
            action.Disable();
        }
        else
        {
            _actionRefCounts[action] = count;
        }
    }

    private void OnTouchStarted(InputAction.CallbackContext context)
    {
        if (!isActiveAndEnabled || _button == null || !_button.IsInteractable()) return;
        if (!IsInteractableInCanvasGroups()) return;
        if (touchPositionAction == null || touchPositionAction.action == null) return;

        Vector2 touchPosition = touchPositionAction.action.ReadValue<Vector2>();

        if (IsTouchOver_button(touchPosition))
        {
            _button.onClick.Invoke();
            if (_button.animator != null)
                _button.animator.SetTrigger("Pressed");
        }
    }

    private void OnTouchEnded(InputAction.CallbackContext context)
    {
    }

    private bool IsInteractableInCanvasGroups()
    {
        Transform current = transform;
        while (current != null)
        {
            CanvasGroup cg = current.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                if (!cg.interactable || !cg.blocksRaycasts || cg.alpha <= 0.01f)
                {
                    return false;
                }
                if (cg.ignoreParentGroups)
                {
                    break;
                }
            }
            current = current.parent;
        }
        return true;
    }

    private bool IsTouchOver_button(Vector2 screenPosition)
    {
        if (_buttonRect == null)
            return false;

        if (_canvas == null)
            _canvas = GetComponentInParent<Canvas>(true);

        Camera eventCamera = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? _canvas.worldCamera
            : null;

        return RectTransformUtility.RectangleContainsScreenPoint(_buttonRect, screenPosition, eventCamera);
    }
}