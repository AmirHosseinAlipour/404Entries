using UnityEngine;
using UnityEngine.Video;
using System;

public class VideoController : MonoBehaviour
{
    private const float DoubleTapInterval = 0.35f;

    private VideoPlayer videoPlayer;
    private Action onCompleteAction;
    private float lastTapTime = float.NegativeInfinity;
    private int playbackStartFrame;

    void Awake()
    {
        videoPlayer = GetComponent<VideoPlayer>();
    }

    public void PlayVideo(Action onComplete = null)
    {
        onCompleteAction = onComplete;
        lastTapTime = float.NegativeInfinity;
        playbackStartFrame = Time.frameCount;
        videoPlayer.loopPointReached -= OnVideoEnd;
        videoPlayer.loopPointReached += OnVideoEnd;
        videoPlayer.Play();
    }

    private void Update()
    {
        if (!videoPlayer.isPlaying || Time.frameCount == playbackStartFrame)
            return;

        bool pressed = Input.touchCount > 0
            ? Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began
            : Input.GetMouseButtonDown(0);
        if (!pressed)
            return;

        float tapTime = Time.unscaledTime;
        if (tapTime - lastTapTime <= DoubleTapInterval)
            CompletePlayback(stopVideo: true);
        else
            lastTapTime = tapTime;
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        CompletePlayback(stopVideo: false);
    }

    private void CompletePlayback(bool stopVideo)
    {
        videoPlayer.loopPointReached -= OnVideoEnd;
        var onComplete = onCompleteAction;
        onCompleteAction = null;
        if (stopVideo)
            videoPlayer.Stop();
        onComplete?.Invoke();
    }
}
