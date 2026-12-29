using System.Collections;
using UnityEngine;

public class AsgharManager : MonoBehaviour
{
    public TeacherController teacher;
    public PlayerController player;
    public GameObject fadePanel; 
    public float fadeDuration = 1f;
    public GameObject RespawnPoint;
    private CanvasGroup canvasGroup;

    public bool _win = false;
    private bool _isRestarting = false;
    private bool _hasDocument;
    private ExitDoor _exitDoor;

    internal void RegisterExit(ExitDoor exitDoor) => _exitDoor = exitDoor;

    private bool CanAct => teacher != null && teacher.isMinigameActive && !_win && !_isRestarting;

    private void Awake()
    {
        if (fadePanel != null)
        {
            canvasGroup = fadePanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = fadePanel.AddComponent<CanvasGroup>();
        }
        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.GetComponent<PlayerController>();
        if (teacher == null) teacher = FindFirstObjectByType<TeacherController>();
    }

    private void Update()
    {
        if (teacher == null) teacher = FindFirstObjectByType<TeacherController>();
        if (player == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) player = playerObj.GetComponent<PlayerController>();
        }

        if (CanAct) RestartIfCaught();
    }

    private bool RestartIfCaught()
    {
        if (player == null || !teacher.isFacingPlayer || !player.IsMoving()) return false;
        StartCoroutine(RestartGame());
        return true;
    }

    internal bool TryCollectDocument(GameObject checkpoint)
    {
        if (!CanAct || _hasDocument || RestartIfCaught()) return false;

        _hasDocument = true;
        if (checkpoint != null) RespawnPoint = checkpoint;
        if (_exitDoor != null) _exitDoor.OpenDoors();
        return true;
    }

    internal void TryExitWithDocument()
    {
        if (!CanAct || !_hasDocument || RestartIfCaught() || _exitDoor == null) return;
        _exitDoor.Finish();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void StopForDevelopmentSkip()
    {
        _win = true;
        _isRestarting = false;
        StopAllCoroutines();
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }
#endif

    public void WinGame()
    {
        _win = true;
        StartCoroutine(WinRoutine());
    }

    private IEnumerator RestartGame()
    {
        _isRestarting = true;
        if (player != null)
        {
            player.isUIActive = true;
        }

        yield return StartCoroutine(FadeIn(fadeDuration));

        if (player != null)
        {
            Vector3 respawnPos = (RespawnPoint != null) ? RespawnPoint.transform.position : transform.position;
            player.Respawn(respawnPos);
            
            // Turn teacher back to board so player has a clean chance when screen unfades
            if (teacher != null)
            {
                teacher.TurnToBoard();
            }
        }

        yield return StartCoroutine(FadeOut(fadeDuration));

        if (player != null)
        {
            player.isUIActive = false;
        }

        _isRestarting = false;
    }

    private IEnumerator WinRoutine()
    {
        if (fadePanel != null) fadePanel.SetActive(true);
        if (teacher != null) teacher.isFacingPlayer = false; 
        yield return new WaitForSeconds(fadeDuration);
        Debug.Log("You escaped the class!");
    }

    public IEnumerator FadeIn(float duration)
    {
        if (canvasGroup == null) yield break;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, time / duration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    public IEnumerator FadeOut(float duration)
    {
        if (canvasGroup == null) yield break;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, time / duration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }
}
