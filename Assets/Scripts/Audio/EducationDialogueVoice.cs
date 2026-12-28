using System;
using UnityEngine;

internal sealed class EducationDialogueVoice
{
    private enum Speaker { Girl, Boy, Clerk }

    private const int VariantCount = 4;
    private const int SampleRate = 24000;
    private const float VoiceVolume = 0.3f;

    private readonly AudioSource _source;
    private readonly AudioClip[,] _clips = new AudioClip[3, VariantCount];
    private FarsiTypewriter _speakerText;
    private double _nextPulse;
    private int _pulseIndex;

    public EducationDialogueVoice(GameObject owner)
    {
        _source = owner.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
    }

    public void Bind(FarsiTypewriter text, string line, bool isPlayer)
    {
        text.OnCharacterTyped = (character, progress) =>
        {
            if (!Amozesh.IsAnyDialogueActive) return;

            Speaker speaker = Speaker.Clerk;
            if (isPlayer)
                speaker = SelectionPlayer.instance != null && SelectionPlayer.instance.PlayerID == 1
                    ? Speaker.Boy : Speaker.Girl;

            Speak(text, speaker, character, progress, line);
        };
        text.OnTypingInterrupted = () =>
        {
            if (_speakerText == text) Stop();
        };
    }

    public void Unbind(FarsiTypewriter text)
    {
        text.OnTypingInterrupted?.Invoke();
        text.OnCharacterTyped = null;
        text.OnTypingInterrupted = null;
    }

    public void Stop()
    {
        if (_source != null) _source.Stop();
        _speakerText = null;
    }

    public void Dispose()
    {
        Stop();
        foreach (AudioClip clip in _clips)
            if (clip != null) UnityEngine.Object.Destroy(clip);
    }

    private void Speak(FarsiTypewriter text, Speaker speaker, char character, float progress, string line)
    {
        if (_source == null || !_source.isActiveAndEnabled) return;
        double now = AudioSettings.dspTime;
        if (_speakerText != text)
        {
            Stop();
            _speakerText = text;
            _nextPulse = now;
            _pulseIndex = 0;
        }

        if (char.IsPunctuation(character))
        {
            double pause = character == '…' || character == '.' ? 0.125 : 0.09;
            _nextPulse = Math.Max(_nextPulse, now + pause);
        }
        if (!char.IsLetterOrDigit(character) || now < _nextPulse) return;

        float sfx = AudioController.Instance != null
            ? AudioController.Instance.GetEffectiveSFXVolume()
            : (AudioManager.Instance != null ? AudioManager.Instance.sfxVolume : 1f);
        if (sfx <= 0.001f) return;

        _nextPulse = now + (speaker == Speaker.Clerk ? 0.078 : 0.06);
        int variant = (character + _pulseIndex++) % VariantCount;
        int speakerIndex = (int)speaker;
        _clips[speakerIndex, variant] ??= CreateSyllable(speaker, variant);

        float ending = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, progress));
        bool question = line.IndexOf('؟') >= 0 || line.IndexOf('?') >= 0;
        bool emphatic = line.IndexOf('!') >= 0;
        _source.pitch = 1f + ending * (question ? 0.19f : -0.13f)
            + Mathf.Sin(_pulseIndex * 1.7f) * 0.045f;
        _source.volume = sfx * VoiceVolume * (emphatic ? 1f : 0.82f);
        _source.clip = _clips[speakerIndex, variant];
        _source.Play();
    }

    private static AudioClip CreateSyllable(Speaker speaker, int variant)
    {
        float fundamental = speaker == Speaker.Girl ? 310f : speaker == Speaker.Boy ? 180f : 225f;
        float brightness = speaker == Speaker.Girl ? 0.36f : speaker == Speaker.Boy ? 0.19f : 0.45f;
        float duration = (speaker == Speaker.Clerk ? 0.083f : 0.065f) + variant * 0.004f;
        float frequency = fundamental * (0.91f + variant * 0.06f);
        float glide = speaker == Speaker.Clerk ? -0.23f : 0.12f;
        float[] samples = new float[Mathf.RoundToInt(duration * SampleRate)];
        float phase = 0f;

        // A short voiced pulse with a shifting harmonic and a soft attack and release.
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / (samples.Length - 1);
            phase += 2f * Mathf.PI * frequency * (1f + glide * t) / SampleRate;
            float envelope = Mathf.SmoothStep(0f, 1f, t / 0.13f)
                * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f));
            float vowel = Mathf.Sin(phase * (3 + variant)) * (0.75f - 0.4f * t);
            samples[i] = envelope * (0.55f * Mathf.Sin(phase) + brightness * vowel
                + 0.14f * Mathf.Sin(phase * 2f));
        }

        AudioClip clip = AudioClip.Create($"Education {speaker} {variant + 1}", samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
