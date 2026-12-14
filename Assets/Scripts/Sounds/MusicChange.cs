using System.Collections;
using UnityEngine;

public class MusicChange : MonoBehaviour
{
    public GameObject Music3D;
    public AudioClip MusicToChange;
    public AudioSource ThemeMusic;
    public MainMusicConfig mainMusicConfig;
    public float fadeDuration = 0.3f;

    private Coroutine _fadeCoroutine;

    private static Coroutine s_activeFadeCoroutine;
    private static MusicChange s_activeFadeRunner;
    private static int s_fadeGeneration = 0;
    private static bool s_isThemeMusicActive = false;
    private static AudioSource s_sharedThemeMusic;
    private static GameObject s_sharedMusic3D;
    private static AudioClip s_sharedMainClip;

    public static bool IsMinigameOrOverlayMusicActive => s_isThemeMusicActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        s_activeFadeCoroutine = null;
        s_activeFadeRunner = null;
        s_fadeGeneration = 0;
        s_isThemeMusicActive = false;
        s_sharedThemeMusic = null;
        s_sharedMusic3D = null;
        s_sharedMainClip = null;
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        fadeDuration = 0.3f;
        ResolveReferences();
        if (ThemeMusic != null && AudioController.Instance != null)
        {
            AudioController.Instance.RegisterMusic(ThemeMusic);
        }
    }

    private static MainMusicConfig FindMainMusicConfig()
    {
        MainMusicConfig[] configs = Resources.FindObjectsOfTypeAll<MainMusicConfig>();
        if (configs == null) return null;
        for (int i = 0; i < configs.Length; i++)
        {
            if (configs[i] != null && configs[i].mainMusic != null)
            {
                return configs[i];
            }
        }
        return configs.Length > 0 ? configs[0] : null;
    }

    public static void SetSharedMainClip(AudioClip clip)
    {
        if (clip != null)
        {
            s_sharedMainClip = clip;
        }
    }

    private void ResolveReferences()
    {
        if (ThemeMusic == null)
        {
            if (s_sharedThemeMusic != null)
            {
                ThemeMusic = s_sharedThemeMusic;
            }
            else
            {
                GameObject themeObj = GameObject.Find("ThemeMusic");
                if (themeObj != null) ThemeMusic = themeObj.GetComponent<AudioSource>();
            }
        }
        if (ThemeMusic != null)
        {
            s_sharedThemeMusic = ThemeMusic;
        }

        if (mainMusicConfig == null)
        {
            mainMusicConfig = FindMainMusicConfig();
        }
        if (s_sharedMainClip == null && mainMusicConfig != null && mainMusicConfig.mainMusic != null)
        {
            s_sharedMainClip = mainMusicConfig.mainMusic;
        }
        else if (s_sharedMainClip == null && ThemeMusic != null && !s_isThemeMusicActive && ThemeMusic.clip != null)
        {
            s_sharedMainClip = ThemeMusic.clip;
        }

        if (Music3D == null)
        {
            if (s_sharedMusic3D != null)
            {
                Music3D = s_sharedMusic3D;
            }
            else
            {
                GameObject found3D = GameObject.Find("3DSoundEffects");
                if (found3D == null)
                {
                    Audio2DFalloff anyFalloff = FindAnyObjectByType<Audio2DFalloff>(FindObjectsInactive.Include);
                    if (anyFalloff != null)
                    {
                        found3D = anyFalloff.transform.parent != null
                            ? anyFalloff.transform.parent.gameObject
                            : anyFalloff.gameObject;
                    }
                }
                Music3D = found3D;
            }
        }
        if (Music3D != null)
        {
            s_sharedMusic3D = Music3D;
        }
    }

    public void Set3DMusicActive(bool active)
    {
        ResolveReferences();

        if (BaseProfessors.IsAnyMinigameActive)
        {
            active = false;
        }

        Audio2DFalloff.SetGlobalMuted(!active);

        GameObject target3D = Music3D != null ? Music3D : s_sharedMusic3D;
        if (target3D != null)
        {
            if (!active)
            {
                Audio2DFalloff[] falloffs = target3D.GetComponentsInChildren<Audio2DFalloff>(true);
                for (int i = 0; i < falloffs.Length; i++)
                {
                    if (falloffs[i] != null) falloffs[i].ApplyMuteStateImmediate(true);
                }
                if (target3D.activeSelf) target3D.SetActive(false);
            }
            else
            {
                // Apply falloff volume before re-enabling so PlayOnAwake AudioSources never spike for 1 frame
                Audio2DFalloff[] falloffs = target3D.GetComponentsInChildren<Audio2DFalloff>(true);
                for (int i = 0; i < falloffs.Length; i++)
                {
                    if (falloffs[i] != null) falloffs[i].ApplyMuteStateImmediate(false);
                }
                if (!target3D.activeSelf) target3D.SetActive(true);
            }
        }
    }

    public void ToggleMusic()
    {
        // Sync idempotently rather than blindly flipping activeSelf (prevents double-toggle inversions)
        bool shouldBeActive = !BaseProfessors.IsAnyMinigameActive && !s_isThemeMusicActive;
        Set3DMusicActive(shouldBeActive);
    }

    private void StopSharedFade()
    {
        s_fadeGeneration++;
        if (s_activeFadeCoroutine != null && s_activeFadeRunner != null)
        {
            s_activeFadeRunner.StopCoroutine(s_activeFadeCoroutine);
        }
        s_activeFadeCoroutine = null;
        s_activeFadeRunner = null;

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }
    }

    private void OnDisable()
    {
        // If this GameObject is disabled mid-fade, ensure ThemeMusic is not stranded at partial/zero volume
        if (s_activeFadeRunner == this && ThemeMusic != null && s_isThemeMusicActive)
        {
            ThemeMusic.mute = AudioController.Instance != null && AudioController.Instance.isMusicMuted;
            ThemeMusic.volume = GetTargetVolume();
            s_activeFadeCoroutine = null;
            s_activeFadeRunner = null;
            _fadeCoroutine = null;
        }
    }

    public void PlayThemeMusic()
    {
        ResolveReferences();
        s_isThemeMusicActive = true;
        Set3DMusicActive(false);

        if (ThemeMusic == null || MusicToChange == null) return;

        bool isMuted = AudioController.Instance != null && AudioController.Instance.isMusicMuted;

        if (ThemeMusic.clip == MusicToChange && ThemeMusic.isPlaying)
        {
            ThemeMusic.mute = isMuted;
            ThemeMusic.volume = GetTargetVolume();
            return;
        }

        StopSharedFade();

        // Stop the main/previous track immediately so minigame/elevator music takes over cleanly
        ThemeMusic.Stop();
        ThemeMusic.clip = MusicToChange;
        ThemeMusic.mute = isMuted;

        if (gameObject.activeInHierarchy && enabled)
        {
            int token = ++s_fadeGeneration;
            s_activeFadeRunner = this;
            ThemeMusic.volume = 0f;
            ThemeMusic.Play();
            _fadeCoroutine = StartCoroutine(FadeInCurrentMusic(token));
            s_activeFadeCoroutine = _fadeCoroutine;
        }
        else
        {
            ThemeMusic.volume = GetTargetVolume();
            ThemeMusic.Play();
        }
    }

    public void PlayMainMusic()
    {
        ResolveReferences();
        s_isThemeMusicActive = false;
        StopSharedFade();

        if (ThemeMusic != null)
        {
            AudioClip targetMain = s_sharedMainClip != null
                ? s_sharedMainClip
                : (mainMusicConfig != null ? mainMusicConfig.mainMusic : null);

            if (targetMain != null && ThemeMusic.clip != targetMain)
            {
                ThemeMusic.Stop();
                ThemeMusic.clip = targetMain;
                ThemeMusic.Play();
            }
            else if (!ThemeMusic.isPlaying && ThemeMusic.clip != null)
            {
                ThemeMusic.Play();
            }

            ThemeMusic.mute = AudioController.Instance != null && AudioController.Instance.isMusicMuted;
            ThemeMusic.volume = GetTargetVolume();
        }

        Set3DMusicActive(!BaseProfessors.IsAnyMinigameActive);
    }

    public static void RestoreMainMusicGlobal()
    {
        s_isThemeMusicActive = false;
        if (s_activeFadeCoroutine != null && s_activeFadeRunner != null)
        {
            s_activeFadeRunner.StopCoroutine(s_activeFadeCoroutine);
        }
        s_activeFadeCoroutine = null;
        s_activeFadeRunner = null;

        if (s_sharedThemeMusic == null)
        {
            GameObject themeObj = GameObject.Find("ThemeMusic");
            if (themeObj != null) s_sharedThemeMusic = themeObj.GetComponent<AudioSource>();
        }

        if (s_sharedThemeMusic != null)
        {
            if (s_sharedMainClip == null)
            {
                MainMusicConfig cfg = FindMainMusicConfig();
                if (cfg != null) s_sharedMainClip = cfg.mainMusic;
            }

            if (s_sharedMainClip != null && s_sharedThemeMusic.clip != s_sharedMainClip)
            {
                s_sharedThemeMusic.Stop();
                s_sharedThemeMusic.clip = s_sharedMainClip;
                s_sharedThemeMusic.Play();
            }
            else if (!s_sharedThemeMusic.isPlaying && s_sharedThemeMusic.clip != null)
            {
                s_sharedThemeMusic.Play();
            }

            bool muted = AudioController.Instance != null && AudioController.Instance.isMusicMuted;
            float vol = (AudioController.Instance != null)
                ? AudioController.Instance.GetEffectiveMusicVolume()
                : 1f;
            s_sharedThemeMusic.mute = muted;
            s_sharedThemeMusic.volume = vol;
        }

        bool enable3D = !BaseProfessors.IsAnyMinigameActive;
        Audio2DFalloff.SetGlobalMuted(!enable3D);
        if (s_sharedMusic3D == null)
        {
            Audio2DFalloff anyFalloff = FindAnyObjectByType<Audio2DFalloff>(FindObjectsInactive.Include);
            if (anyFalloff != null)
            {
                s_sharedMusic3D = anyFalloff.transform.parent != null
                    ? anyFalloff.transform.parent.gameObject
                    : anyFalloff.gameObject;
            }
        }
        if (s_sharedMusic3D != null)
        {
            Audio2DFalloff[] falloffs = s_sharedMusic3D.GetComponentsInChildren<Audio2DFalloff>(true);
            for (int i = 0; i < falloffs.Length; i++)
            {
                if (falloffs[i] != null) falloffs[i].ApplyMuteStateImmediate(!enable3D);
            }
            if (s_sharedMusic3D.activeSelf != enable3D)
            {
                s_sharedMusic3D.SetActive(enable3D);
            }
        }
    }

    private float GetTargetVolume()
    {
        if (AudioController.Instance != null)
        {
            return AudioController.Instance.GetEffectiveMusicVolume();
        }
        return (ThemeMusic != null) ? Mathf.Clamp01(ThemeMusic.volume) : 1f;
    }

    private IEnumerator FadeInCurrentMusic(int token)
    {
        if (ThemeMusic == null) yield break;

        float duration = Mathf.Clamp(fadeDuration, 0.05f, 0.5f);

        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            if (!s_isThemeMusicActive || s_fadeGeneration != token) yield break;
            ThemeMusic.mute = AudioController.Instance != null && AudioController.Instance.isMusicMuted;
            ThemeMusic.volume = Mathf.Lerp(0f, GetTargetVolume(), t / duration);
            yield return null;
        }

        if (!s_isThemeMusicActive || s_fadeGeneration != token) yield break;

        ThemeMusic.mute = AudioController.Instance != null && AudioController.Instance.isMusicMuted;
        ThemeMusic.volume = GetTargetVolume();
        if (s_activeFadeRunner == this)
        {
            s_activeFadeCoroutine = null;
            s_activeFadeRunner = null;
        }
        _fadeCoroutine = null;
    }
}
