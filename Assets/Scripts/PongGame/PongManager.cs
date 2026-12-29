using System;
using Unity.Cinemachine;
using UnityEngine;

public class PongManager : MonoBehaviour
{
    [Header("Fade Settings")]
    public GameObject targetObject;
    public float fadeSpeed = 2f;
    public GameObject PongGameObject;
    public CinemachineCamera cam;
    public SpriteRenderer blackBackground;
    private MusicChange musicChange;

    private Renderer[] renderers;
    private bool isFadingIn = false;
    private bool isFadingOut = false;
    private float _baseOrthoSize = 4f;
    private bool _hasBaseOrthoSize = false;

    private GameObject _currentTaskButton;

    public void InitialSettings()
    {
        isFadingIn = false;
        isFadingOut = false;

        if (cam != null)
        {
            if (!_hasBaseOrthoSize)
            {
                _baseOrthoSize = cam.Lens.OrthographicSize > 0.1f ? cam.Lens.OrthographicSize : 4f;
                _hasBaseOrthoSize = true;
            }
            cam.Priority = 20;
        }

        if (targetObject != null && targetObject != PongGameObject)
        {
            targetObject.transform.localScale = Vector3.zero;
            targetObject.SetActive(false);
        }

        ScaleSpriteToCamera();
    }

    [Header("Professor")] 
    public AliAkbari prof;

    void Awake()
    {
        if (cam != null)
        {
            _baseOrthoSize = cam.Lens.OrthographicSize > 0.1f ? cam.Lens.OrthographicSize : 4f;
            _hasBaseOrthoSize = true;
        }

        if (targetObject != null)
        {
            // همه‌ی Rendererهای فرزند رو می‌گیریم (برای Mesh یا Sprite)
            renderers = targetObject.GetComponentsInChildren<Renderer>(true);
            targetObject.SetActive(false);
        }

        _currentTaskButton = GameObject.FindWithTag("CurrentTaskButton");
        musicChange = GetComponent<MusicChange>();
    }

    void Update()
    {
        if (isFadingIn)
        {
            bool done = FadeTo(1f);
            if (done)
                isFadingIn = false;
        }
        else if (isFadingOut)
        {
            bool done = FadeTo(0f);
            if (done)
            {
                isFadingOut = false;
                if (targetObject != null) targetObject.SetActive(false);
                if (PongGameObject != null) PongGameObject.SetActive(false);
                if (cam != null) cam.Priority = 0;
                if (blackBackground != null) blackBackground.sortingOrder = -10;
                if (prof != null)
                {
                    prof.CompleteMission();
                }
                else if (TaskManager.Instance != null)
                {
                    if (musicChange != null) musicChange.PlayMainMusic();
                    else MusicChange.RestoreMainMusicGlobal();
                    TaskManager.Instance.CompleteCurrentTask();
                    TaskUI.SetTopUIVisible(true);
                }
            }
        }
    }

    public void FadeInAndActivate()
    {
        if (targetObject != null)
        {
            if (renderers == null || renderers.Length == 0)
            {
                renderers = targetObject.GetComponentsInChildren<Renderer>(true);
            }
            isFadingOut = false;
            targetObject.SetActive(true);
            SetAlpha(0f);
            isFadingIn = true;
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void StopForDevelopmentSkip()
    {
        isFadingIn = false;
        isFadingOut = false;
        if (targetObject != null) targetObject.SetActive(false);
        if (cam != null) cam.Priority = 0;
        if (blackBackground != null) blackBackground.sortingOrder = -10;
    }
#endif

    public void FadeOutAndDeactivate()
    {
        isFadingIn = false;
        if (targetObject != null)
        {
            if (renderers == null || renderers.Length == 0)
            {
                renderers = targetObject.GetComponentsInChildren<Renderer>(true);
            }
            if (!targetObject.activeSelf)
            {
                targetObject.SetActive(true);
            }
            isFadingOut = true;
        }
        else
        {
            if (PongGameObject != null) PongGameObject.SetActive(false);
            if (cam != null) cam.Priority = 0;
            if (blackBackground != null) blackBackground.sortingOrder = -10;
            if (prof != null) prof.CompleteMission();
        }
    }

    private bool FadeTo(float targetAlpha)
    {
        if (renderers == null || renderers.Length == 0) return true;

        bool allDone = true;
        foreach (var rend in renderers)
        {
            if (rend == null) continue;
            if (rend is SpriteRenderer sr)
            {
                Color c = sr.color;
                float newAlpha = Mathf.MoveTowards(c.a, targetAlpha, fadeSpeed * Time.deltaTime);
                if (!Mathf.Approximately(newAlpha, targetAlpha))
                    allDone = false;
                c.a = newAlpha;
                sr.color = c;
            }
            else if (rend.material != null)
            {
                Color c = rend.material.color;
                float newAlpha = Mathf.MoveTowards(c.a, targetAlpha, fadeSpeed * Time.deltaTime);
                if (!Mathf.Approximately(newAlpha, targetAlpha))
                    allDone = false;
                c.a = newAlpha;
                rend.material.color = c;
            }
        }
        return allDone;
    }

    private void SetAlpha(float alpha)
    {
        if (renderers == null) return;
        foreach (var rend in renderers)
        {
            if (rend == null) continue;
            if (rend is SpriteRenderer sr)
            {
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
            else if (rend.material != null)
            {
                Color c = rend.material.color;
                c.a = alpha;
                rend.material.color = c;
            }
        }
    }
    private void ScaleSpriteToCamera()
    {
        if (cam == null) return;

        float aspect = (Camera.main != null && Camera.main.aspect > 0.01f)
            ? Camera.main.aspect
            : (Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f);

        // Keep horizontal Pong bounds completely visible on narrow/mobile screens
        float targetOrthoSize = Mathf.Max(_baseOrthoSize, 6.4f / Mathf.Max(aspect, 0.5f));
        var lens = cam.Lens;
        lens.OrthographicSize = targetOrthoSize;
        cam.Lens = lens;

        if (blackBackground == null || blackBackground.sprite == null) return;

        float cameraHeight = targetOrthoSize * 2f;
        float cameraWidth = cameraHeight * aspect;

        float spriteHeight = blackBackground.sprite.bounds.size.y;
        float spriteWidth = blackBackground.sprite.bounds.size.x;

        if (spriteHeight <= 0.001f || spriteWidth <= 0.001f) return;

        float scaleX = (cameraWidth / spriteWidth) * 1.08f;
        float scaleY = (cameraHeight / spriteHeight) * 1.08f;

        blackBackground.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        blackBackground.sortingOrder = 10;
    }
}