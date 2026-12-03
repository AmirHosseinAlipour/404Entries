using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ArabicSupport;
using DG.Tweening;

public class TaskUI : MonoBehaviour
{
    public static TaskUI Instance { get; private set; }

    [Header("Panels")]
    public GameObject currentTaskPanel;
    public GameObject allTasksPanel;

    [Header("UI Elements")]
    public Text currentTaskText;
    public Text[] allTaskTexts;
    public Image[] allTaskImages;

    [Header("Sprites")]
    public Sprite doneSprite;
    public Sprite notDoneSprite;

    private FarsiTypewriter _currentTaskFtw;
    private DynamicFontResizer _currentTaskDfr;
    private Button _currentTaskBtn;
    
    private bool firstTime = true;
    private bool _isAllTasksOpen = false;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetTopTaskUIVisible(bool visible)
    {
        if (visible && BaseProfessors.IsAnyMinigameActive)
        {
            return;
        }

        if (currentTaskPanel != null)
        {
            KillPanelTweens(currentTaskPanel);
            currentTaskPanel.SetActive(visible);
            UIUtils.SetAlpha(currentTaskPanel, visible ? 1f : 0f);
        }
        if (!visible && allTasksPanel != null)
        {
            _isAllTasksOpen = false;
            KillPanelTweens(allTasksPanel);
            allTasksPanel.SetActive(false);
            UIUtils.SetAlpha(allTasksPanel, 0f);
        }
    }

    private static void KillPanelTweens(GameObject obj)
    {
        if (obj == null) return;
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt != null) rt.DOKill();
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg != null) cg.DOKill();
    }

    public static void SetTopUIVisible(bool visible)
    {
        if (Instance != null)
        {
            Instance.SetTopTaskUIVisible(visible);
        }
        else
        {
            var curObj = GameObject.FindWithTag("CurrentTaskButton");
            if (curObj != null)
            {
                curObj.SetActive(visible);
                UIUtils.SetAlpha(curObj, visible ? 1f : 0f);
            }
        }
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        TaskManager.OnTasksUpdated += HandleTasksUpdated;
        TaskManager.OnTaskStateChanged += HandleTaskStateChanged;
        InputReader.OnToggleTasksPressed += HandleToggleTasksInput;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        TaskManager.OnTasksUpdated -= HandleTasksUpdated;
        TaskManager.OnTaskStateChanged -= HandleTaskStateChanged;
        InputReader.OnToggleTasksPressed -= HandleToggleTasksInput;
    }

    private void HandleLanguageChanged(GameLanguage newLang)
    {
        UpdateUI();
    }

    private void HandleTasksUpdated()
    {
        UpdateUI();
    }

    private void HandleTaskStateChanged(int index, bool completed)
    {
        UpdateUI();
    }

    private void Start()
    {
        if (currentTaskText != null)
        {
            _currentTaskFtw = currentTaskText.GetComponent<FarsiTypewriter>();
            if (_currentTaskFtw != null)
            {
                _currentTaskFtw.allowClickToSkip = false;
            }
            _currentTaskDfr = currentTaskText.GetComponent<DynamicFontResizer>();
        }

        if (currentTaskPanel != null)
        {
            _currentTaskBtn = currentTaskPanel.GetComponent<Button>();
            if (_currentTaskBtn == null)
            {
                _currentTaskBtn = currentTaskPanel.GetComponentInChildren<Button>();
            }
        }
        
        UpdateUI();
    }

    private void Update()
    {
        if (firstTime)
        {
            firstTime = false;
            _isAllTasksOpen = false;
            if (allTasksPanel != null)
            {
                allTasksPanel.SetActive(false);
            }
            UpdateUI();
        }
    }

    private void HandleToggleTasksInput()
    {
        if (BaseProfessors.IsAnyMinigameActive)
        {
            return;
        }
        bool isTaskDisabled = (_currentTaskBtn != null && !_currentTaskBtn.interactable);
        if (!isTaskDisabled || _isAllTasksOpen || (allTasksPanel != null && allTasksPanel.activeSelf))
        {
            ToggleAllTasksPanel();
        }
    }

    public void UpdateUI()
    {
        var tm = TaskManager.Instance;
        if (tm == null) return;

        int currentIndex = tm.GetCurrentTaskIndex();
        if (currentTaskText != null)
        {
            string taskName = (currentIndex != -1 && tm.taskNames != null && currentIndex < tm.taskNames.Length)
                ? tm.taskNames[currentIndex]
                : "همه مدارک جمع آوری شد!";

            string translated = LocalizationManager.Translate(taskName);

            if (_currentTaskDfr != null)
            {
                string measureText = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
                _currentTaskDfr.SetTextAndResize(measureText);
            }

            if (_currentTaskFtw != null)
            {
                _currentTaskFtw.allowClickToSkip = false;
                _currentTaskFtw.typeWriterEffect = false;
                _currentTaskFtw.SetText(taskName);
                _currentTaskFtw.SkipTyping();
            }
            if (currentTaskText != null)
            {
                currentTaskText.text = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
            }
        }

        if (allTaskTexts == null || tm.taskNames == null || tm.taskCompleted == null) return;

        bool hasNullGaps = false;
        for (int i = 0; i < allTaskTexts.Length; i += 2)
        {
            if (allTaskTexts[i] == null)
            {
                hasNullGaps = true;
                break;
            }
        }

        if (hasNullGaps)
        {
            for (int i = 1; i < allTaskTexts.Length; i += 2)
            {
                if (allTaskTexts[i] == null) continue;
                if (i < tm.taskNames.Length)
                {
                    string rawTaskName = tm.taskNames[i];
                    var ftw = allTaskTexts[i].GetComponent<FarsiTypewriter>();
                    if (ftw != null)
                    {
                        ftw.allowClickToSkip = false;
                        ftw.typeWriterEffect = false;
                        ftw.SetText(rawTaskName);
                        ftw.SkipTyping();
                    }
                    else
                    {
                        string translated = LocalizationManager.Translate(rawTaskName);
                        string fixedText = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
                        allTaskTexts[i].text = fixedText;
                    }
                    allTaskTexts[i].alignment = LocalizationManager.IsRTL ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    if (allTaskImages != null && i < allTaskImages.Length && allTaskImages[i] != null)
                    {
                        bool isDone = i < tm.taskCompleted.Length && tm.taskCompleted[i];
                        allTaskImages[i].sprite = isDone ? doneSprite : notDoneSprite;
                    }
                }
            }
        }
        else
        {
            int missionTaskIndex = 1;
            for (int i = 0; i < allTaskTexts.Length; i++)
            {
                if (allTaskTexts[i] == null) continue;
                while (missionTaskIndex < tm.taskNames.Length && missionTaskIndex % 2 == 0)
                {
                    missionTaskIndex++;
                }
                if (missionTaskIndex < tm.taskNames.Length)
                {
                    string rawTaskName = tm.taskNames[missionTaskIndex];
                    var ftw = allTaskTexts[i].GetComponent<FarsiTypewriter>();
                    if (ftw != null)
                    {
                        ftw.allowClickToSkip = false;
                        ftw.typeWriterEffect = false;
                        ftw.SetText(rawTaskName);
                        ftw.SkipTyping();
                    }
                    else
                    {
                        string translated = LocalizationManager.Translate(rawTaskName);
                        string fixedText = LocalizationManager.IsRTL ? ArabicFixer.Fix(translated, true, true) : translated;
                        allTaskTexts[i].text = fixedText;
                    }
                    allTaskTexts[i].alignment = LocalizationManager.IsRTL ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    if (allTaskImages != null && i < allTaskImages.Length && allTaskImages[i] != null)
                    {
                        bool isDone = missionTaskIndex < tm.taskCompleted.Length && tm.taskCompleted[missionTaskIndex];
                        allTaskImages[i].sprite = isDone ? doneSprite : notDoneSprite;
                    }
                    missionTaskIndex += 2;
                }
            }
        }
    }
    
    public void ToggleAllTasksPanel()
    {
        if (allTasksPanel == null || currentTaskPanel == null) return;

        bool shouldClose = _isAllTasksOpen;
        if (!shouldClose && allTasksPanel.activeSelf)
        {
            CanvasGroup existingCg = allTasksPanel.GetComponent<CanvasGroup>();
            if (existingCg == null || existingCg.interactable)
            {
                shouldClose = true;
            }
        }

        RectTransform allRect = allTasksPanel.GetComponent<RectTransform>();
        RectTransform currRect = currentTaskPanel.GetComponent<RectTransform>();

        if (shouldClose)
        {
            _isAllTasksOpen = false;
            SetCanvasGroupInteractive(allTasksPanel, false);
            SetCanvasGroupInteractive(currentTaskPanel, true);

            if (UIAnimationManager.Instance != null)
            {
                UIAnimationManager.Instance.HideWindow(allRect, 0.5f);
                UIAnimationManager.Instance.ShowWindow(currRect, 0.5f);
            }
            else
            {
                allTasksPanel.SetActive(false);
                currentTaskPanel.SetActive(true);
                UIUtils.SetAlpha(currentTaskPanel, 1f);
            }
            UpdateUI();
        }
        else
        {
            _isAllTasksOpen = true;
            UpdateUI();
            SetCanvasGroupInteractive(currentTaskPanel, false);
            SetCanvasGroupInteractive(allTasksPanel, true);

            if (UIAnimationManager.Instance != null)
            {
                UIAnimationManager.Instance.HideWindow(currRect, 0.5f);
                UIAnimationManager.Instance.ShowWindow(allRect, 0.5f);
            }
            else
            {
                currentTaskPanel.SetActive(false);
                allTasksPanel.SetActive(true);
                UIUtils.SetAlpha(allTasksPanel, 1f);
            }
        }
    }

    private static void SetCanvasGroupInteractive(GameObject obj, bool interactive)
    {
        if (obj == null) return;
        CanvasGroup group = obj.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = obj.AddComponent<CanvasGroup>();
        }
        group.interactable = interactive;
        group.blocksRaycasts = interactive;
    }
}