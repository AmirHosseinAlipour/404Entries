using Unity.Cinemachine;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(AudioSource))]
public class Audio2DFalloff : MonoBehaviour
{
    public Transform listenerTransform;
    public float maxDistance = 30f;
    public float minDistance = 1f;
    public float panWidth = 10f;
    [Tooltip("The lowest volume the sound will falloff to (0 = silent, 1 = max).")]
    [Range(0.0f, 1.0f)]
    public float minVolume = 0.0f;
    [SerializeField] private bool isCrowdAmbience;

    private const float CrowdVolume = 0.8f;
    private const float EducationRoomCrowdVolume = CrowdVolume * 0.08f;

    private static bool s_globalMuted = false;

    private AudioSource audioSource;
    private Transform sourceTransform;
    private bool _hasCustomListener = false;
    private bool _wasPausedByMute = false;
    private float _nextListenerLookupTime = 0f;
    private float _crowdVolume = CrowdVolume;
    private float _crowdBlendStartVolume = CrowdVolume;
    private bool _crowdDucked;
    private CinemachineBrain _cameraBrain;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        s_globalMuted = false;
    }

    public static void SetGlobalMuted(bool muted)
    {
        s_globalMuted = muted;
    }

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        sourceTransform = transform;
        _hasCustomListener = listenerTransform != null;
        ApplyProximityAudio();
    }

    void OnEnable()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (sourceTransform == null) sourceTransform = transform;
        ApplyProximityAudio();
    }

    void Start()
    {
        ResolveListener(force: true);
        ApplyProximityAudio();
    }

    void LateUpdate()
    {
        if (isCrowdAmbience) UpdateCrowdBlend();
        ApplyProximityAudio();
    }

    private void UpdateCrowdBlend()
    {
        if (_cameraBrain == null && Camera.main != null)
            _cameraBrain = Camera.main.GetComponent<CinemachineBrain>();
        if (_cameraBrain == null) return;

        bool duck = CameraSwitch.DucksCrowd(_cameraBrain.ActiveVirtualCamera);
        if (duck != _crowdDucked)
        {
            _crowdBlendStartVolume = _crowdVolume;
            _crowdDucked = duck;
        }

        float target = duck ? EducationRoomCrowdVolume : CrowdVolume;
        float weight = _cameraBrain.ActiveBlend?.BlendWeight ?? 1f;
        _crowdVolume = Mathf.Lerp(_crowdBlendStartVolume, target, weight);
        if (weight >= 1f) _crowdBlendStartVolume = target;
    }

    public void ApplyMuteStateImmediate(bool forceMuted)
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (sourceTransform == null) sourceTransform = transform;

        if (forceMuted)
        {
            SilenceAudioSource();
        }
        else
        {
            ApplyProximityAudio();
        }
    }

    private bool ShouldBeSilenced()
    {
        if (s_globalMuted) return true;
        if (BaseProfessors.IsAnyMinigameActive) return true;
        if (MusicChange.IsMinigameOrOverlayMusicActive) return true;
        if (AudioController.Instance != null &&
            (AudioController.Instance.isSFXMuted || AudioController.Instance.sfxVolume <= 0.001f))
        {
            return true;
        }
        return false;
    }

    private void SilenceAudioSource()
    {
        if (audioSource == null) return;
        audioSource.volume = 0f;
        audioSource.mute = true;
        if (audioSource.isPlaying)
        {
            audioSource.Pause();
            _wasPausedByMute = true;
        }
    }

    private void ResolveListener(bool force = false)
    {
        if (_hasCustomListener && listenerTransform != null) return;
        if (!force && listenerTransform != null && Time.unscaledTime < _nextListenerLookupTime) return;

        _nextListenerLookupTime = Time.unscaledTime + 1f;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            listenerTransform = playerObj.transform;
            return;
        }

        if (Camera.main != null)
        {
            listenerTransform = Camera.main.transform;
        }
    }

    private void ApplyProximityAudio()
    {
        if (audioSource == null) return;

        if (ShouldBeSilenced())
        {
            SilenceAudioSource();
            return;
        }

        if (listenerTransform == null)
        {
            ResolveListener(force: true);
            if (listenerTransform == null)
            {
                SilenceAudioSource();
                return;
            }
        }
        else if (!_hasCustomListener)
        {
            ResolveListener(force: false);
        }

        Vector2 listenerPos = new Vector2(listenerTransform.position.x, listenerTransform.position.y);
        Vector2 sourcePos = new Vector2(sourceTransform.position.x, sourceTransform.position.y);
        float distance = Vector2.Distance(listenerPos, sourcePos);

        float targetVolume;
        if (distance > maxDistance)
        {
            targetVolume = minVolume;
        }
        else if (distance < minDistance)
        {
            targetVolume = 1.0f;
        }
        else
        {
            float range = Mathf.Max(0.001f, maxDistance - minDistance);
            float t = 1.0f - (distance - minDistance) / range;
            t = Mathf.Clamp01(t);
            t = t * t;
            targetVolume = Mathf.Lerp(minVolume, 1.0f, t);
        }

        float sfxScale = (AudioController.Instance != null)
            ? AudioController.Instance.GetEffectiveSFXVolume()
            : 1f;
        if (isCrowdAmbience) sfxScale *= _crowdVolume;

        // Apply attenuated volume and stereo pan BEFORE unmuting/unpausing to prevent 1-frame audio spikes
        audioSource.volume = Mathf.Clamp01(targetVolume * sfxScale);

        if (panWidth > 0.001f)
        {
            float xDistance = sourcePos.x - listenerPos.x;
            audioSource.panStereo = Mathf.Clamp(xDistance / panWidth, -1.0f, 1.0f);
        }
        else
        {
            audioSource.panStereo = 0f;
        }

        audioSource.mute = false;
        if (_wasPausedByMute)
        {
            audioSource.UnPause();
            _wasPausedByMute = false;
        }
    }

    void OnDrawGizmos()
    {
        Vector3 center = transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, minDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, maxDistance);
    }
}
