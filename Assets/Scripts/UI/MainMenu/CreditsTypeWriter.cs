using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using ArabicSupport;

[RequireComponent(typeof(Text))]
public class CreditsTypeWriter : MonoBehaviour
{
    [Header("Typewriter Settings")]
    public bool typeWriterEffect;
    public float typeCharTime = 0.035f;
    [TextArea] public string englishText;
    
    [Header("Alignment Settings")]
    public bool centerAlign;
    public bool middleAlign;
    
    public event Action OnTypingFinished;
    
    private Text _textUI;
    private string _fixedText;
    public int len;
    
    private StringBuilder _builder = new StringBuilder();
    private float _counter;
    private bool _canReset;
    private string _persianText;
    private bool _isEnglish;
    private bool _layoutPending;

    void Awake()
    {
        _textUI = GetComponent<Text>();
        FixAndPrepareText(_textUI.text);
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLanguage;
        RefreshLanguage(LocalizationManager.CurrentLanguage);
    }

    private void OnDisable() => LocalizationManager.OnLanguageChanged -= RefreshLanguage;

    public void SetText(string newRawFarsiText)
    {
        StopAllCoroutines();
        FixAndPrepareText(newRawFarsiText);
        RefreshLanguage(LocalizationManager.CurrentLanguage);
    }

    private void FixAndPrepareText(string rawText)
    {
        string[] lines = rawText.Split('\n');
        
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = ArabicFixer.Fix(lines[i], true, true);
        }
        
        _fixedText = string.Join("\n", lines);
        _persianText = _fixedText;
        
        _textUI.text = "";

        len = _fixedText.Length;
        
        _builder.Clear();
        _counter = 0;
    }

    private void RefreshLanguage(GameLanguage language)
    {
        if (_textUI == null) return;
        _isEnglish = language == GameLanguage.English && !string.IsNullOrEmpty(englishText);
        _fixedText = _isEnglish ? englishText : _persianText;
        len = _fixedText.Length;
        if (typeWriterEffect && isActiveAndEnabled && len > 0)
        {
            StartTyping();
        }
        else
        {
            _textUI.text = _fixedText;
            _layoutPending = true;
        }
    }

    private void LateUpdate()
    {
        if (!_layoutPending || _textUI.rectTransform.rect.width <= 0f) return;
        var scroll = GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.content == transform.parent)
        {
            Canvas.ForceUpdateCanvases();
            float height = _textUI.preferredHeight;
            if (height <= 0f) return;
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                height - _textUI.rectTransform.sizeDelta.y);
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
        _layoutPending = false;
    }


    public void StartTyping()
    {
        StopAllCoroutines();
        
        _builder.Clear();
        
        StartCoroutine(TypeTextCoroutine());
    }
    
    public void StopTyping()
    {
        StopAllCoroutines();
    }

    public void ResetText()
    {
        _canReset = true;
    }

    private IEnumerator TypeTextCoroutine()
    {
        if (string.IsNullOrEmpty(_fixedText))
            yield break;

        _counter = 0;
        
        if (middleAlign)
            _textUI.alignment = centerAlign ? TextAnchor.MiddleCenter : _isEnglish ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        else
            _textUI.alignment = centerAlign ? TextAnchor.UpperCenter : _isEnglish ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
        
        _textUI.text = "";

        string[] lines = _fixedText.Split('\n');

        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            string currentLine = lines[lineIndex];
            StringBuilder lineBuilder = new StringBuilder();

            for (int i = 0; i < currentLine.Length; i++)
            {
                yield return new WaitForSeconds(typeCharTime);
                
                if (_isEnglish)
                    lineBuilder.Append(currentLine[i]);
                else
                    lineBuilder.Insert(0, currentLine[currentLine.Length - 1 - i]);
                
                string typedSoFar = "";
                for (int j = 0; j < lineIndex; j++)
                    typedSoFar += lines[j] + "\n";

                typedSoFar += lineBuilder.ToString();

                _textUI.text = typedSoFar;
                
                if (_canReset)
                {
                    _textUI.text = "";
                    _canReset = false;
                    yield return new WaitForSeconds(typeCharTime * 2f);
                    StartCoroutine(TypeTextCoroutine());
                    yield break;
                }

                _counter++;
            }

            yield return new WaitForSeconds(typeCharTime * 2f);
        }
        
        if(OnTypingFinished != null)
            OnTypingFinished.Invoke();
    }
}
