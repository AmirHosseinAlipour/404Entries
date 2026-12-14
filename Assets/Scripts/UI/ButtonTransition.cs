using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;

public class ButtonTransition : MonoBehaviour
{
    [Header("Buttons to Move")]
    public RectTransform[] buttons;

    [Header("Canvas Reference")]
    [Tooltip("Drag your main Canvas object here. We need its width.")]
    public RectTransform canvasRect; 

    [Header("Movement Settings")]
    [Tooltip("Movement distance as a multiplier of screen width (e.g., 1.0 = 100%)")]
    public float[] moveDistanceMultiplier;
    public float initialSpace;
    public float moveDuration = 0.5f;
    public float delayBetween = 0.2f;

    private float screenWidth;

    internal void InsertAfter(RectTransform existing, RectTransform added)
    {
        int index = Array.IndexOf(buttons, existing);
        if (index < 0 || index >= moveDistanceMultiplier.Length) return;

        var orderedButtons = new List<RectTransform>(buttons);
        var distances = new List<float>(moveDistanceMultiplier);
        orderedButtons.Insert(index + 1, added);
        distances.Insert(index + 1, moveDistanceMultiplier[index]);
        buttons = orderedButtons.ToArray();
        moveDistanceMultiplier = distances.ToArray();
    }

    private void Start()
    {
        if (canvasRect == null)
        {
            Debug.LogError("ButtonTransition: Canvas RectTransform is not assigned! Cannot calculate responsive movement.");
            return;
        }

        foreach (var b in buttons)
        {
            if (b.gameObject.activeSelf)
                b.anchoredPosition += new Vector2(initialSpace, 0f);
        }

        screenWidth = canvasRect.rect.width;

        StartCoroutine(MoveButtonsRightToLeft());
    }

    private IEnumerator MoveButtonsRightToLeft()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (!buttons[i].gameObject.activeSelf) continue;
            if (i < moveDistanceMultiplier.Length)
            {
                float pixelDistance = moveDistanceMultiplier[i] * screenWidth + initialSpace;
                StartCoroutine(MoveButton(buttons[i], pixelDistance, moveDuration));
            }
            else
            {
                Debug.LogWarning($"ButtonTransition: Not enough move distances defined for button {buttons[i].name}");
            }
            
            yield return new WaitForSeconds(delayBetween);
        }
    }

    private IEnumerator MoveButton(RectTransform button, float distanceInPixels, float duration)
    {
        float startX = button.anchoredPosition.x;
        float endX = startX - distanceInPixels;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float x = Mathf.Lerp(startX, endX, Mathf.SmoothStep(0f, 1f, t));
            button.anchoredPosition = new Vector2(x, button.anchoredPosition.y);
            yield return null;
        }

        button.anchoredPosition = new Vector2(endX, button.anchoredPosition.y);
    }
}