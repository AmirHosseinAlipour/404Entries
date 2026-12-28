using System;
using UnityEngine;

public class OpenGame : MonoBehaviour
{
    [Header("FadeSetting")]
    public GameObject gameObjectsToShow; 
    public float fadeSpeed = 2f;
    private Renderer[] renderers; 
    [SerializeField] private bool isFadingIn = false;
    private bool isFadingOut = false;
    private MusicChange musicChange;

    private void Start()
    {
        musicChange = GetComponent<MusicChange>();
    }

    void Awake()
    {
        if (gameObjectsToShow != null)
        {
            renderers = gameObjectsToShow.GetComponentsInChildren<Renderer>();

            
            gameObjectsToShow.SetActive(false);
        }
    }
    void Update()
    {
        if (isFadingIn)
        {
            bool done = FadeTo(1f);
            if (done) isFadingIn = false;
        }
        else if (isFadingOut)
        {
            bool done = FadeTo(0f);
            if (done)
            {
                isFadingOut = false;
                gameObject.SetActive(false); 
            }
           
        }
    }
    public void OpeningGame()
    {
        if (gameObjectsToShow == null || gameObjectsToShow.activeSelf) return;

        gameObjectsToShow.SetActive(true);
        if (TryGetComponent(out SpaceInvadersManager game)) game.PlayStartupSound();
        if (musicChange == null) musicChange = GetComponent<MusicChange>();
        if (musicChange != null) musicChange.PlayThemeMusic();
        SetAlpha(0f);
        isFadingIn = true;
    }
    private bool FadeTo(float targetAlpha)
    {
        bool allDone = true;
        foreach (var rend in renderers)
        {
            Color c = rend.material.color;
            float alpha = Mathf.MoveTowards(c.a, targetAlpha, fadeSpeed * Time.deltaTime);
            if (!Mathf.Approximately(alpha, c.a))
                allDone = false;
            c.a = alpha;
            rend.material.color = c;
        }
        return allDone;
    }

    private void SetAlpha(float a)
    {
        foreach (var rend in renderers)
        {
            Color c = rend.material.color;
            c.a = a;
            rend.material.color = c;
        }
    }
  
}
