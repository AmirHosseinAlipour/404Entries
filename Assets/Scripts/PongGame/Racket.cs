using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class Racket : MonoBehaviour
{
    public Rigidbody2D rb;
    public float moveSpeed;
    public string AxesName;
    public int Score { get; private set; }
    public Text scoreText;
    public int[] scoreMilestones;
    public PongManager fadeActivator;
    private int currentSpriteIndex = 0;
    protected Ball ball;
    private Vector3 _initialLocalPosition;
    private bool _hasInitialPosition;

    protected virtual void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        _initialLocalPosition = transform.localPosition;
        _hasInitialPosition = true;
        ResolveBall();
    }

    protected virtual void OnEnable()
    {
        ResetRacket();
    }

    private void Start()
    {
        ResolveBall();
    }

    private void ResolveBall()
    {
        if (ball != null) return;
        if (transform.parent != null)
        {
            ball = transform.parent.GetComponentInChildren<Ball>(true);
        }
        if (ball == null)
        {
            GameObject ballObj = GameObject.Find("Ball");
            if (ballObj != null) ball = ballObj.GetComponent<Ball>();
        }
    }

    public virtual void ResetRacket()
    {
        Score = 0;
        currentSpriteIndex = 0;
        if (scoreText != null)
        {
            scoreText.text = "0";
        }
        if (_hasInitialPosition)
        {
            transform.localPosition = _initialLocalPosition;
        }
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    void FixedUpdate()
    {
        if (Time.timeScale == 0f || (ball != null && ball.IsMatchEnded))
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        Movement();

        #region AnotherMovementOption
        //if (Input.GetKey("w") || Input.GetKey(KeyCode.UpArrow))
        //{
        //    rb.transform.position += Vector3.up;
        //}

        //if (Input.GetKey("s") || Input.GetKey(KeyCode.DownArrow))
        //{
        //    rb.transform.position += Vector3.down;
        //}
        #endregion

    }

    protected abstract void Movement();

    public virtual void GetScore(){
        Score++;
        if (scoreText != null)
        {
            scoreText.text = Score.ToString();
        }
        
    }
    public void CheckForBallSpriteChange()
    {
        ResolveBall();
        if (ball != null && scoreMilestones != null &&
            currentSpriteIndex < scoreMilestones.Length &&
            Score >= scoreMilestones[currentSpriteIndex])
        {
            ball.ChangeSprite(currentSpriteIndex);
            currentSpriteIndex++;
        }
    }
    


}
