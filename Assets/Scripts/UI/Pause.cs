using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ArabicSupport;

public class Pause : MonoBehaviour
{
    private static float volumeBeforeMute = 1f;

    public RectTransform pausePanel;
    [SerializeField] private Sprite languageButtonSprite;
    private RectTransform backdrop;
    private GameObject previousSelection;
    private Button resume;
    private Button loadButton;
    private Button mainMenuButton;
    private Button languageButton;
    private Button soundButton;
    private Sprite soundOnSprite;
    private Sprite soundOffSprite;
    private Text languageLabel;
    private RectTransform resumeButton;
    private Vector2 resumePosition;
    private bool isPaused = false;
    private bool _wasUIActiveBeforePause = false;

    private void OnEnable()
    {
        InputReader.OnPausePressed += TogglePause;
        LocalizationManager.OnLanguageChanged += RefreshLanguage;
    }

    private void OnDisable()
    {
        InputReader.OnPausePressed -= TogglePause;
        LocalizationManager.OnLanguageChanged -= RefreshLanguage;
    }

    private void Start()
    {
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas != null)
        {
            // Above gameplay UI (up to 100) and below the save confirmation (500).
            canvas.overrideSorting = true;
            canvas.sortingOrder = 200;

            var background = new GameObject("Pause Backdrop", typeof(RectTransform), typeof(Image));
            background.layer = canvas.gameObject.layer;
            background.SetActive(false);
            backdrop = (RectTransform)background.transform;
            // Anchor to the canvas so the dimming also covers the area outside the safe area.
            backdrop.SetParent(canvas.transform, false);
            backdrop.SetAsFirstSibling();
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = Vector2.zero;
            backdrop.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.42f);
        }

        if (pausePanel != null)
        {
            resume = pausePanel.GetComponentInChildren<Button>(true);
            if (resume != null)
            {
                resumeButton = (RectTransform)resume.transform;
                resumePosition = resumeButton.anchoredPosition;
                loadButton = SaveFeedback.CloneMenuButton(resume, "Load", "بارگذاری", LoadGame);
                mainMenuButton = SaveFeedback.CloneMenuButton(resume, "Main Menu", "منوی اصلی", LeaveGame);
                CreateLanguageButton();
                CreateSoundButton();
            }

            var img = pausePanel.GetComponent<Image>();
            if (img != null)
            {
                img.enabled = false;
            }
        }
    }

    private void CreateLanguageButton()
    {
        languageButton = CreateCornerButton("Language", 1f);
        var image = languageButton.image;
        image.sprite = languageButtonSprite != null ? languageButtonSprite : resume.image.sprite;
        image.preserveAspect = languageButtonSprite != null;
        languageButton.onClick.AddListener(LocalizationManager.ToggleLanguage);

        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.layer = languageButton.gameObject.layer;
        var labelRect = (RectTransform)label.transform;
        labelRect.SetParent(languageButton.transform, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = new Vector2(1, languageButtonSprite != null ? 0.4f : 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        languageLabel = label.GetComponent<Text>();
        languageLabel.font = resume.GetComponentInChildren<Text>(true).font;
        languageLabel.fontSize = 23;
        languageLabel.alignment = TextAnchor.MiddleCenter;
        languageLabel.color = new Color32(68, 39, 38, 255);
        languageLabel.raycastTarget = false;
    }

    private Button CreateCornerButton(string buttonName, float anchorX)
    {
        var control = new GameObject(buttonName, typeof(RectTransform), typeof(Image), typeof(Button));
        control.layer = pausePanel.gameObject.layer;
        var rect = (RectTransform)control.transform;
        rect.SetParent(pausePanel, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(anchorX, 1f);
        rect.anchoredPosition = new Vector2(Mathf.Lerp(56f, -56f, anchorX), -40f);
        rect.sizeDelta = new Vector2(112f, 112f);

        var button = control.GetComponent<Button>();
        button.targetGraphic = control.GetComponent<Image>();
        return button;
    }

    private void CreateSoundButton()
    {
        soundOnSprite = Resources.Load<Sprite>("UI/PauseSoundOn");
        soundOffSprite = Resources.Load<Sprite>("UI/PauseSoundOff");
        soundButton = CreateCornerButton("Sound", 0f);
        soundButton.image.preserveAspect = true;
        soundButton.onClick.AddListener(ToggleSound);
        RefreshSoundIcon();
    }

    private void ToggleSound()
    {
        if (AudioListener.volume > 0f)
        {
            volumeBeforeMute = AudioListener.volume;
            AudioListener.volume = 0f;
        }
        else
        {
            AudioListener.volume = volumeBeforeMute;
        }

        RefreshSoundIcon();
    }

    private void RefreshSoundIcon()
    {
        if (soundButton != null)
            soundButton.image.sprite = AudioListener.volume > 0f ? soundOnSprite : soundOffSprite;
    }

    public void TogglePause()
    {
        if (isPaused)
        {
            if (SaveManager.Instance.CancelConfirmation()) return;
            OnUnpause();
        }
        else
        {
            OnPause();
        }
    }

    public void OnPause()
    {
        if (isPaused) return;
        isPaused = true;

        var playerObj = GameObject.FindWithTag("Player");
        var player = playerObj != null ? playerObj.GetComponent<PlayerController>() : null;
        _wasUIActiveBeforePause = (player != null && player.isUIActive) ||
                                  BaseProfessors.IsAnyMinigameActive ||
                                  Amozesh.IsAnyDialogueActive;

        PlayerUIModeHelper.PlayerEnterUIMode(player);
        if (pausePanel != null)
        {
            UIAnimationManager.Instance.ShowWindow(backdrop, sortAsDialogue: false);
            UIAnimationManager.Instance.ShowWindow(pausePanel, sortAsDialogue: false);
            pausePanel.GetComponent<CanvasGroup>().interactable = true;
        }
        RefreshSaveOptions();
        RefreshLanguage(LocalizationManager.CurrentLanguage);
        RefreshSoundIcon();
        if (EventSystem.current != null)
        {
            previousSelection = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(resume != null ? resume.gameObject : null);
        }
        Time.timeScale = 0;
    }

    private void RefreshSaveOptions()
    {
        if (loadButton == null) return;

        bool valid = SaveManager.Instance.HasValidSave;
        loadButton.interactable = valid;
        float spacing = resumeButton.rect.height + 24f;
        resumeButton.anchoredPosition = resumePosition + Vector2.up * spacing;
        ((RectTransform)loadButton.transform).anchoredPosition = resumePosition;
        ((RectTransform)mainMenuButton.transform).anchoredPosition =
            resumePosition - Vector2.up * spacing;
        SetNavigation(loadButton, resume, mainMenuButton);
        SetNavigation(mainMenuButton, valid ? loadButton : resume, null);
        SetNavigation(resume, languageButton, valid ? loadButton : mainMenuButton, left: soundButton);
        SetNavigation(languageButton, null, resume, left: soundButton);
        SetNavigation(soundButton, null, resume, right: languageButton);
    }

    private void RefreshLanguage(GameLanguage language)
    {
        if (resume == null) return;
        SaveFeedback.SetMenuButtonLabel(resume, "ادامه بازی");
        SaveFeedback.SetMenuButtonLabel(loadButton, "بارگذاری");
        SaveFeedback.SetMenuButtonLabel(mainMenuButton, "منوی اصلی");
        languageLabel.text = language == GameLanguage.Persian ? "EN" : ArabicFixer.Fix("فارسی", true, true);
    }

    private static void SetNavigation(Button button, Button up, Button down, Button left = null, Button right = null)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down,
            selectOnLeft = left,
            selectOnRight = right
        };
    }

    private void LoadGame()
    {
        var saves = SaveManager.Instance;
        void Load()
        {
            if (!saves.TryLoadSave())
                RefreshSaveOptions();
        }

        if (saves.HasUnsavedProgress)
            saves.Confirm("پیشرفت ذخیره‌نشده از دست می‌رود. آخرین ذخیره بارگذاری شود؟", Load);
        else
            Load();
    }

    private void LeaveGame()
    {
        var saves = SaveManager.Instance;
        if (saves.HasUnsavedProgress)
            saves.Confirm("پیشرفت ذخیره‌نشده از دست می‌رود. به منوی اصلی برگردیم؟", saves.ReturnToMainMenu);
        else
            saves.ReturnToMainMenu();
    }

    public void OnUnpause()
    {
        if (!isPaused) return;
        isPaused = false;
        Time.timeScale = 1;
        if (pausePanel != null)
        {
            pausePanel.GetComponent<CanvasGroup>().interactable = false;
            UIAnimationManager.Instance.HideWindow(pausePanel, 0.2f);
            UIAnimationManager.Instance.HideWindow(backdrop, 0.2f);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(previousSelection);
        }
        previousSelection = null;

        if (!_wasUIActiveBeforePause && !BaseProfessors.IsAnyMinigameActive && !Amozesh.IsAnyDialogueActive)
        {
            PlayerUIModeHelper.PlayerExitUIMode();
        }
        _wasUIActiveBeforePause = false;
    }
}
