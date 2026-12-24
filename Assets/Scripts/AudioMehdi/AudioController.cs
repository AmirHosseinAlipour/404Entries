using UnityEngine;
using System.Collections.Generic;

public class AudioController : MonoBehaviour
{
    public static AudioController Instance { get; private set; }

    [Range(0f, 1f)]
    public float sfxVolume = 1f;
    [Range(0f, 1f)]
    public float musicVolume = 1f;
    
    public bool isMusicMuted = false;
    public bool isSFXMuted = false;
    private float lastSFXVolume;
    private float lastMusicVolume;

    private List<SoundPlayer> allSFXPlayers = new();
    private List<AudioSource> musicSources = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public float GetEffectiveSFXVolume()
    {
        return isSFXMuted ? 0f : sfxVolume;
    }

    public float GetEffectiveMusicVolume()
    {
        return isMusicMuted ? 0f : musicVolume;
    }

    public void RegisterSFXPlayer(SoundPlayer player)
    {
        if (player == null) return;
        if (!allSFXPlayers.Contains(player))
        {
            allSFXPlayers.Add(player);
        }
        player.SetVolume(GetEffectiveSFXVolume());
    }

    public void RegisterMusic(AudioSource musicSource)
    {
        if (musicSource == null) return;
        if (!musicSources.Contains(musicSource))
        {
            musicSources.Add(musicSource);
        }
        musicSource.mute = isMusicMuted;
        musicSource.volume = GetEffectiveMusicVolume();
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateSFXVolume();
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        UpdateMusicVolume();
    }

    
    public void ToggleMusicMute(bool mute)
    {
        isMusicMuted = mute;
        UpdateMusicVolume();
    }

    public void ToggleSFXMute(bool mute)
    {
        isSFXMuted = mute;
        UpdateSFXVolume();
    }
    
    private void UpdateMusicVolume()
    {
        float volume = GetEffectiveMusicVolume();
        for (int i = musicSources.Count - 1; i >= 0; i--)
        {
            var music = musicSources[i];
            if (music == null)
            {
                musicSources.RemoveAt(i);
                continue;
            }
            music.mute = isMusicMuted;
            music.volume = volume;
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(musicVolume);
        }
    }

    private void UpdateSFXVolume()
    {
        float volume = GetEffectiveSFXVolume();
        for (int i = allSFXPlayers.Count - 1; i >= 0; i--)
        {
            var player = allSFXPlayers[i];
            if (player == null)
            {
                allSFXPlayers.RemoveAt(i);
                continue;
            }
            player.SetVolume(volume);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(sfxVolume);
        }
    }
}