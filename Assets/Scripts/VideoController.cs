using UnityEngine;
using UnityEngine.Video;
using System;

public class VideoController : MonoBehaviour
{
    private const float SkipPromptDuration = 3f;

    [SerializeField] private GameObject skipPrompt;

    private VideoPlayer videoPlayer;
    private Action onCompleteAction;
    private float skipPromptUntil;
    private int playbackStartFrame;

    void Awake()
    {
        videoPlayer = GetComponent<VideoPlayer>();
    }

    public void PlayVideo(Action onComplete = null)
    {
        onCompleteAction = onComplete;
        HideSkipPrompt();
        playbackStartFrame = Time.frameCount;
        videoPlayer.loopPointReached -= OnVideoEnd;
        videoPlayer.loopPointReached += OnVideoEnd;
        videoPlayer.Play();
    }

    private void Update()
    {
        if (!videoPlayer.isPlaying || Time.frameCount == playbackStartFrame)
            return;

        float now = Time.unscaledTime;
        if (skipPromptUntil > 0f && now >= skipPromptUntil)
            HideSkipPrompt();

        bool pressed = Input.touchCount > 0
            ? Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began
            : Input.GetMouseButtonDown(0);
        if (!pressed)
            return;

        if (skipPromptUntil > 0f)
        {
            CompletePlayback(stopVideo: true);
            return;
        }

        skipPromptUntil = now + SkipPromptDuration;
        if (skipPrompt != null)
            skipPrompt.SetActive(true);
    }

    private void HideSkipPrompt()
    {
        skipPromptUntil = 0f;
        if (skipPrompt != null)
            skipPrompt.SetActive(false);
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        CompletePlayback(stopVideo: false);
    }

    private void CompletePlayback(bool stopVideo)
    {
        videoPlayer.loopPointReached -= OnVideoEnd;
        HideSkipPrompt();
        var onComplete = onCompleteAction;
        onCompleteAction = null;
        if (stopVideo)
            videoPlayer.Stop();
        onComplete?.Invoke();
    }
}
