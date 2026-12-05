using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Pause : MonoBehaviour
{
    public RectTransform pausePanel;
    private RectTransform backdrop;
    private GameObject previousSelection;
    private Button resume;
    private Button loadButton;
    private Button mainMenuButton;
    private RectTransform resumeButton;
    private Vector2 resumePosition;
    private bool isPaused = false;
    private bool _wasUIActiveBeforePause = false;

    private void OnEnable()
    {
        InputReader.OnPausePressed += TogglePause;
    }

    private void OnDisable()
    {
        InputReader.OnPausePressed -= TogglePause;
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
            }

            var img = pausePanel.GetComponent<Image>();
            if (img != null)
            {
                img.enabled = false;
            }
        }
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
        loadButton.gameObject.SetActive(valid);
        SaveFeedback.SetMenuButtonLabel(loadButton, "بارگذاری");
        SaveFeedback.SetMenuButtonLabel(mainMenuButton, "منوی اصلی");
        float spacing = resumeButton.rect.height + 24f;
        resumeButton.anchoredPosition = resumePosition + Vector2.up * spacing * (valid ? 1f : 0.5f);
        ((RectTransform)loadButton.transform).anchoredPosition = resumePosition;
        ((RectTransform)mainMenuButton.transform).anchoredPosition =
            resumePosition - Vector2.up * spacing * (valid ? 1f : 0.5f);
        SetNavigation(resume, null, valid ? loadButton : mainMenuButton);
        SetNavigation(loadButton, resume, mainMenuButton);
        SetNavigation(mainMenuButton, valid ? loadButton : resume, null);
    }

    private static void SetNavigation(Button button, Button up, Button down)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down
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
