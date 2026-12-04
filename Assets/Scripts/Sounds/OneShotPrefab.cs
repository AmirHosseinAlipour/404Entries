using UnityEngine;

public class OneShotSound : MonoBehaviour
{
    public void Play(AudioClip clip)
    {
        if (clip == null)
        {
            Destroy(gameObject);
            return;
        }

        if (AudioController.Instance != null &&
            (AudioController.Instance.isSFXMuted || AudioController.Instance.sfxVolume <= 0.001f))
        {
            Destroy(gameObject);
            return;
        }

        AudioSource source = GetComponent<AudioSource>();
        if (source == null)
        {
            Destroy(gameObject);
            return;
        }

        float sfxScale = (AudioController.Instance != null)
            ? AudioController.Instance.GetEffectiveSFXVolume()
            : 1f;
        source.volume = Mathf.Clamp01(source.volume * sfxScale);
        source.clip = clip;
        source.Play();
        Destroy(gameObject, clip.length);
    }
}
