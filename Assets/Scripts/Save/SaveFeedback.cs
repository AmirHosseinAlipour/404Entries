using System;
using ArabicSupport;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SaveFeedback : MonoBehaviour
{
    [SerializeField] private Sprite notificationIcon;
    [SerializeField] private AudioClip saveSound;
    [SerializeField] private AudioClip restroomFlush;
    [SerializeField] private Font font;
    [SerializeField, Min(0.5f)] private float displaySeconds = 2f;

    private AudioSource sound;
    private AudioSource restroomSound;
    private RectTransform canvasRect;
    private RectTransform safeArea;
    private RectTransform toast;
    private Text toastLabel;
    private string toastMessage;
    private float hideAt;
    private RectTransform modal;
    private Text prompt;
    private Text yesLabel;
    private Text noLabel;
    private Button yes;
    private GameObject previousSelection;
    private Action accept;
    private Action decline;
    private string promptMessage;

    public bool IsConfirming => modal != null && modal.gameObject.activeSelf;

    public static SaveFeedback GetOrCreate(SaveManager owner)
    {
        var prefab = Resources.Load<SaveFeedback>("UI/Save Feedback");
        if (prefab != null)
            return Instantiate(prefab, owner.transform);

        var fallback = new GameObject("Save Feedback").AddComponent<SaveFeedback>();
        fallback.transform.SetParent(owner.transform, false);
        return fallback;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += RefreshText;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshText;

    private void Update()
    {
        if (toast != null && toast.gameObject.activeSelf && Time.unscaledTime >= hideAt)
            toast.gameObject.SetActive(false);
    }

    private static float SfxVolume =>
        AudioController.Instance != null ? AudioController.Instance.GetEffectiveSFXVolume() : 1f;

    public void ShowSaved(bool playAutosaveSound)
    {
        ShowMessage("بازی ذخیره شد");
        float volume = SfxVolume;
        if (!playAutosaveSound || saveSound == null || volume <= 0f) return;

        if (sound == null)
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
        }
        if (!sound.isPlaying)
            sound.PlayOneShot(saveSound, volume);
    }

    internal void PlayRestroomFlush()
    {
        float volume = SfxVolume;
        if (restroomFlush == null || volume <= 0f) return;

        if (restroomSound == null)
        {
            restroomSound = gameObject.AddComponent<AudioSource>();
            restroomSound.playOnAwake = false;
        }
        restroomSound.clip = restroomFlush;
        restroomSound.volume = volume;
        restroomSound.Play();
    }

    internal void StopRestroomFlush()
    {
        if (restroomSound != null)
            restroomSound.Stop();
    }

    public void ShowMessage(string message)
    {
        EnsureCanvas();
        if (toast == null)
        {
            toast = NewRect("Save Notification", safeArea);
            Place(toast, new Vector2(1, 0), new Vector2(-32, 32), new Vector2(320, 70));
            toast.pivot = new Vector2(1, 0);
            AddImage(toast, new Color32(30, 26, 34, 247), false);
            var border = toast.gameObject.AddComponent<Outline>();
            border.effectColor = new Color32(209, 157, 88, 255);
            border.effectDistance = new Vector2(3, -3);

            if (notificationIcon != null)
            {
                var icon = NewRect("Save Icon", toast);
                Place(icon, new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(42, 42));
                var image = AddImage(icon, Color.white, false);
                image.sprite = notificationIcon;
                image.preserveAspect = true;
            }

            var label = NewRect("Message", toast);
            Stretch(label, new Vector2(notificationIcon == null ? 12 : 68, 0), new Vector2(-12, 0));
            toastLabel = AddText(label, 27);
        }

        toastMessage = message;
        SetLabel(toastLabel, message);
        hideAt = Time.unscaledTime + displaySeconds;
        toast.gameObject.SetActive(true);
    }

    public void Confirm(string message, Action confirm, Action cancel = null)
    {
        if (!IsConfirming)
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        EnsureCanvas();
        if (modal == null)
        {
            modal = NewRect("Save Confirmation", canvasRect);
            Stretch(modal, Vector2.zero, Vector2.zero);
            AddImage(modal, new Color32(15, 11, 18, 200), true);

            var card = NewRect("Confirmation Card", modal);
            Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740, 300));
            var paper = AddImage(card, Color.white, true);
            paper.sprite = Resources.Load<Sprite>("UI/professor_prompt_panel");
            paper.type = Image.Type.Sliced;
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -8);
            shadow.effectColor = new Color32(44, 25, 45, 170);

            var label = NewRect("Prompt", card);
            Stretch(label, new Vector2(40, 102), new Vector2(-40, -22));
            prompt = AddText(label, 33);
            prompt.color = new Color32(68, 39, 38, 255);

            yes = DialogButton(card, "Yes", new Vector2(-146, 52), () => CloseConfirmation(true), out yesLabel);
            DialogButton(card, "No", new Vector2(146, 52), () => CloseConfirmation(false), out noLabel);
        }

        promptMessage = message;
        accept = confirm;
        decline = cancel;
        RefreshText(LocalizationManager.CurrentLanguage);
        modal.gameObject.SetActive(true);
        var no = noLabel.GetComponentInParent<Button>();
        var navigation = yes.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnRight = no;
        yes.navigation = navigation;
        navigation.selectOnRight = null;
        navigation.selectOnLeft = yes;
        no.navigation = navigation;
        EventSystem.current?.SetSelectedGameObject(no.gameObject);
    }

    public bool CancelConfirmation()
    {
        if (!IsConfirming) return false;
        CloseConfirmation(false);
        return true;
    }

    private void CloseConfirmation(bool confirmed)
    {
        var callback = confirmed ? accept : decline;
        accept = null;
        decline = null;
        modal.gameObject.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(previousSelection);
        previousSelection = null;
        callback?.Invoke();
    }

    private void RefreshText(GameLanguage language)
    {
        if (toastLabel != null) SetLabel(toastLabel, toastMessage);
        if (prompt == null) return;
        SetLabel(prompt, promptMessage);
        FitSingleLine(prompt, 33, 18, 1020f);
        SetLabel(yesLabel, "بله");
        SetLabel(noLabel, "خیر");
    }

    public static Button CloneMenuButton(Button template, string name, string label, UnityAction action)
    {
        var button = Instantiate(template, template.transform.parent);
        button.name = name;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        foreach (var nested in button.GetComponentsInChildren<Button>(true))
            if (nested != button)
                nested.enabled = false;

        SetMenuButtonLabel(button, label);
        return button;
    }

    internal static void SetMenuButtonLabel(Button button, string label)
    {
        var typewriter = button.GetComponentInChildren<FarsiTypewriter>(true);
        if (typewriter != null)
        {
            typewriter.typeWriterEffect = false;
            typewriter.allowClickToSkip = false;
            typewriter.SetText(label);
        }
        else
            SetLabel(button.GetComponentInChildren<Text>(true), label);
    }

    private void EnsureCanvas()
    {
        if (canvasRect != null) return;

        canvasRect = NewRect("Save UI", transform);
        var canvas = canvasRect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        safeArea = NewRect("Safe Area", canvasRect);
        var scaler = canvasRect.gameObject.AddComponent<SafeAreaCanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.SetContent(safeArea);
        canvasRect.gameObject.AddComponent<GraphicRaycaster>();
    }

    private Button DialogButton(RectTransform card, string name, Vector2 position, UnityAction action, out Text label)
    {
        var rect = NewRect(name, card);
        Place(rect, new Vector2(0.5f, 0), position, new Vector2(232, 76));
        var image = AddImage(rect, Color.white, true);
        image.sprite = Resources.Load<Sprite>("UI/professor_choice_normal");
        image.type = Image.Type.Sliced;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var hover = Resources.Load<Sprite>("UI/professor_choice_hover");
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = hover,
            selectedSprite = hover,
            pressedSprite = Resources.Load<Sprite>("UI/professor_choice_pressed")
        };
        button.onClick.AddListener(action);

        var textRect = NewRect("Label", rect);
        Stretch(textRect, Vector2.zero, new Vector2(0, -6));
        label = AddText(textRect, 30);
        label.color = new Color32(68, 39, 38, 255);
        return button;
    }

    private Text AddText(RectTransform rect, int size)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color32(255, 242, 219, 255);
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 18;
        text.resizeTextMaxSize = size;
        return text;
    }

    private static void SetLabel(Text text, string raw)
    {
        if (text == null) return;
        string translated = LocalizationManager.Translate(raw);
        text.text = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
    }

    private static void FitSingleLine(Text text, int maxFontSize, int minFontSize, float fallbackWidth)
    {
        if (text == null || string.IsNullOrEmpty(text.text) || text.font == null) return;

        text.resizeTextForBestFit = false;
        float availableWidth = text.rectTransform.rect.width > 20f
            ? text.rectTransform.rect.width
            : fallbackWidth;
        float availableHeight = text.rectTransform.rect.height > 10f
            ? text.rectTransform.rect.height
            : 120f;

        TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(availableWidth, availableHeight));
        settings.resizeTextForBestFit = false;
        settings.scaleFactor = 1f;

        int chosenSize = maxFontSize;
        while (chosenSize > minFontSize)
        {
            settings.fontSize = chosenSize;
            float preferredWidth = text.cachedTextGeneratorForLayout.GetPreferredWidth(text.text, settings);
            if (preferredWidth <= availableWidth - 16f)
                break;
            chosenSize--;
        }

        text.fontSize = chosenSize;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static Image AddImage(RectTransform rect, Color color, bool raycast)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
