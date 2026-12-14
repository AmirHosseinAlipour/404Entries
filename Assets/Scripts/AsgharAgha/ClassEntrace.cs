using System;
using UnityEngine;

public class ClassEntrance : MonoBehaviour
{
    public AsgharManager gameManager;
    public TeacherController teacher;
    private MusicChange musicChange;
    
    private GameObject _player;
    private bool started = false;

    private void Start()
    {
        _player = GameObject.FindWithTag("Player");
        musicChange = GetComponent<MusicChange>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !started)
        {
            started = true;
            Debug.Log("🎬 Class started!");
            if (AsgharRoomCamera.Instance != null)
            {
                AsgharRoomCamera.Instance.EnterRoom();
            }
            if (musicChange == null) musicChange = GetComponent<MusicChange>();
            if (teacher != null) teacher.StartLooking();
            if (musicChange != null)
            {
                musicChange.PlayThemeMusic();
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        gameObject.GetComponent<Collider2D>().isTrigger = false;
    }
}