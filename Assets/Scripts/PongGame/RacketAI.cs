using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RacketAI : Racket
{
    public Transform ball_Transform;
    [SerializeField] private float deadZone = 0.18f;
    [SerializeField] private float maxAiSpeed = 10.5f;

    protected override void Movement()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;

        Transform targetTransform = ball_Transform != null ? ball_Transform : (ball != null ? ball.transform : null);
        if (targetTransform == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float centerY = transform.parent != null ? transform.parent.position.y : transform.position.y;
        bool ballApproaching = ball == null || (!ball.IsWaitingToServe && ball.ballRb != null && ball.ballRb.linearVelocity.x <= 0.05f);
        float targetY = ballApproaching ? targetTransform.position.y : centerY;
        float activeSpeed = ballApproaching ? Mathf.Min(moveSpeed > 0f ? moveSpeed : maxAiSpeed, maxAiSpeed) : Mathf.Min(maxAiSpeed * 0.5f, 5.5f);

        float diff = targetY - transform.position.y;
        if (Mathf.Abs(diff) > deadZone)
        {
            float dir = diff > 0f ? 1f : -1f;
            rb.linearVelocity = new Vector2(0f, dir * activeSpeed);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

}
