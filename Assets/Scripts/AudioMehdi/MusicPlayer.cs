using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    public AudioSource musicSource;

    void Start()
    {
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        if (AudioController.Instance == null)
        {
            Debug.LogError("AudioController.Instance is null in MusicPlayer");
            return;
        }
        AudioController.Instance.RegisterMusic(musicSource);
    }
}