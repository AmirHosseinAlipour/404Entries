using System.Collections;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Plays an NPC's one-shot animation and synchronized sound effect once per conversation
/// (or once per trigger visit). Stops cleanly at the final calm frame and never loops,
/// even if the AnimationClip has Loop Time enabled.
/// </summary>
public class NPCTalkAnimationPlayer : MonoBehaviour
{
    public enum TriggerMode
    {
        OnDialogueOpened,
        OnPlayerTriggerEnter
    }

    [Header("Trigger Settings")]
    [Tooltip("OnDialogueOpened: plays once each time dialogue opens. OnPlayerTriggerEnter: plays once each time the player enters this NPC's trigger.")]
    public TriggerMode triggerMode = TriggerMode.OnDialogueOpened;
    public string playerTag = "Player";

    [Header("Animation Settings")]
    public Animator targetAnimator;
    [Tooltip("Exact state name inside the Animator Controller (for Bamdad: 'bamdad').")]
    public string animationStateName = "bamdad";
    public int animatorLayerIndex = 0;
    [Tooltip("Playback duration in seconds. Matches the 2-second animation and audio clip.")]
    [Min(0.05f)] public float animationDuration = 2f;
    [Range(0f, 0.999f)] public float idleNormalizedTime = 0f;
    [Range(0f, 0.999f)] public float endHoldNormalizedTime = 0.999f;
    [Tooltip("Automatically enables the Animator on Start if an AnimatorController is assigned.")]
    public bool autoEnableAnimator = true;

    [Header("Audio Settings")]
    public AudioSource targetAudioSource;
    public AudioClip reactionClip;
    [Range(0f, 1f)] public float clipVolume = 1f;
    [Tooltip("Stops the audio if the clip is longer than animationDuration.")]
    public bool stopAudioAtDurationEnd = true;
    [Tooltip("Stops audio and resets to the idle frame if dialogue closes or player leaves mid-animation.")]
    public bool stopWhenSessionEnds = true;

    [Header("Dialogue Reference (Auto-Detected if Empty)")]
    public enterdialouge targetEnterDialogue;

    private Coroutine _playCoroutine;
    private int _stateHash;
    private bool _hasValidState;
    private bool _hasStarted;
    private bool _wasDialogueOpen;
    private bool _playerInsideTrigger;
    private bool _hasPlayedThisSession;
    private bool _pausedAudioByTimeScale;

#if UNITY_EDITOR
    private void Reset()
    {
        targetAnimator = GetComponent<Animator>();
        if (targetAnimator == null)
            targetAnimator = GetComponentInChildren<Animator>(true);

        targetEnterDialogue = GetComponent<enterdialouge>();
        if (targetEnterDialogue == null)
            targetEnterDialogue = GetComponentInChildren<enterdialouge>(true);

        animationStateName = "bamdad";
        animationDuration = 2f;

        if (reactionClip == null)
        {
            reactionClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/bamdad_baby_cry.wav");
        }
    }
#endif

    private void Awake()
    {
        ResolveReferences();
        ConfigureAudioSource();
    }

    private void Start()
    {
        _hasStarted = true;
        PrepareAnimator();
        HoldAnimatorAt(idleNormalizedTime);
    }

    private void OnEnable()
    {
        if (!_hasStarted) return;

        PrepareAnimator();
        if (!_hasPlayedThisSession)
        {
            HoldAnimatorAt(idleNormalizedTime);
        }
    }

    private void OnDisable()
    {
        StopPlayback(resetToIdle: false);
        _wasDialogueOpen = false;
        _playerInsideTrigger = false;
        _hasPlayedThisSession = false;
        _pausedAudioByTimeScale = false;
    }

    private void LateUpdate()
    {
        if (!_hasStarted || triggerMode != TriggerMode.OnDialogueOpened)
            return;

        bool isOpen = IsDialogueOpen();
        if (isOpen && !_wasDialogueOpen)
        {
            _wasDialogueOpen = true;
            if (!_hasPlayedThisSession)
            {
                _hasPlayedThisSession = true;
                PlayOnce();
            }
        }
        else if (!isOpen && _wasDialogueOpen)
        {
            _wasDialogueOpen = false;
            _hasPlayedThisSession = false;
            if (stopWhenSessionEnds)
            {
                StopPlayback(resetToIdle: true);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggerMode != TriggerMode.OnPlayerTriggerEnter)
            return;

        if (!other.CompareTag(playerTag) || _playerInsideTrigger)
            return;

        _playerInsideTrigger = true;
        if (!_hasPlayedThisSession)
        {
            _hasPlayedThisSession = true;
            PlayOnce();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        _playerInsideTrigger = false;

        if (triggerMode == TriggerMode.OnPlayerTriggerEnter)
        {
            _hasPlayedThisSession = false;
            if (stopWhenSessionEnds)
            {
                StopPlayback(resetToIdle: true);
            }
        }
    }

    /// <summary>
    /// Can also be called manually if needed. Restarts the animation and audio from 0 and plays once.
    /// </summary>
    public void PlayOnce()
    {
        ResolveReferences();
        ConfigureAudioSource();
        PrepareAnimator();

        StopPlayback(resetToIdle: false);
        _playCoroutine = StartCoroutine(PlayOnceRoutine());
    }

    private IEnumerator PlayOnceRoutine()
    {
        float duration = Mathf.Max(0.05f, animationDuration);
        float maxSample = Mathf.Clamp(endHoldNormalizedTime, 0f, 0.999f);

        // Start animation at frame 0 and audio simultaneously
        HoldAnimatorAt(0f);
        StartReactionAudio();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;

            if (Time.timeScale <= 0f)
            {
                if (targetAudioSource != null && targetAudioSource.isPlaying)
                {
                    targetAudioSource.Pause();
                    _pausedAudioByTimeScale = true;
                }
                continue;
            }

            if (_pausedAudioByTimeScale && targetAudioSource != null)
            {
                SyncAudioVolume();
                targetAudioSource.UnPause();
                _pausedAudioByTimeScale = false;
            }
            else
            {
                SyncAudioVolume();
            }

            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            HoldAnimatorAt(Mathf.Min(progress, maxSample));
        }

        // Freeze on the final calm frame (pacifier in mouth)
        HoldAnimatorAt(maxSample);

        if (stopAudioAtDurationEnd && targetAudioSource != null && targetAudioSource.isPlaying)
        {
            targetAudioSource.Stop();
        }

        _pausedAudioByTimeScale = false;
        _playCoroutine = null;
    }

    private void StopPlayback(bool resetToIdle)
    {
        if (_playCoroutine != null)
        {
            StopCoroutine(_playCoroutine);
            _playCoroutine = null;
        }

        if (targetAudioSource != null)
        {
            targetAudioSource.Stop();
        }

        _pausedAudioByTimeScale = false;

        if (resetToIdle)
        {
            HoldAnimatorAt(idleNormalizedTime);
        }
    }

    private void ResolveReferences()
    {
        if (targetAnimator == null)
        {
            targetAnimator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>(true);
        }

        if (targetEnterDialogue == null)
        {
            targetEnterDialogue = GetComponent<enterdialouge>() ?? GetComponentInChildren<enterdialouge>(true);
        }

        if (targetAudioSource == null)
        {
            targetAudioSource = GetComponent<AudioSource>();
            if (targetAudioSource == null)
            {
                targetAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
    }

    private void ConfigureAudioSource()
    {
        if (targetAudioSource == null) return;

        targetAudioSource.playOnAwake = false;
        targetAudioSource.loop = false;
        targetAudioSource.spatialBlend = 0f;
    }

    private void PrepareAnimator()
    {
        if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
        {
            _hasValidState = false;
            return;
        }

        if (autoEnableAnimator && !targetAnimator.enabled)
        {
            targetAnimator.enabled = true;
        }

        if (!targetAnimator.enabled)
        {
            _hasValidState = false;
            return;
        }

        if (!string.IsNullOrWhiteSpace(animationStateName))
        {
            int candidateHash = Animator.StringToHash(animationStateName.Trim());
            if (targetAnimator.HasState(animatorLayerIndex, candidateHash))
            {
                _stateHash = candidateHash;
                _hasValidState = true;
                return;
            }
        }

        AnimatorStateInfo currentState = targetAnimator.GetCurrentAnimatorStateInfo(animatorLayerIndex);
        if (currentState.fullPathHash != 0)
        {
            _stateHash = currentState.fullPathHash;
            _hasValidState = true;
            if (!string.IsNullOrWhiteSpace(animationStateName))
            {
                Debug.LogWarning(
                    $"[NPCTalkAnimationPlayer] State '{animationStateName}' not found on '{gameObject.name}'. Falling back to current default state.",
                    this);
            }
            return;
        }

        _hasValidState = false;
    }

    private void HoldAnimatorAt(float normalizedTime)
    {
        if (!_hasValidState || targetAnimator == null || !targetAnimator.enabled || targetAnimator.runtimeAnimatorController == null)
            return;

        float clamped = Mathf.Clamp(normalizedTime, 0f, 0.999f);
        targetAnimator.Play(_stateHash, animatorLayerIndex, clamped);
        targetAnimator.speed = 0f;
        targetAnimator.Update(0f);
    }

    private void StartReactionAudio()
    {
        if (targetAudioSource == null || reactionClip == null)
            return;

        targetAudioSource.Stop();
        targetAudioSource.clip = reactionClip;
        targetAudioSource.time = 0f;
        SyncAudioVolume();
        _pausedAudioByTimeScale = false;
        targetAudioSource.Play();
    }

    private void SyncAudioVolume()
    {
        if (targetAudioSource == null) return;

        bool isMuted = AudioController.Instance != null && AudioController.Instance.isSFXMuted;
        float sfxVol = AudioController.Instance != null
            ? AudioController.Instance.GetEffectiveSFXVolume()
            : 1f;

        targetAudioSource.mute = isMuted;
        targetAudioSource.volume = Mathf.Clamp01(clipVolume * sfxVol);
    }

    private bool IsDialogueOpen()
    {
        return targetEnterDialogue != null && targetEnterDialogue.IsDialogueActive;
    }
}
