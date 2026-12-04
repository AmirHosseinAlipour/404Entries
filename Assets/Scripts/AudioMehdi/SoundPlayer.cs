using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class SoundPlayer : MonoBehaviour
{
    [System.Serializable]
    public class NamedClip
    {
        public string name;
        public AudioClip clip;
    }

    public List<NamedClip> clips;
    private Dictionary<string, AudioClip> clipMap;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        clipMap = new Dictionary<string, AudioClip>();
        if (clips != null)
        {
            foreach (var c in clips)
            {
                if (c != null && !string.IsNullOrEmpty(c.name))
                    clipMap[c.name] = c.clip;
            }
        }

        AudioController.Instance?.RegisterSFXPlayer(this);
    }

    void Start()
    {
        // Ensure registration even if AudioController initialized after this Awake()
        AudioController.Instance?.RegisterSFXPlayer(this);
    }

    public void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = Mathf.Clamp01(volume);
            audioSource.mute = AudioController.Instance != null && AudioController.Instance.isSFXMuted;
        }
    }

    public void Stop()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    public void Play(string clipName)
    {
        if (clipMap == null)
        {
            clipMap = new Dictionary<string, AudioClip>();
            if (clips != null)
            {
                foreach (var c in clips)
                {
                    if (c != null && !string.IsNullOrEmpty(c.name))
                        clipMap[c.name] = c.clip;
                }
            }
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (clipMap.TryGetValue(clipName, out var clip) && clip != null)
        {
            float effectiveVol = (AudioController.Instance != null)
                ? AudioController.Instance.GetEffectiveSFXVolume()
                : audioSource.volume;

            if (effectiveVol <= 0.001f || (AudioController.Instance != null && AudioController.Instance.isSFXMuted))
            {
                return;
            }

            // PlayOneShot multiplies audioSource.volume by volumeScale, so pass 1f when syncing audioSource.volume
            audioSource.mute = false;
            audioSource.volume = effectiveVol;
            audioSource.PlayOneShot(clip, 1f);
        }
    }
    
    public AudioClip GetClipByName(string name)
    {
        if (clipMap.TryGetValue(name, out AudioClip clip))
        {
            return clip;
        }
        return null;
    }
}