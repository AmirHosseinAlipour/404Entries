using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    
    [Header("Task Triggers")]
    public List<GameObject> taskTriggers;

    private int currentTaskIndex;

    [Header("Testing & Controls")]
    public bool forceShowJoystick = true;

    [Header("Language")]
    public GameLanguage gameLanguage = GameLanguage.Persian;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        if (forceShowJoystick)
        {
            PlatformHelper.SetForceShowJoystick(true);
        }

        gameLanguage = LocalizationManager.CurrentLanguage;

        DeactiveTriggerTaskTriggers();
        
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnCurrentIndexChange += ChangeCurrentIndex;
        }
        
        ChangeCurrentIndex();
    }

    private void OnDestroy()
    {
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnCurrentIndexChange -= ChangeCurrentIndex;
        }
    }

    private void Update()
    {
        if (LocalizationManager.CurrentLanguage != gameLanguage)
        {
            gameLanguage = LocalizationManager.CurrentLanguage;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            PlatformHelper.SetForceShowJoystick(forceShowJoystick);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (currentTaskIndex >= 0 && currentTaskIndex % 2 == 0 && currentTaskIndex < 16)
            {
                if (TaskManager.Instance != null)
                {
                    TaskManager.Instance.CompleteArrivalTask(currentTaskIndex);
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            RefreshTaskTriggers();
    }

    internal void RefreshTaskTriggers()
    {
        DeactiveTriggerTaskTriggers();
        if (taskTriggers == null || currentTaskIndex < 0 || currentTaskIndex >= taskTriggers.Count ||
            taskTriggers[currentTaskIndex] == null) return;

        var trigger = taskTriggers[currentTaskIndex];
        if (trigger.TryGetComponent<Collider2D>(out var collider)) collider.isTrigger = true;
        if (trigger.TryGetComponent<Target>(out var target)) target.EnableTarget();
    }

    private void DeactiveTriggerTaskTriggers()
    {
        if (taskTriggers == null) return;
        for (int i = 0; i < taskTriggers.Count; i++)
        {
            if (taskTriggers[i] != null)
            {
                Collider2D col = taskTriggers[i].GetComponent<Collider2D>();
                if (col != null)
                {
                    // The class has separate entrance and exit colliders once the arrival task is done.
                    var teacher = col.GetComponentInParent<TeacherController>();
                    col.isTrigger = teacher != null && i == teacher.TaskOrderNumber &&
                                    TaskManager.Instance != null && TaskManager.Instance.IsTaskCompleted(i - 1);
                }
                Target target = taskTriggers[i].GetComponent<Target>();
                if (target != null) target.DisableTarget();
            }
        }
    }

    public void ChangeCurrentIndex()
    {
        if (TaskManager.Instance != null)
        {
            currentTaskIndex = TaskManager.Instance.GetCurrentTaskIndex();
        }
    }

    public int getCurrentTaskIndex()
    {
        return currentTaskIndex / 2;
    }
}
