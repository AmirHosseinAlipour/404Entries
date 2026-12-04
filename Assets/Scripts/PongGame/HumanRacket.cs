using UnityEngine;

public class HumanRacket : Racket
{
    [Header("WinOption")]
    public int targetScore = 10;
    public GameObject popUpObject; 
    public float scaleSpeed = 5f;  
    public float maxScale = 10f;
    private bool _hasWon = false;

    public override void ResetRacket()
    {
        base.ResetRacket();
        _hasWon = false;
        if (popUpObject != null)
        {
            popUpObject.transform.localScale = Vector3.zero;
            popUpObject.SetActive(false);
        }
    }

    protected override void Movement()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (_hasWon)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        float moveAxesValue = 0f;

        if (Input.GetKey("w") || Input.GetKey(KeyCode.UpArrow))
            moveAxesValue = 1f;
        else if (Input.GetKey("s") || Input.GetKey(KeyCode.DownArrow))
            moveAxesValue = -1f;

        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            if (UnityEngine.InputSystem.Keyboard.current.wKey.isPressed || UnityEngine.InputSystem.Keyboard.current.upArrowKey.isPressed)
                moveAxesValue = 1f;
            else if (UnityEngine.InputSystem.Keyboard.current.sKey.isPressed || UnityEngine.InputSystem.Keyboard.current.downArrowKey.isPressed)
                moveAxesValue = -1f;
        }

        // کنترل با تاچ برای موبایل
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            // نصف بالایی صفحه → بالا
            if (touch.position.y > Screen.height * 0.5f)
                moveAxesValue = 1f;
            // نصف پایینی صفحه → پایین
            else
                moveAxesValue = -1f;
        }
        else if (UnityEngine.InputSystem.Touchscreen.current != null &&
                 UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.isPressed)
        {
            Vector2 touchPos = UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue();
            moveAxesValue = touchPos.y > Screen.height * 0.5f ? 1f : -1f;
        }

        if (rb != null)
            rb.linearVelocity = new Vector2(0f, moveAxesValue * moveSpeed);
    }

    public override void GetScore()
    {
        if (_hasWon || (ball != null && ball.IsMatchEnded)) return;

        base.GetScore();
        CheckForBallSpriteChange();
        if (Score >= targetScore)
        {
            _hasWon = true;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (ball != null) ball.StopBall();

            if (popUpObject != null)
            {
                popUpObject.transform.localScale = Vector3.zero;
                popUpObject.SetActive(false);
            }

            if (fadeActivator != null)
            {
                fadeActivator.FadeOutAndDeactivate();
            }
            else
            {
                var prof = GetComponentInParent<AliAkbari>();
                if (prof != null) prof.CompleteMission();
            }
        }
    }
}