using System.Collections;
using ArabicSupport;
using UnityEngine;
using UnityEngine.EventSystems; // Required for drag events
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Add this component to your ScrollView GameObject
[RequireComponent(typeof(ScrollRect))]
public class ResetScrollOnEnable : MonoBehaviour, IBeginDragHandler, IScrollHandler
{
    private const string ReturnButtonLabelRaw = "بازگشت به منوی اصلی";
    private const float BottomReachedThreshold = 0.01f;
    private const float ButtonFadeDuration = 0.25f;

    [Header("Auto Scroll Settings")]
    [Tooltip("The time to wait (in seconds) before starting to scroll.")]
    public float initialWaitTime = 3.0f;

    [Tooltip("The speed of the scroll. A value of 0.1 means it takes 10 seconds to scroll the full height.")]
    public float scrollSpeed = 0.1f;

    [Header("Ending Scene Options")]
    [Tooltip("Legacy delay field kept for scene serialization compatibility.")]
    public float waitAtEndBeforeMenu = 2.5f;
    [SerializeField] private AudioSource endingMusic;

    private ScrollRect scrollRect;
    private Coroutine scrollingCoroutine;
    private bool isAutoScrolling = false;

    private bool _isEndingScene = false;
    private bool _isTransitioning = false;
    private bool _hasResetToTop = false;
    private bool _hasReachedBottom = false;

    private Button _returnButton;
    private Text _returnButtonLabel;
    private CanvasGroup _returnButtonCanvasGroup;

    void Awake()
    {
        // Get the ScrollRect component
        scrollRect = GetComponent<ScrollRect>();
        _isEndingScene = SceneManager.GetActiveScene().name == "Ending";

        if (_isEndingScene)
        {
            EnsureReturnButton();
            SetReturnButtonVisible(false);
        }
    }

    private void Start()
    {
        if (!_isEndingScene || endingMusic == null) return;

        if (AudioController.Instance != null)
            AudioController.Instance.RegisterMusic(endingMusic);

        endingMusic.Play();
    }

    void OnEnable()
    {
        if (_isEndingScene)
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
            EnsureReturnButton();
            RefreshReturnButtonLabel();
        }

        // When the panel is enabled, start the whole process
        StartScrolling();
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;

        // When the panel is disabled, stop everything
        StopScrolling();
    }

    void Update()
    {
        if (!_isEndingScene) return;

        if (_hasResetToTop && !_hasReachedBottom && !_isTransitioning &&
            scrollRect != null && scrollRect.verticalNormalizedPosition <= BottomReachedThreshold)
        {
            RevealReturnButton();
        }

        if (_hasReachedBottom && _returnButtonCanvasGroup != null && _returnButtonCanvasGroup.alpha < 1f)
        {
            _returnButtonCanvasGroup.alpha = Mathf.MoveTowards(
                _returnButtonCanvasGroup.alpha,
                1f,
                Time.unscaledDeltaTime / ButtonFadeDuration);
        }
    }

    // This is called when the user first clicks or touches to drag
    public void OnBeginDrag(PointerEventData eventData)
    {
        // If the user drags, stop the auto-scroll
        HandleManualScrollInput();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (scrollRect.scrollSensitivity > 0f && eventData.scrollDelta.sqrMagnitude > 0f)
        {
            HandleManualScrollInput();
        }
    }

    private void HandleManualScrollInput()
    {
        StopScrolling();
        if (!_hasResetToTop)
        {
            Canvas.ForceUpdateCanvases();
            _hasResetToTop = true;
        }
    }

    /// <summary>
    /// Stops any active scrolling coroutine.
    /// </summary>
    private void StopScrolling()
    {
        isAutoScrolling = false;
        if (scrollingCoroutine != null)
        {
            StopCoroutine(scrollingCoroutine);
            scrollingCoroutine = null;
        }
    }

    /// <summary>
    /// Starts the entire reset, wait, and scroll process.
    /// </summary>
    private void StartScrolling()
    {
        // Stop any previous scrolling first
        StopScrolling();
        _hasResetToTop = false;
        _hasReachedBottom = false;

        if (_isEndingScene)
        {
            SetReturnButtonVisible(false);
        }

        // Start the new coroutine
        scrollingCoroutine = StartCoroutine(ResetAndAutoScroll());
    }

    private IEnumerator ResetAndAutoScroll()
    {
        // --- 1. RESET TO TOP ---
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 1f;
        yield return null;
        Canvas.ForceUpdateCanvases();
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 1f;
        _hasResetToTop = true;

        // --- 2. INITIAL WAIT ---
        yield return new WaitForSecondsRealtime(initialWaitTime);

        // --- 3. AUTO SCROLL ---
        isAutoScrolling = true;

        // Scroll as long as we are "autoScrolling" and not at the bottom
        while (isAutoScrolling && scrollRect.verticalNormalizedPosition > 0f)
        {
            // Move the position down based on speed and time, reading live position so layout resets restart cleanly
            float nextPosition = scrollRect.verticalNormalizedPosition - scrollSpeed * Time.unscaledDeltaTime;

            // Apply the new position, clamping it at 0 (bottom)
            scrollRect.verticalNormalizedPosition = Mathf.Max(nextPosition, 0f);

            yield return null; // Wait for the next frame
        }

        // Coroutine finished
        isAutoScrolling = false;
        scrollingCoroutine = null;

        if (_isEndingScene && !_isTransitioning && scrollRect != null && scrollRect.verticalNormalizedPosition <= BottomReachedThreshold)
        {
            RevealReturnButton();
        }
    }

    private void RevealReturnButton()
    {
        if (_hasReachedBottom) return;
        _hasReachedBottom = true;

        EnsureReturnButton();
        RefreshReturnButtonLabel();
        SetReturnButtonVisible(true);
    }

    private void SetReturnButtonVisible(bool visible)
    {
        if (_returnButton == null) return;

        _returnButton.interactable = visible;
        if (_returnButtonCanvasGroup != null)
        {
            _returnButtonCanvasGroup.alpha = 0f;
            _returnButtonCanvasGroup.interactable = visible;
            _returnButtonCanvasGroup.blocksRaycasts = visible;
        }
        _returnButton.gameObject.SetActive(visible);
    }

    private void EnsureReturnButton()
    {
        if (_returnButton != null) return;

        Transform parent = transform.parent;
        if (parent == null)
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            parent = parentCanvas != null ? parentCanvas.transform : transform;
        }

        GameObject buttonObj = new GameObject(
            "EndingReturnToMenuButton",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(Image),
            typeof(Button));

        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.SetAsLastSibling();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-48f, 44f);
        rect.sizeDelta = new Vector2(280f, 74f);

        _returnButtonCanvasGroup = buttonObj.GetComponent<CanvasGroup>();
        _returnButtonCanvasGroup.alpha = 0f;

        Sprite normalSprite = Resources.Load<Sprite>("UI/dialogue_button_normal");
        Sprite hoverSprite = Resources.Load<Sprite>("UI/dialogue_button_hover");
        Sprite pressedSprite = Resources.Load<Sprite>("UI/dialogue_button_pressed");

        Image image = buttonObj.GetComponent<Image>();
        if (normalSprite != null)
        {
            image.sprite = normalSprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }
        else
        {
            image.color = new Color32(28, 35, 51, 240);
        }
        image.raycastTarget = true;

        _returnButton = buttonObj.GetComponent<Button>();
        _returnButton.targetGraphic = image;
        if (normalSprite != null && hoverSprite != null && pressedSprite != null)
        {
            _returnButton.transition = Selectable.Transition.SpriteSwap;
            SpriteState spriteState = _returnButton.spriteState;
            spriteState.highlightedSprite = hoverSprite;
            spriteState.pressedSprite = pressedSprite;
            spriteState.selectedSprite = hoverSprite;
            spriteState.disabledSprite = normalSprite;
            _returnButton.spriteState = spriteState;
        }
        _returnButton.onClick.AddListener(CompleteEndingAndReturnToMenu);

        GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 8f);
        labelRect.offsetMax = new Vector2(-16f, -8f);

        _returnButtonLabel = labelObj.GetComponent<Text>();
        _returnButtonLabel.font = ResolveUIFont();
        _returnButtonLabel.fontSize = 26;
        _returnButtonLabel.alignment = TextAnchor.MiddleCenter;
        _returnButtonLabel.color = new Color32(245, 247, 250, 255);
        _returnButtonLabel.raycastTarget = false;
        _returnButtonLabel.resizeTextForBestFit = true;
        _returnButtonLabel.resizeTextMinSize = 18;
        _returnButtonLabel.resizeTextMaxSize = 26;

        RefreshReturnButtonLabel();
    }

    private Font ResolveUIFont()
    {
        Text existingText = GetComponentInChildren<Text>(true);
        if (existingText != null && existingText.font != null)
            return existingText.font;

        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void HandleLanguageChanged(GameLanguage _)
    {
        RefreshReturnButtonLabel();
    }

    private void RefreshReturnButtonLabel()
    {
        if (_returnButtonLabel == null) return;

        string translated = LocalizationManager.Translate(ReturnButtonLabelRaw);
        _returnButtonLabel.text = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
    }

    public void CompleteEndingAndReturnToMenu()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        if (_returnButton != null)
            _returnButton.interactable = false;

        var saves = SaveManager.Instance;
        if (saves.TryDeleteSave())
        {
            saves.ReturnToMainMenu();
            return;
        }

        saves.Confirm("حذف ذخیره ناموفق بود. دوباره تلاش کنیم؟", () =>
        {
            _isTransitioning = false;
            if (_returnButton != null)
                _returnButton.interactable = true;
            CompleteEndingAndReturnToMenu();
        }, () =>
        {
            _isTransitioning = false;
            if (_returnButton != null)
                _returnButton.interactable = true;
            saves.ReturnToMainMenu();
        });
    }
}
