using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds and controls the Front Elevator 4-digit passcode Easter Egg UI at runtime.
/// Attach/initialize only for the front elevator instance ("Elevator").
/// </summary>
public class ElevatorSecretEasterEgg : MonoBehaviour
{
    private const string FrontElevatorRootName = "Elevator";

    private static bool _hasSolvedEasterEgg;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _hasSolvedEasterEgg = false;
    }

    public static bool IsFrontElevator(ElevatorUI elevator)
    {
        if (elevator == null) return false;
        Transform root = elevator.transform.root;
        return root != null && string.Equals(root.name.Trim(), FrontElevatorRootName, StringComparison.Ordinal);
    }

    private ElevatorUI _elevatorUI;
    private RectTransform _buttonsPanel;
    private Button[] _floorButtons;
    private Font _uiFont;

    private bool _initialized;
    private string _enteredCode = string.Empty;
    private Coroutine _feedbackCoroutine;
    private AudioSource _feedbackAudio;
    private AudioSource _keyClickAudio;
    private AudioClip _wrongCodeClip;
    private AudioClip _correctCodeClip;

    private Image _codeScreen;
    private Vector2 _codeScreenPosition;
    private Sprite _normalScreenSprite;
    private Sprite _wrongScreenSprite;
    private Sprite _correctScreenSprite;

    private Button _secretTriggerButton;
    private GameObject _modalRoot;
    private GameObject _passcodePanel;
    private GameObject _resultPanel;

    private Text _codeDisplayText;
    private Text _feedbackText;
    private Text _passcodeBottomLabel;
    private Text _resultBodyLabel;
    private Text _passcodeBackLabel;
    private Text _resultBackLabel;

    private readonly List<UnityEngine.Object> _runtimeAssets = new List<UnityEngine.Object>();

    private static readonly Color LcdNormalColor = new Color(0.49f, 0.93f, 0.99f, 1f);
    private static readonly Color LcdSuccessColor = new Color(0.44f, 1f, 0.62f, 1f);
    private static readonly Color LcdErrorColor = new Color(1f, 0.42f, 0.42f, 1f);
    private static readonly Color PanelOutlineColor = new Color(0.08f, 0.08f, 0.09f, 1f);
    private static readonly Color PanelCyanTrimColor = new Color(0.23f, 0.78f, 0.87f, 1f);
    private static readonly Color PanelFillTop = new Color(0.25f, 0.28f, 0.32f, 1f);
    private static readonly Color PanelFillBottom = new Color(0.18f, 0.20f, 0.24f, 1f);
    private static readonly Color ScreenFillColor = new Color(0.06f, 0.08f, 0.10f, 1f);
    private static readonly Color KeyFillTop = new Color(0.65f, 0.65f, 0.65f, 1f);
    private static readonly Color KeyFillBottom = new Color(0.55f, 0.55f, 0.55f, 1f);
    private static readonly Color KeyDarkTextColor = new Color(0.08f, 0.08f, 0.09f, 1f);

    public bool IsAnyPanelOpen => _modalRoot != null && _modalRoot.activeSelf;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        RefreshLocalizedTexts();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        ForceClosePanels();
    }

    private void HandleLanguageChanged(GameLanguage _)
    {
        RefreshLocalizedTexts();
    }

    private void RefreshLocalizedTexts()
    {
        if (!_initialized) return;

        SetDisplayText(_passcodeBottomLabel, GetPasscodeBottomText());
        SetDisplayText(_resultBodyLabel, GetRewardPanelText());
        SetDisplayText(_passcodeBackLabel, "بازگشت");
        SetDisplayText(_resultBackLabel, "بازگشت");

        if (_feedbackCoroutine != null && !_hasSolvedEasterEgg)
        {
            SetDisplayText(_feedbackText, GetWrongCodeMessage());
        }
    }

    public void Initialize(
        ElevatorUI elevatorUI,
        RectTransform buttonsPanel,
        Button[] floorButtons,
        Font uiFont)
    {
        if (!IsFrontElevator(elevatorUI))
            return;

        _elevatorUI = elevatorUI;
        _buttonsPanel = buttonsPanel;
        _floorButtons = floorButtons;
        _uiFont = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (_initialized)
            return;

        if (_buttonsPanel == null || _floorButtons == null || _floorButtons.Length < 5)
            return;

        BuildSecretButtonNextToG();
        BuildModalPanels();

        _feedbackAudio = CreateUiAudioSource();
        _keyClickAudio = CreateUiAudioSource();
        _keyClickAudio.clip = Resources.Load<AudioClip>("UI/ElevatorKeyClick");
        _wrongCodeClip = Resources.Load<AudioClip>("UI/ElevatorCodeWrong");
        _correctCodeClip = Resources.Load<AudioClip>("UI/ElevatorCodeCorrect");
        ForceClosePanels();

        _initialized = true;
    }

    private AudioSource CreateUiAudioSource()
    {
        AudioSource source = _modalRoot.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    private static float GetSfxVolume() =>
        AudioController.Instance != null ? AudioController.Instance.GetEffectiveSFXVolume() : 1f;

    private void PlayKeyClick()
    {
        if (_keyClickAudio == null || _keyClickAudio.clip == null) return;

        _keyClickAudio.volume = 0.3f * GetSfxVolume();
        _keyClickAudio.Play();
    }

    private string GetSecretCode() =>
        (_elevatorUI != null && !string.IsNullOrWhiteSpace(_elevatorUI.secretCode))
            ? _elevatorUI.secretCode.Trim()
            : "1004";

    private string GetWrongCodeMessage() =>
        (_elevatorUI != null && !string.IsNullOrEmpty(_elevatorUI.wrongCodeMessage))
            ? _elevatorUI.wrongCodeMessage
            : "اشتباه زدی";

    private string GetPasscodeBottomText() =>
        (_elevatorUI != null && !string.IsNullOrEmpty(_elevatorUI.passcodeBottomText))
            ? _elevatorUI.passcodeBottomText
            : "متن تست";

    private string GetRewardPanelText() =>
        (_elevatorUI != null && !string.IsNullOrEmpty(_elevatorUI.rewardPanelText))
            ? _elevatorUI.rewardPanelText
            : "متن تست";

    /// <summary>
    /// Closes any open Easter Egg sub-panel without toggling the main floor button panel.
    /// Used when the elevator UI disables on floor travel or re-enable.
    /// </summary>
    public void ForceClosePanels()
    {
        StopPasscodeFeedback();
        _enteredCode = string.Empty;

        if (_passcodePanel != null) _passcodePanel.SetActive(false);
        if (_resultPanel != null) _resultPanel.SetActive(false);
        if (_modalRoot != null) _modalRoot.SetActive(false);
    }

    public void HandleBackButton()
    {
        ForceClosePanels();
        if (_buttonsPanel != null)
            _buttonsPanel.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < _runtimeAssets.Count; i++)
        {
            if (_runtimeAssets[i] != null)
                Destroy(_runtimeAssets[i]);
        }
        _runtimeAssets.Clear();
    }

    private void BuildSecretButtonNextToG()
    {
        Button gButton = _floorButtons[0];
        if (gButton == null) return;

        RectTransform gRect = gButton.GetComponent<RectTransform>();
        if (gRect == null) return;

        float columnSpacing = 143f;
        if (_floorButtons[1] != null)
        {
            RectTransform oneRect = _floorButtons[1].GetComponent<RectTransform>();
            if (oneRect != null)
            {
                float measured = Mathf.Abs(oneRect.anchoredPosition.x - gRect.anchoredPosition.x);
                if (measured > 20f)
                    columnSpacing = measured;
            }
        }

        Sprite keySprite = CreateRoundedBoxSprite(
            128, 18f, 8f,
            KeyFillTop, KeyFillBottom,
            PanelOutlineColor, Color.clear, 0f,
            Vector4.zero);

        GameObject btnObj = new GameObject("SecretCodeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.SetParent(_buttonsPanel, false);
        btnRect.anchorMin = gRect.anchorMin;
        btnRect.anchorMax = gRect.anchorMax;
        btnRect.pivot = gRect.pivot;
        btnRect.sizeDelta = gRect.sizeDelta;
        btnRect.localScale = gRect.localScale;
        btnRect.anchoredPosition = new Vector2(gRect.anchoredPosition.x + columnSpacing, gRect.anchoredPosition.y);

        Image btnImage = btnObj.GetComponent<Image>();
        btnImage.sprite = keySprite;
        btnImage.preserveAspect = true;
        btnImage.color = Color.white;

        Button btn = btnObj.GetComponent<Button>();
        btn.colors = CreateStandardButtonColors();
        btn.onClick.AddListener(OnSecretButtonClicked);

        Text label = CreateTextChild(
            btnRect, "Label", "#", _uiFont, 54, FontStyle.Bold, KeyDarkTextColor,
            Vector2.zero, gRect.sizeDelta, TextAnchor.MiddleCenter, applyRtlFix: false);
        label.raycastTarget = false;

        _secretTriggerButton = btn;
    }

    private void BuildModalPanels()
    {
        Transform modalParent = (_buttonsPanel != null && _buttonsPanel.parent != null)
            ? _buttonsPanel.parent
            : _elevatorUI.transform;

        _modalRoot = new GameObject("SecretEasterEggModal", typeof(RectTransform), typeof(Image));
        RectTransform modalRect = _modalRoot.GetComponent<RectTransform>();
        modalRect.SetParent(modalParent, false);
        modalRect.anchorMin = Vector2.zero;
        modalRect.anchorMax = Vector2.one;
        modalRect.offsetMin = Vector2.zero;
        modalRect.offsetMax = Vector2.zero;

        int targetSiblingIndex = _elevatorUI.transform.GetSiblingIndex() + 1;
        if (_buttonsPanel != null && _buttonsPanel.parent == modalParent)
            targetSiblingIndex = Mathf.Max(targetSiblingIndex, _buttonsPanel.GetSiblingIndex() + 1);
        modalRect.SetSiblingIndex(targetSiblingIndex);

        Image backdrop = _modalRoot.GetComponent<Image>();
        backdrop.color = new Color(0.03f, 0.04f, 0.06f, 0.72f);
        backdrop.raycastTarget = true;

        Sprite cardSprite = CreateRoundedBoxSprite(
            256, 28f, 8f,
            PanelFillTop, PanelFillBottom,
            PanelOutlineColor, PanelCyanTrimColor, 3f,
            new Vector4(36f, 36f, 36f, 36f));

        Sprite screenSprite = CreateRoundedBoxSprite(
            128, 16f, 4f,
            ScreenFillColor, ScreenFillColor,
            PanelOutlineColor, PanelCyanTrimColor, 2f,
            new Vector4(24f, 24f, 24f, 24f));

        _normalScreenSprite = screenSprite;
        _wrongScreenSprite = CreateRoundedBoxSprite(
            128, 16f, 4f, new Color(0.25f, 0.045f, 0.06f), new Color(0.12f, 0.02f, 0.03f),
            PanelOutlineColor, LcdErrorColor, 3f, new Vector4(24f, 24f, 24f, 24f));
        _correctScreenSprite = CreateRoundedBoxSprite(
            128, 16f, 4f, new Color(0.04f, 0.25f, 0.12f), new Color(0.02f, 0.12f, 0.06f),
            PanelOutlineColor, LcdSuccessColor, 3f, new Vector4(24f, 24f, 24f, 24f));

        Sprite actionKeySprite = CreateRoundedBoxSprite(
            128, 18f, 7f,
            KeyFillTop, KeyFillBottom,
            PanelOutlineColor, Color.clear, 0f,
            new Vector4(24f, 24f, 24f, 24f));

        BuildPasscodePanel(modalRect, cardSprite, screenSprite, actionKeySprite);
        BuildResultPanel(modalRect, cardSprite, screenSprite, actionKeySprite);
    }

    private void BuildPasscodePanel(RectTransform modalRect, Sprite cardSprite, Sprite screenSprite, Sprite actionKeySprite)
    {
        _passcodePanel = CreatePanelCard(modalRect, "PasscodePanel", cardSprite, new Vector2(600f, 840f));
        RectTransform cardRect = _passcodePanel.GetComponent<RectTransform>();

        RectTransform lcdRect = CreateSlicedImage(cardRect, "CodeDisplayBox", screenSprite, Color.white,
            new Vector2(0f, 315f), new Vector2(450f, 92f));
        _codeScreen = lcdRect.GetComponent<Image>();
        _codeScreenPosition = lcdRect.anchoredPosition;
        _codeDisplayText = CreateTextChild(
            lcdRect, "CodeDisplayText", "-   -   -   -", _uiFont, 48, FontStyle.Bold, LcdNormalColor,
            Vector2.zero, new Vector2(430f, 84f), TextAnchor.MiddleCenter, applyRtlFix: false);

        _feedbackText = CreateTextChild(
            cardRect, "FeedbackText", string.Empty, _uiFont, 28, FontStyle.Bold, LcdErrorColor,
            new Vector2(0f, 235f), new Vector2(500f, 44f), TextAnchor.MiddleCenter, applyRtlFix: false);

        // Digits 1–4 reuse the floor sprites. The bottom row shares a matching blank key sprite.
        Vector2 keySize = new Vector2(92f, 92f);
        CreateElevatorDigitKey(cardRect, 4, '4', new Vector2(-68f, 155f), keySize);
        CreateElevatorDigitKey(cardRect, 3, '3', new Vector2(68f, 155f), keySize);
        CreateElevatorDigitKey(cardRect, 2, '2', new Vector2(-68f, 48f), keySize);
        CreateElevatorDigitKey(cardRect, 1, '1', new Vector2(68f, 48f), keySize);
        Color keypadFill = new Color32(158, 158, 158, 255);
        Sprite keypadSprite = CreateRoundedBoxSprite(
            128, 16f, 3f, keypadFill, keypadFill, Color.black, Color.clear, 0f, Vector4.zero);
        CreateLabeledKey(cardRect, "Key_0", keypadSprite, "0", new Vector2(-68f, -59f), keySize,
            () => OnDigitPressed('0'));
        CreateLabeledKey(cardRect, "Key_Clear", keypadSprite, "C", new Vector2(68f, -59f), keySize,
            OnBackspacePressed);

        RectTransform hintBoxRect = CreateSlicedImage(
            cardRect, "PasscodeBottomTextBox", screenSprite, new Color(0.85f, 0.88f, 0.92f, 0.92f),
            new Vector2(0f, -195f), new Vector2(510f, 120f));
        _passcodeBottomLabel = CreateTextChild(
            hintBoxRect, "PasscodeBottomText", GetPasscodeBottomText(), _uiFont, 26, FontStyle.Normal,
            new Color(0.93f, 0.95f, 0.97f, 1f),
            Vector2.zero, new Vector2(480f, 108f), TextAnchor.MiddleCenter, applyRtlFix: true);

        _passcodeBackLabel = CreateActionButton(
            cardRect, "PasscodeBackButton", actionKeySprite, "بازگشت",
            new Vector2(0f, -330f), new Vector2(240f, 68f), HandleBackButton);
    }

    private void BuildResultPanel(RectTransform modalRect, Sprite cardSprite, Sprite screenSprite, Sprite actionKeySprite)
    {
        _resultPanel = CreatePanelCard(modalRect, "SecretResultPanel", cardSprite, new Vector2(620f, 560f));
        RectTransform cardRect = _resultPanel.GetComponent<RectTransform>();

        RectTransform bodyBoxRect = CreateSlicedImage(cardRect, "ResultTextBox", screenSprite, Color.white,
            new Vector2(0f, 55f), new Vector2(530f, 320f));
        _resultBodyLabel = CreateTextChild(
            bodyBoxRect, "ResultBodyText", GetRewardPanelText(), _uiFont, 30, FontStyle.Normal,
            new Color(0.95f, 0.97f, 0.99f, 1f),
            Vector2.zero, new Vector2(490f, 290f), TextAnchor.MiddleCenter, applyRtlFix: true);
        _resultBodyLabel.lineSpacing = 1.25f;

        _resultBackLabel = CreateActionButton(
            cardRect, "ResultBackButton", actionKeySprite, "بازگشت",
            new Vector2(0f, -190f), new Vector2(240f, 68f), HandleBackButton);
    }

    private void CreateElevatorDigitKey(
        RectTransform parent,
        int floorIndex,
        char digit,
        Vector2 position,
        Vector2 size)
    {
        Sprite floorSprite = null;
        if (_floorButtons != null && floorIndex >= 0 && floorIndex < _floorButtons.Length && _floorButtons[floorIndex] != null)
        {
            Image floorImg = _floorButtons[floorIndex].GetComponent<Image>();
            if (floorImg != null)
                floorSprite = floorImg.sprite;
        }

        CreateKeypadButton(parent, "Key_" + digit, floorSprite, position, size, () => OnDigitPressed(digit));
    }

    private void CreateLabeledKey(RectTransform parent, string name, Sprite sprite, string caption,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = CreateKeypadButton(parent, name, sprite, position, size, onClick);
        Text label = CreateTextChild(
            rect, "Label", caption, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 64, FontStyle.Bold,
            Color.black, Vector2.zero, size, TextAnchor.MiddleCenter, applyRtlFix: false);
        label.raycastTarget = false;
    }

    private RectTransform CreateKeypadButton(RectTransform parent, string name, Sprite sprite,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image img = btnObj.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = Color.white;

        Button btn = btnObj.GetComponent<Button>();
        btn.colors = CreateStandardButtonColors();
        btn.onClick.AddListener(PlayKeyClick);
        btn.onClick.AddListener(onClick);
        return rect;
    }

    private Text CreateActionButton(
        RectTransform parent,
        string objectName,
        Sprite buttonSprite,
        string rawText,
        Vector2 position,
        Vector2 size,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image img = btnObj.GetComponent<Image>();
        img.sprite = buttonSprite;
        img.type = Image.Type.Sliced;
        img.color = new Color(0.86f, 0.89f, 0.92f, 1f);

        Button btn = btnObj.GetComponent<Button>();
        btn.colors = CreateStandardButtonColors();
        btn.onClick.AddListener(onClick);

        Text label = CreateTextChild(
            rect, "Label", rawText, _uiFont, 28, FontStyle.Bold, KeyDarkTextColor,
            Vector2.zero, new Vector2(size.x - 24f, size.y - 10f), TextAnchor.MiddleCenter, applyRtlFix: true);
        label.raycastTarget = false;
        return label;
    }

    private void OnSecretButtonClicked()
    {
        if (_buttonsPanel != null)
            _buttonsPanel.gameObject.SetActive(false);

        if (_modalRoot != null)
            _modalRoot.SetActive(true);

        // Once the secret code has been solved, never open the passcode prompt again.
        if (_hasSolvedEasterEgg)
        {
            OpenResultPanel();
            return;
        }

        OpenPasscodePanel();
    }

    private void OpenPasscodePanel()
    {
        StopPasscodeFeedback();
        _enteredCode = string.Empty;

        if (_resultPanel != null) _resultPanel.SetActive(false);
        if (_passcodePanel != null) _passcodePanel.SetActive(true);

        RefreshCodeDisplay();
        SetDisplayText(_feedbackText, string.Empty);
        SetDisplayText(_passcodeBottomLabel, GetPasscodeBottomText());
    }

    private void OpenResultPanel()
    {
        StopPasscodeFeedback();
        if (_passcodePanel != null) _passcodePanel.SetActive(false);
        if (_resultPanel != null) _resultPanel.SetActive(true);

        SetDisplayText(_resultBodyLabel, GetRewardPanelText());
    }

    private void OnDigitPressed(char digit)
    {
        if (_hasSolvedEasterEgg)
            return;

        if (_feedbackCoroutine != null)
        {
            StopPasscodeFeedback();
            _enteredCode = string.Empty;
            SetDisplayText(_feedbackText, string.Empty);
        }

        if (_enteredCode.Length >= 4)
            return;

        _enteredCode += digit;
        RefreshCodeDisplay();

        if (_enteredCode.Length < 4)
            return;

        bool isCorrect = string.Equals(_enteredCode, GetSecretCode(), StringComparison.Ordinal);
        _hasSolvedEasterEgg = isCorrect;
        _feedbackCoroutine = StartCoroutine(ShowPasscodeFeedback(isCorrect));
    }

    private void OnBackspacePressed()
    {
        if (_hasSolvedEasterEgg)
            return;

        if (_feedbackCoroutine != null)
        {
            StopPasscodeFeedback();
            _enteredCode = string.Empty;
            SetDisplayText(_feedbackText, string.Empty);
            RefreshCodeDisplay();
            return;
        }

        if (_enteredCode.Length == 0)
            return;

        _enteredCode = _enteredCode.Substring(0, _enteredCode.Length - 1);
        SetDisplayText(_feedbackText, string.Empty);
        RefreshCodeDisplay();
    }

    private IEnumerator ShowPasscodeFeedback(bool isCorrect)
    {
        _codeScreen.sprite = isCorrect ? _correctScreenSprite : _wrongScreenSprite;
        _codeDisplayText.color = isCorrect ? LcdSuccessColor : LcdErrorColor;
        if (!isCorrect)
            SetDisplayText(_feedbackText, GetWrongCodeMessage());

        AudioClip clip = isCorrect ? _correctCodeClip : _wrongCodeClip;
        if (_feedbackAudio != null && clip != null)
            _feedbackAudio.PlayOneShot(clip, GetSfxVolume());

        if (isCorrect)
        {
            yield return new WaitForSecondsRealtime(0.85f);
        }
        else
        {
            const float shakeDuration = 0.26f;
            RectTransform screenRect = _codeScreen.rectTransform;
            for (float elapsed = 0f; elapsed < shakeDuration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / shakeDuration;
                float offset = Mathf.Sin(progress * Mathf.PI * 6f) * (1f - progress) * 9f;
                screenRect.anchoredPosition = _codeScreenPosition + Vector2.right * offset;
                yield return null;
            }

            screenRect.anchoredPosition = _codeScreenPosition;
            yield return new WaitForSecondsRealtime(0.49f);
        }

        _feedbackCoroutine = null;
        _enteredCode = string.Empty;
        ResetCodeScreen();

        if (isCorrect)
        {
            OpenResultPanel();
            yield break;
        }

        RefreshCodeDisplay();
        SetDisplayText(_feedbackText, string.Empty);
    }

    private void StopPasscodeFeedback()
    {
        if (_feedbackCoroutine != null)
        {
            StopCoroutine(_feedbackCoroutine);
            _feedbackCoroutine = null;
        }

        if (_feedbackAudio != null)
            _feedbackAudio.Stop();

        ResetCodeScreen();
    }

    private void ResetCodeScreen()
    {
        if (_codeScreen == null) return;

        _codeScreen.rectTransform.anchoredPosition = _codeScreenPosition;
        _codeScreen.sprite = _normalScreenSprite;
        _codeDisplayText.color = LcdNormalColor;
    }

    private void RefreshCodeDisplay()
    {
        if (_codeDisplayText == null) return;

        char[] slots = new char[4];
        for (int i = 0; i < 4; i++)
            slots[i] = i < _enteredCode.Length ? _enteredCode[i] : '-';

        _codeDisplayText.text = $"{slots[0]}   {slots[1]}   {slots[2]}   {slots[3]}";
    }

    private static void SetDisplayText(Text target, string rawText)
    {
        if (target == null) return;
        if (string.IsNullOrEmpty(rawText))
        {
            target.text = string.Empty;
            return;
        }

        string translated = LocalizationManager.Translate(rawText);
        target.text = FarsiTypewriter.UsesRightToLeft(translated)
            ? FarsiTypewriter.FixRTL(translated, target)
            : translated;
    }

    private static ColorBlock CreateStandardButtonColors()
    {
        ColorBlock cb = ColorBlock.defaultColorBlock;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.95f, 0.98f, 1f, 1f);
        cb.pressedColor = new Color(0.75f, 0.78f, 0.82f, 1f);
        cb.selectedColor = Color.white;
        cb.colorMultiplier = 1f;
        return cb;
    }

    private GameObject CreatePanelCard(RectTransform parent, string name, Sprite cardSprite, Vector2 size)
    {
        GameObject cardObj = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = cardObj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image img = cardObj.GetComponent<Image>();
        img.sprite = cardSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = true;

        return cardObj;
    }

    private RectTransform CreateSlicedImage(
        RectTransform parent,
        string name,
        Sprite sprite,
        Color color,
        Vector2 position,
        Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        return rect;
    }

    private Text CreateTextChild(
        RectTransform parent,
        string name,
        string rawText,
        Font font,
        int fontSize,
        FontStyle fontStyle,
        Color color,
        Vector2 position,
        Vector2 size,
        TextAnchor alignment,
        bool applyRtlFix)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text textComp = go.GetComponent<Text>();
        textComp.font = font;
        textComp.fontSize = fontSize;
        textComp.fontStyle = fontStyle;
        textComp.color = color;
        textComp.alignment = alignment;
        textComp.horizontalOverflow = HorizontalWrapMode.Wrap;
        textComp.verticalOverflow = VerticalWrapMode.Overflow;
        textComp.supportRichText = false;

        if (applyRtlFix)
            SetDisplayText(textComp, rawText);
        else
            textComp.text = rawText ?? string.Empty;

        return textComp;
    }

    private Sprite CreateRoundedBoxSprite(
        int size,
        float cornerRadius,
        float borderWidth,
        Color fillTop,
        Color fillBottom,
        Color borderColor,
        Color innerTrimColor,
        float trimWidth,
        Vector4 sliceBorder)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[size * size];
        float halfSize = size * 0.5f;
        float boxExtent = halfSize - 1.5f;

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)(size - 1);
            Color baseFill = Color.Lerp(fillBottom, fillTop, v);
            float py = (y + 0.5f) - halfSize;

            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - halfSize;
                float sdf = RoundedRectSdf(px, py, boxExtent, boxExtent, cornerRadius);

                float outerAlpha = Mathf.Clamp01(0.5f - sdf);
                if (outerAlpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                Color pixel = baseFill;
                if (sdf > -borderWidth)
                {
                    float borderT = Mathf.Clamp01(sdf + borderWidth);
                    pixel = Color.Lerp(baseFill, borderColor, borderT);
                }
                else if (trimWidth > 0f && sdf > -(borderWidth + trimWidth))
                {
                    float trimT = Mathf.Clamp01(sdf + borderWidth + trimWidth);
                    pixel = Color.Lerp(baseFill, innerTrimColor, trimT);
                }

                pixel.a *= outerAlpha;
                pixels[y * size + x] = pixel;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            sliceBorder);

        _runtimeAssets.Add(tex);
        _runtimeAssets.Add(sprite);
        return sprite;
    }

    private static float RoundedRectSdf(float px, float py, float halfW, float halfH, float radius)
    {
        float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
        float qx = Mathf.Abs(px) - (halfW - r);
        float qy = Mathf.Abs(py) - (halfH - r);
        float outDist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
        float inDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
        return outDist + inDist - r;
    }
}
