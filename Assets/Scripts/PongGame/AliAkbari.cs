using Unity.Cinemachine;
using UnityEngine;

public class AliAkbari : BaseProfessors
{
    public override ProfessorUIType UIType => ProfessorUIType.InWorldGame;

    [Header("Mini Game")] 
    public GameObject pongGame;
    public PongManager fadeActivator;
    private MusicChange musicChange;

    protected override void Start()
    {
        base.Start();
        musicChange = GetComponent<MusicChange>();
        HideMinigameUI();
        ApplyModernVisualStyles();
    }

    public override void HideMinigameUI()
    {
        base.HideMinigameUI();
        if (pongGame != null) pongGame.SetActive(false);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    protected override void OnDevelopmentSkip()
    {
        if (fadeActivator != null) fadeActivator.StopForDevelopmentSkip();
    }
#endif

    public override void AcceptChallenge()
    {
        if (isMinigameActive || IsAnyMinigameActive) return;
        StartGame();
    }

    public void StartGame()
    {
        if (isMinigameActive || IsAnyMinigameActive) return;
        if (musicChange == null) musicChange = GetComponent<MusicChange>();

        StartMinigame();
        if (fadeActivator != null) fadeActivator.InitialSettings();
        if (pongGame != null) pongGame.SetActive(true);
        if (fadeActivator != null) fadeActivator.FadeInAndActivate();
        if (musicChange != null)
        {
            musicChange.PlayThemeMusic();
        }
        ApplyModernVisualStyles();
    }
}
