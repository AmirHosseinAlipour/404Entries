using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Attach to any special Easter Egg character in the scene.
/// Marks the character as visited when the player interacts with it, randomly selects one still-unvisited
/// character from the same <see cref="chainId"/>, and displays that next character's location alongside
/// (or separate from) this character's own dialogue text.
/// </summary>
[DefaultExecutionOrder(-500)]
public class SecretHintCharacter : MonoBehaviour
{
    public enum VisitTriggerMode
    {
        OnDialogueOpened,
        OnPlayerTriggerEnter,
        Manual
    }

    [Header("Chain Settings")]
    [Tooltip("All characters sharing the same Chain ID route randomly among one another.")]
    public string chainId = SecretHintChainManager.DefaultChainId;

    [Tooltip("Ignore inactive GameObjects when selecting the next unvisited character.")]
    public bool onlyIncludeActiveTargets = true;

    [Tooltip("Keep pointing to the same chosen character until that target is visited (prevents re-roll spam).")]
    public bool lockAssignedHintOnceChosen = true;

    [Tooltip("If the previously assigned target has since been visited, pick a remaining unvisited character instead.")]
    public bool retargetIfAssignedTargetVisited = true;

    [Tooltip("Optional: start this character already marked as visited.")]
    public bool startAsVisited = false;

    [Header("This Character's Location (Shown by other characters)")]
    [Tooltip("Location text shown as a hint by other characters when they randomly point to this character.")]
    [TextArea(2, 4)]
    public string characterLocation;

    [Tooltip("Optional English location text used when game language is English.")]
    [TextArea(2, 4)]
    public string englishLocation;

    [Header("Character Base Text (Optional Override)")]
    [Tooltip("Leave empty to automatically keep the existing text configured on this character's dialogue Text.")]
    [TextArea(3, 6)]
    public string customBaseText;

    [Tooltip("Optional English override for this character's base dialogue text.")]
    [TextArea(2, 4)]
    public string englishCustomBaseText;

    [Header("Hint Formatting Overrides (Leave empty to use Manager/Default)")]
    [Tooltip("Use {location} where the next character's location should appear.")]
    [TextArea(2, 4)]
    public string hintFormat;

    [TextArea(2, 4)]
    public string englishHintFormat;

    [Tooltip("Show a final message when all characters in this chain have already been visited.")]
    public bool showHintWhenAllVisited = true;

    [TextArea(2, 4)]
    public string allVisitedHintText;

    [TextArea(2, 4)]
    public string englishAllVisitedHintText;

    [Tooltip("When enabled, inserts a single line break (Shift+Enter) between base text and hint text instead of staying on the same line.")]
    public bool startHintOnNewLine = true;

    [Header("Dialogue References (Auto-Detected if Left Empty)")]
    public enterdialouge targetEnterDialogue;
    public RectTransform targetDialogueWindow;
    public FarsiTypewriter targetTypewriter;
    public Text targetText;

    [Header("Optional Separate Hint Output (Leaves Main Dialogue Text Untouched)")]
    public FarsiTypewriter separateHintTypewriter;
    public Text separateHintText;

    [Header("Trigger Mode & Events")]
    public VisitTriggerMode triggerMode = VisitTriggerMode.OnDialogueOpened;
    public string playerTag = "Player";
    public UnityEvent<string> onHintGenerated;

    [Header("Runtime Status (Read Only)")]
    [SerializeField] private bool debugHasVisited;
    [SerializeField] private SecretHintCharacter debugAssignedNextTarget;
    [SerializeField] private string debugGeneratedHint;

    private string _capturedBaseText;
    private bool _hasCapturedBaseText;
    private bool _hasStarted;
    private bool _wasDialogueOpen;
    private bool _playerInsideTrigger;

    private SecretHintCharacter _assignedTarget;
    private string _lastHintText;
    private string _lastBaseText;

    public bool HasBeenVisited => SecretHintChainManager.IsVisited(this);
    public SecretHintCharacter AssignedNextTarget => _assignedTarget;
    public string LastGeneratedHintText => _lastHintText;

    private void Awake()
    {
        ResetRuntimeState();
        ResolveDialogueTargets();
        CaptureInitialBaseText();
        SecretHintChainManager.Register(this);
        debugHasVisited = HasBeenVisited;
    }

    private void Start()
    {
        _hasStarted = true;
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        SecretHintChainManager.Register(this);
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        _wasDialogueOpen = false;
        _playerInsideTrigger = false;
    }

    private void OnDestroy()
    {
        SecretHintChainManager.Unregister(this);
    }

    private void LateUpdate()
    {
        if (!_hasStarted) return;

        bool isOpen = IsDialogueWindowCurrentlyOpen();
        if (isOpen && !_wasDialogueOpen)
        {
            _wasDialogueOpen = true;
            if (triggerMode == VisitTriggerMode.OnDialogueOpened)
            {
                ActivateClueAndApply();
            }
            else if (HasBeenVisited)
            {
                // Keep UI synchronized cleanly with the latest state when dialogue opens in other trigger modes.
                RefreshDisplayedText(pickTargetIfNeeded: false);
            }
        }
        else if (!isOpen && _wasDialogueOpen)
        {
            _wasDialogueOpen = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerMode != VisitTriggerMode.OnPlayerTriggerEnter || _playerInsideTrigger)
            return;

        if (!other.CompareTag(playerTag))
            return;

        _playerInsideTrigger = true;
        ActivateClueAndApply();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        _playerInsideTrigger = false;
    }

    /// <summary>
    /// Marks this character as visited, selects the next random unvisited character (if any),
    /// and updates the dialogue/hint UI. Can also be invoked directly from UnityEvents/Buttons.
    /// </summary>
    public void ActivateClueAndApply()
    {
        SecretHintChainManager.MarkVisited(this);
        debugHasVisited = HasBeenVisited;
        RefreshDisplayedText(pickTargetIfNeeded: true);
        onHintGenerated?.Invoke(_lastHintText ?? string.Empty);
    }

    public void ResetRuntimeState()
    {
        _assignedTarget = null;
        _lastHintText = string.Empty;
        _lastBaseText = string.Empty;
        _wasDialogueOpen = false;
        _playerInsideTrigger = false;
        debugHasVisited = startAsVisited;
        debugAssignedNextTarget = null;
        debugGeneratedHint = string.Empty;
    }

    public string GetDisplayLocation()
    {
        if (LocalizationManager.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(englishLocation))
        {
            return englishLocation.Trim();
        }

        if (!string.IsNullOrWhiteSpace(characterLocation))
        {
            return LocalizationManager.Translate(characterLocation.Trim());
        }

        return gameObject.name;
    }

    private void RefreshDisplayedText(bool pickTargetIfNeeded)
    {
        ResolveDialogueTargets();
        CaptureInitialBaseText();

        if (pickTargetIfNeeded)
        {
            _assignedTarget = SecretHintChainManager.ResolveNextTarget(
                this,
                _assignedTarget,
                lockAssignedHintOnceChosen,
                retargetIfAssignedTargetVisited,
                onlyIncludeActiveTargets);
        }

        string baseText = ResolveBaseText();
        string hintText = BuildHintText(_assignedTarget);

        _lastBaseText = baseText;
        _lastHintText = hintText;

        debugHasVisited = HasBeenVisited;
        debugAssignedNextTarget = _assignedTarget;
        debugGeneratedHint = hintText;

        ApplyTextToOutputs(baseText, hintText);
    }

    private void HandleLanguageChanged(GameLanguage _)
    {
        if (!HasBeenVisited && !IsDialogueWindowCurrentlyOpen())
            return;

        _lastBaseText = ResolveBaseText();
        _lastHintText = BuildHintText(_assignedTarget);
        debugGeneratedHint = _lastHintText;
        ApplyTextToOutputs(_lastBaseText, _lastHintText);
    }

    private void ResolveDialogueTargets()
    {
        if (targetEnterDialogue == null)
        {
            targetEnterDialogue = GetComponent<enterdialouge>() ?? GetComponentInChildren<enterdialouge>(true);
        }

        if (targetDialogueWindow == null && targetEnterDialogue != null)
        {
            targetDialogueWindow = targetEnterDialogue.dialouge;
        }

        if (targetDialogueWindow == null)
        {
            RectTransform[] rects = GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i] != null && rects[i].gameObject.name.ToLower().Contains("person"))
                {
                    targetDialogueWindow = rects[i];
                    break;
                }
            }
        }

        if (targetTypewriter == null)
        {
            if (targetEnterDialogue != null && targetEnterDialogue.dialougeFtw != null)
            {
                targetTypewriter = targetEnterDialogue.dialougeFtw;
            }
            else if (targetDialogueWindow != null)
            {
                targetTypewriter = targetDialogueWindow.GetComponentInChildren<FarsiTypewriter>(true);
            }
        }

        if (targetText == null)
        {
            if (targetTypewriter != null)
            {
                targetText = targetTypewriter.GetComponent<Text>();
            }
            else if (targetDialogueWindow != null)
            {
                targetText = targetDialogueWindow.GetComponentInChildren<Text>(true);
            }
        }

        if (separateHintText == null && separateHintTypewriter != null)
        {
            separateHintText = separateHintTypewriter.GetComponent<Text>();
        }
    }

    private void CaptureInitialBaseText()
    {
        if (_hasCapturedBaseText) return;

        if (targetText != null && !string.IsNullOrEmpty(targetText.text))
        {
            _capturedBaseText = targetText.text;
            _hasCapturedBaseText = true;
        }
    }

    private bool IsDialogueWindowCurrentlyOpen()
    {
        if (targetEnterDialogue != null && targetEnterDialogue.IsDialogueActive)
            return true;

        return targetDialogueWindow != null && targetDialogueWindow.gameObject.activeInHierarchy;
    }

    private string ResolveBaseText()
    {
        if (LocalizationManager.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(englishCustomBaseText))
        {
            return englishCustomBaseText.Trim();
        }

        string raw = !string.IsNullOrWhiteSpace(customBaseText) ? customBaseText : _capturedBaseText;
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        return LocalizationManager.Translate(raw.Trim());
    }

    private string BuildHintText(SecretHintCharacter nextTarget)
    {
        bool isEnglish = LocalizationManager.CurrentLanguage == GameLanguage.English;
        SecretHintChainManager manager = SecretHintChainManager.GetManager(chainId);

        if (nextTarget == null)
        {
            if (!showHintWhenAllVisited)
                return string.Empty;

            return ResolveAllVisitedMessage(isEnglish, manager);
        }

        string format = ResolveHintTemplate(isEnglish, manager);
        string nextLocation = nextTarget.GetDisplayLocation();

        if (format.Contains("{location}"))
            return format.Replace("{location}", nextLocation);

        return string.Concat(format.TrimEnd(), " ", nextLocation);
    }

    private string ResolveHintTemplate(bool isEnglish, SecretHintChainManager manager)
    {
        if (isEnglish)
        {
            if (!string.IsNullOrWhiteSpace(englishHintFormat))
                return englishHintFormat;
            if (manager != null && !string.IsNullOrWhiteSpace(manager.defaultEnglishHintFormat))
                return manager.defaultEnglishHintFormat;
            if (string.IsNullOrWhiteSpace(hintFormat))
                return SecretHintChainManager.FallbackEnglishHintFormat;
        }

        if (!string.IsNullOrWhiteSpace(hintFormat))
            return hintFormat;
        if (manager != null && !string.IsNullOrWhiteSpace(manager.defaultHintFormat))
            return manager.defaultHintFormat;

        return SecretHintChainManager.FallbackHintFormat;
    }

    private string ResolveAllVisitedMessage(bool isEnglish, SecretHintChainManager manager)
    {
        if (isEnglish)
        {
            if (!string.IsNullOrWhiteSpace(englishAllVisitedHintText))
                return englishAllVisitedHintText;
            if (manager != null && !string.IsNullOrWhiteSpace(manager.defaultEnglishAllVisitedText))
                return manager.defaultEnglishAllVisitedText;
            if (string.IsNullOrWhiteSpace(allVisitedHintText))
                return SecretHintChainManager.FallbackEnglishAllVisitedText;
        }

        if (!string.IsNullOrWhiteSpace(allVisitedHintText))
            return allVisitedHintText;
        if (manager != null && !string.IsNullOrWhiteSpace(manager.defaultAllVisitedText))
            return manager.defaultAllVisitedText;

        return SecretHintChainManager.FallbackAllVisitedText;
    }

    private void ApplyTextToOutputs(string baseText, string hintText)
    {
        if (separateHintTypewriter != null || separateHintText != null)
        {
            if (!string.IsNullOrWhiteSpace(customBaseText) || !string.IsNullOrWhiteSpace(englishCustomBaseText))
            {
                WriteText(targetTypewriter, targetText, baseText);
            }
            WriteText(separateHintTypewriter, separateHintText, hintText);
            return;
        }

        string combined = CombineBaseAndHint(baseText, hintText);
        WriteText(targetTypewriter, targetText, combined);
    }

    private string CombineBaseAndHint(string baseText, string hintText)
    {
        if (string.IsNullOrWhiteSpace(baseText))
            return hintText ?? string.Empty;

        if (string.IsNullOrWhiteSpace(hintText))
            return baseText;

        string sep = startHintOnNewLine ? "\n" : " ";
        return string.Concat(baseText, sep, hintText);
    }

    private static void WriteText(FarsiTypewriter typewriter, Text uiText, string rawText)
    {
        string safeText = rawText ?? string.Empty;

        if (typewriter != null)
        {
            typewriter.SetText(safeText);
            return;
        }

        if (uiText == null) return;

        if (!FarsiTypewriter.UsesRightToLeft(safeText))
        {
            uiText.text = safeText;
            return;
        }

        string[] lines = safeText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = string.IsNullOrWhiteSpace(lines[i])
                ? string.Empty
                : FarsiTypewriter.FixRTL(lines[i], uiText);
        }
        uiText.text = string.Join("\n", lines);
    }
}
