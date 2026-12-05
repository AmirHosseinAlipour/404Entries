using UnityEngine;

public class StartGame : MonoBehaviour
{
    public RectTransform Main_Panel;
    public RectTransform Starting_Game_Panel;
    public AudioSource Starting_Game_Audio;

    public void StartGameButton()
    {
        if (SelectionPlayer.instance == null || !SelectionPlayer.instance.CanConfirmSelection) return;

        var saves = SaveManager.Instance;
        if (saves.HasFile)
            saves.Confirm("بازی جدید ذخیرهٔ قبلی را پاک می‌کند. ادامه می‌دهید؟", BeginNewGame);
        else
            BeginNewGame();
    }

    private void BeginNewGame()
    {
        var selection = SelectionPlayer.instance;
        var saves = SaveManager.Instance;
        if (selection == null || !selection.CanConfirmSelection || !saves.TryDeleteSave()) return;
        selection.ConfirmSelection();

        UIAnimationManager.Instance.HideWindow(Main_Panel, 0.5f);
        UIAnimationManager.Instance.HideWindow(Starting_Game_Panel, 0.5f);
        Starting_Game_Audio.volume = 0;
        var video = FindAnyObjectByType<VideoController>();
        if (video != null)
            video.PlayVideo(saves.StartNewGame);
        else
            saves.StartNewGame();
    }
}
