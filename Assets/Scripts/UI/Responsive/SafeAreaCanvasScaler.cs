using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(Canvas))]
[AddComponentMenu("Layout/Safe Area Canvas Scaler")]
public sealed class SafeAreaCanvasScaler : CanvasScaler
{
    [SerializeField] private RectTransform content;

    private Canvas canvas;

    protected override void OnEnable()
    {
        canvas = GetComponent<Canvas>();
        base.OnEnable();
    }

    public void SetContent(RectTransform safeAreaContent)
    {
        content = safeAreaContent;
        Handle();
    }

    protected override void HandleScaleWithScreenSize()
    {
        if (content == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.targetDisplay != 0)
        {
            base.HandleScaleWithScreenSize();
            return;
        }

        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        Rect safeArea = Screen.safeArea;
        if (screenSize.x <= 0f || screenSize.y <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
        {
            base.HandleScaleWithScreenSize();
            return;
        }

        Vector2 min = safeArea.min / screenSize;
        Vector2 max = safeArea.max / screenSize;
        Vector2 safeDisplaySize = Vector2.Scale(canvas.renderingDisplaySize, max - min);
        float scale = Mathf.Min(
            safeDisplaySize.x / Mathf.Max(referenceResolution.x, 1f),
            safeDisplaySize.y / Mathf.Max(referenceResolution.y, 1f));
        if (scale <= 0f) return;

        SetScaleFactor(scale);
        SetReferencePixelsPerUnit(referencePixelsPerUnit);

        if (content.anchorMin != min) content.anchorMin = min;
        if (content.anchorMax != max) content.anchorMax = max;
        if (content.offsetMin != Vector2.zero) content.offsetMin = Vector2.zero;
        if (content.offsetMax != Vector2.zero) content.offsetMax = Vector2.zero;
    }
}
