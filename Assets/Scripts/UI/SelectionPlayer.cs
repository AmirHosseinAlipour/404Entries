using UnityEngine;
using UnityEngine.UI;

public class SelectionPlayer : MonoBehaviour
{
    public int PlayerID = 0; 
    public static SelectionPlayer instance;
    public RectTransform SumbitButton;
    [SerializeField] private Image girlPortrait;
    [SerializeField] private Image boyPortrait;
    [SerializeField] private Sprite selectedGirlSprite;
    [SerializeField] private Sprite selectedBoySprite;
    public bool HasConfirmedSelection { get; private set; }

    private int? pendingPlayerID;
    public bool CanConfirmSelection => pendingPlayerID.HasValue && !HasConfirmedSelection;

    internal static void UseSavedCharacter(int playerID)
    {
        if (instance == null)
            new GameObject("SelectionPlayer").AddComponent<SelectionPlayer>();
        instance.PlayerID = playerID;
        instance.HasConfirmedSelection = true;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        ResetSelection();
    }

    public void SetPlayerID(int playerID)
    {
        if (HasConfirmedSelection) return;

        pendingPlayerID = playerID;
        UpdateSelectionPortraits();
        if (SumbitButton != null && !SumbitButton.gameObject.activeSelf)
        {
            UIAnimationManager.Instance.ShowWindow(SumbitButton, 0.5f);
        }
    }

    public void ResetSelection()
    {
        pendingPlayerID = null;
        UpdateSelectionPortraits();
        if (SumbitButton != null)
        {
            SumbitButton.gameObject.SetActive(false);
        }
    }

    private void UpdateSelectionPortraits()
    {
        if (girlPortrait != null) girlPortrait.overrideSprite = pendingPlayerID == 0 ? selectedGirlSprite : null;
        if (boyPortrait != null) boyPortrait.overrideSprite = pendingPlayerID == 1 ? selectedBoySprite : null;
    }

    public bool ConfirmSelection()
    {
        if (!CanConfirmSelection) return false;

        PlayerID = pendingPlayerID.Value;
        HasConfirmedSelection = true;
        return true;
    }
}
