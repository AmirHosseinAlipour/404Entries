using UnityEngine;

public class SelectionPlayer : MonoBehaviour
{
    public int PlayerID = 0; 
    public static SelectionPlayer instance;
    public RectTransform SumbitButton;
    public bool HasConfirmedSelection { get; private set; }

    private int? pendingPlayerID;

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
        UIAnimationManager.Instance.ShowWindow(SumbitButton , 0.5f);
    }

    public void ResetSelection()
    {
        pendingPlayerID = null;
        if (SumbitButton != null)
        {
            SumbitButton.gameObject.SetActive(false);
        }
    }

    public bool ConfirmSelection()
    {
        if (!pendingPlayerID.HasValue || HasConfirmedSelection) return false;

        PlayerID = pendingPlayerID.Value;
        HasConfirmedSelection = true;
        return true;
    }
}
