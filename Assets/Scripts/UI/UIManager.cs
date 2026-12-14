using ArabicSupport;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Buttons")]
    public Button button1;
    public Button button2;
    [SerializeField] private Text languageLabel;
    [SerializeField] private ButtonTransition buttonTransition;
    [Header("Panels")]
    public RectTransform panel1;
    public RectTransform panel2;
    
    private Button loadButton;
    private float originalStartY;

    private bool panel1Active = false;
    private bool panel2Active = false;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLanguageLabel;
        RefreshLanguageLabel(LocalizationManager.CurrentLanguage);
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLanguageLabel;
    }

    public void ToggleLanguage()
    {
        LocalizationManager.ToggleLanguage();
    }

    private void RefreshLanguageLabel(GameLanguage language)
    {
        if (languageLabel != null)
            languageLabel.text = language == GameLanguage.Persian ? "EN" : ArabicFixer.Fix("فارسی", true, true);
        SaveFeedback.SetMenuButtonLabel(button2, "طراحان");
    }

    private void Awake()
    {
        if (panel1 != null) panel1.gameObject.SetActive(false);
        if (panel2 != null) panel2.gameObject.SetActive(false);
        panel1Active = false;
        panel2Active = false;
        if (button1 == null || button2 == null) return;

        var start = (RectTransform)button1.transform;
        originalStartY = start.anchoredPosition.y;
        loadButton = SaveFeedback.CloneMenuButton(button1, "Load", "بارگذاری", LoadGame);
        loadButton.transform.SetSiblingIndex(start.GetSiblingIndex() + 1);
        buttonTransition?.InsertAfter(start, (RectTransform)loadButton.transform);
        RefreshLoadButton();
    }

    private void Start()
    {
        if (button1 != null) button1.onClick.AddListener(OpenPanel1);
        if (button2 != null) button2.onClick.AddListener(OpenPanel2);
        DeactivateAllPanels();
    }

    private void LoadGame()
    {
        if (!SaveManager.Instance.TryLoadSave())
            RefreshLoadButton();
    }

    private void RefreshLoadButton()
    {
        bool valid = SaveManager.Instance.HasValidSave;
        loadButton.gameObject.SetActive(valid);
        var start = (RectTransform)button1.transform;
        start.anchoredPosition = new Vector2(start.anchoredPosition.x, originalStartY);
        if (!valid) return;
        var credit = (RectTransform)button2.transform;
        var load = (RectTransform)loadButton.transform;
        float spacing = Mathf.Max(start.rect.height, credit.rect.height) + 22f;
        start.anchoredPosition = new Vector2(start.anchoredPosition.x, credit.anchoredPosition.y + 2 * spacing);
        load.anchoredPosition = new Vector2(load.anchoredPosition.x, credit.anchoredPosition.y + spacing);
    }

    public void OpenPanel1()
    {
        DeactivateAllPanels();
        panel1Active = true;
        if (panel1 != null)
        {
            panel1.gameObject.SetActive(true);
            UIAnimationManager.Instance.ShowWindow(panel1, 0.4f);
        }
    }

    public void OpenPanel2()
    {
        DeactivateAllPanels();
        panel2Active = true;
        if (panel2 != null)
        {
            panel2.gameObject.SetActive(true);
            UIAnimationManager.Instance.ShowWindow(panel2, 0.4f);
        }
    }

    public void DeactivateAllPanels()
    {
        SelectionPlayer.instance?.ResetSelection();
        if (panel1 != null && panel1.gameObject.activeSelf)
        {
            UIAnimationManager.Instance.HideWindow(panel1, 0.4f);
        }
        if (panel2 != null && panel2.gameObject.activeSelf)
        {
            UIAnimationManager.Instance.HideWindow(panel2, 0.4f);
        }
        panel1Active = false;
        panel2Active = false;
    }

    private void Deactive()
    {
        DeactivateAllPanels();
    }
    public void ExitGame()
    {
        Debug.Log("Game is quitting...");
        Application.Quit();
    }
}
