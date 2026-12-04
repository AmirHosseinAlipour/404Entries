using UnityEngine;
using UnityEngine.UI;

public class Pause : MonoBehaviour
{
    public RectTransform pausePanel;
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
        Canvas c = GetComponentInParent<Canvas>(true);
        if (c != null)
        {
            c.overrideSorting = true;
            c.sortingOrder = 40;
        }

        if (pausePanel != null)
        {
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
            UIAnimationManager.Instance.ShowWindow(pausePanel, 0.25f);
        }
        Time.timeScale = 0;
    }

    public void OnUnpause()
    {
        if (!isPaused) return;
        isPaused = false;
        Time.timeScale = 1;
        if (pausePanel != null)
        {
            UIAnimationManager.Instance.HideWindow(pausePanel, 0.2f);
        }

        if (!_wasUIActiveBeforePause && !BaseProfessors.IsAnyMinigameActive && !Amozesh.IsAnyDialogueActive)
        {
            PlayerUIModeHelper.PlayerExitUIMode();
        }
        _wasUIActiveBeforePause = false;
    }
}
