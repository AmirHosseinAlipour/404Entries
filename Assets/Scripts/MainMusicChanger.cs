using UnityEngine;

public class MainMusicChanger : MonoBehaviour
{
    public AudioClip[] soudns;
    public AudioSource ThemeMusic;
    public RectTransform MusicPlayer; 
    public void ChangeMusic(int i)
    {
        if (soudns == null || i < 0 || i >= soudns.Length || soudns[i] == null) return;

        if (ThemeMusic == null)
        {
            GameObject themeObj = GameObject.Find("ThemeMusic");
            if (themeObj != null) ThemeMusic = themeObj.GetComponent<AudioSource>();
        }

        MusicChange.SetSharedMainClip(soudns[i]);

        if (ThemeMusic != null)
        {
            ThemeMusic.Stop();
            ThemeMusic.clip = soudns[i];
            if (AudioController.Instance != null)
            {
                ThemeMusic.mute = AudioController.Instance.isMusicMuted;
                ThemeMusic.volume = AudioController.Instance.GetEffectiveMusicVolume();
            }
            ThemeMusic.Play();
        }
    }

    public void  ToggleOpenMusic()
    {
        UIAnimationManager.Instance.ShowWindow(MusicPlayer , 0.5f );
    }

    public void ToggleCloseMusic()
    {
        UIAnimationManager.Instance.HideWindow(MusicPlayer , 0.5f );
    }


}
