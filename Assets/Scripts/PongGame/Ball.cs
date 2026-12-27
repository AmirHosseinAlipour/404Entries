using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Ball : MonoBehaviour
{
    public Racket LeftRacket, RightRacket;
    public Rigidbody2D ballRb;
    public float moveSpeed;
    public SpriteRenderer spriteRenderer;
    public Sprite[] ballSprites;

    public bool IsMatchEnded { get; private set; }
    public bool IsWaitingToServe { get; private set; }

    private Vector3 _initialLocalPosition;
    private Sprite _initialSprite;
    private AudioSource _audioSource;
    private Coroutine _serveCoroutine;
    private bool _isInitialized;

    void Awake()
    {
        if (ballRb == null) ballRb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        _audioSource = GetComponent<AudioSource>();
        _initialLocalPosition = transform.localPosition;
        if (spriteRenderer != null) _initialSprite = spriteRenderer.sprite;
        _isInitialized = true;
    }

    void OnEnable()
    {
        if (!_isInitialized) Awake();
        IsMatchEnded = false;
        if (spriteRenderer != null && _initialSprite != null)
        {
            spriteRenderer.sprite = _initialSprite;
        }
        ResetAndServe(1, 0.25f);
    }

    void OnDisable()
    {
        if (_serveCoroutine != null)
        {
            StopCoroutine(_serveCoroutine);
            _serveCoroutine = null;
        }
        if (_audioSource != null)
        {
            _audioSource.Stop();
        }
        IsWaitingToServe = false;
    }

    void Start()
    {
        // Kickoff is handled in OnEnable so replays initialize cleanly.
    }

    void FixedUpdate()
    {
        if (IsMatchEnded || IsWaitingToServe || Time.timeScale == 0f || ballRb == null)
        {
            return;
        }

        Vector2 vel = ballRb.linearVelocity;
        if (vel.sqrMagnitude < 0.01f) return;

        float minHoriz = moveSpeed * 0.45f;
        if (Mathf.Abs(vel.x) < minHoriz)
        {
            float signX = vel.x >= 0f ? 1f : -1f;
            vel.x = signX * minHoriz;
        }

        ballRb.linearVelocity = vel.normalized * moveSpeed;
    }

    public void StopBall()
    {
        IsMatchEnded = true;
        IsWaitingToServe = false;
        if (_serveCoroutine != null)
        {
            StopCoroutine(_serveCoroutine);
            _serveCoroutine = null;
        }
        if (ballRb != null)
        {
            ballRb.linearVelocity = Vector2.zero;
            ballRb.angularVelocity = 0f;
        }
        if (_audioSource != null)
        {
            _audioSource.Stop();
        }
    }

    public void ResetAndServe(int xDirection, float delaySeconds = 0.45f)
    {
        if (_serveCoroutine != null)
        {
            StopCoroutine(_serveCoroutine);
        }
        transform.localPosition = _initialLocalPosition;
        if (ballRb != null)
        {
            ballRb.linearVelocity = Vector2.zero;
            ballRb.angularVelocity = 0f;
        }
        if (gameObject.activeInHierarchy)
        {
            _serveCoroutine = StartCoroutine(ServeAfterDelay(xDirection, delaySeconds));
        }
    }

    private IEnumerator ServeAfterDelay(int xDirection, float delaySeconds)
    {
        IsWaitingToServe = true;
        if (delaySeconds > 0f)
        {
            yield return new WaitForSeconds(delaySeconds);
        }
        IsWaitingToServe = false;
        _serveCoroutine = null;

        if (IsMatchEnded || ballRb == null) yield break;

        float randomY = Random.Range(-0.55f, 0.55f);
        if (Mathf.Abs(randomY) < 0.15f)
        {
            randomY = randomY >= 0f ? 0.25f : -0.25f;
        }
        ballRb.linearVelocity = new Vector2(xDirection, randomY).normalized * moveSpeed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_audioSource != null && _audioSource.clip != null && BaseProfessors.IsAnyMinigameActive &&
            Time.timeScale > 0f && !IsMatchEnded && !IsWaitingToServe)
        {
            float sfxScale = (AudioController.Instance != null)
                ? AudioController.Instance.GetEffectiveSFXVolume()
                : 1f;
            if (sfxScale > 0.001f && (AudioController.Instance == null || !AudioController.Instance.isSFXMuted))
            {
                _audioSource.mute = false;
                _audioSource.volume = sfxScale;
                _audioSource.Play();
            }
        }

        if (IsMatchEnded || IsWaitingToServe)
        {
            return;
        }

        TagMenager tagMenager = collision.gameObject.GetComponent<TagMenager>();
        if (tagMenager == null)
        {
            return;
        }

        Tag tag = tagMenager.wallTag;

        if (tag.Equals(Tag.leftWall))
        {
            if (RightRacket != null) RightRacket.GetScore();
            if (!IsMatchEnded) ResetAndServe(1);
        }
        else if (tag.Equals(Tag.rightWall))
        {
            if (LeftRacket != null) LeftRacket.GetScore();
            if (!IsMatchEnded) ResetAndServe(-1);
        }
        else if (tag.Equals(Tag.leftRacket))
        {
            wayBall(collision, 1);
        }
        else if (tag.Equals(Tag.rightRacket))
        {
            wayBall(collision, -1);
        }
    }

    private void wayBall(Collision2D collision, int x)
    {
        if (ballRb == null || collision == null || collision.collider == null) return;
        float a = transform.position.y - collision.gameObject.transform.position.y;
        float b = Mathf.Max(0.1f, collision.collider.bounds.size.y);
        float y = Mathf.Clamp((a / b) * 1.4f, -0.8f, 0.8f);
        ballRb.linearVelocity = new Vector2(x, y).normalized * moveSpeed;
    }
    public void ChangeSprite(int index)
    {
        if (spriteRenderer == null) return;
        if (ballSprites != null && index >= 0 && index < ballSprites.Length)
        {
            spriteRenderer.sprite = ballSprites[index];
        }
        else
        {
            Debug.LogWarning("Ball sprite index out of range!");
        }
    }
}
