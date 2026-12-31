using System;
using System.Collections.Generic;
using ArabicSupport;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Displays a themed, localized parchment nameplate above special Easter Egg characters.
/// Automatically attaches to matching characters on scene load without modifying scene YAML.
/// </summary>
public class SpecialCharacterNameTag : MonoBehaviour
{
    private const float WorldScale = 0.0045f;
    private const float HeadGap = 0.14f;
    private const float PillHeight = 68f;
    private const float HorizontalPadding = 56f;
    private const float MinPillWidth = 180f;
    private const float MaxPillWidth = 700f;
    private const int NameFontSize = 36;

    // Warm parchment palette matching prompt_e_key, professor_prompt_panel, and DialoguePaper.
    private static readonly Color32 FillTopColor = new Color32(251, 242, 223, 248);
    private static readonly Color32 FillBottomColor = new Color32(236, 219, 182, 248);
    private static readonly Color32 OuterBorderColor = new Color32(109, 81, 54, 255);
    private static readonly Color32 InnerTrimColor = new Color32(185, 145, 74, 220);
    private static readonly Color32 ShadowColor = new Color32(42, 28, 16, 95);
    private static readonly Color32 InkColor = new Color32(53, 41, 28, 255);

    private static readonly Dictionary<string, (string persian, string english)> CharacterNames =
        new Dictionary<string, (string persian, string english)>(StringComparer.OrdinalIgnoreCase)
        {
            { "mohammad", ("محمد فرهادی", "Mohammad Farhadi") },
            { "amir", ("امیرحسین علی پور", "Amirhossein Alipour") },
            { "mehdi", ("مهدی افشاری", "Mehdi Afshari") },
            { "sina", ("سینا رحیمی", "Sina Rahimi") },
            { "bamdad", ("بامداد رشیدی", "Bamdad Rashidi") },
            { "mahan", ("ماهان مهدیان", "Mahan Mahdian") }
        };

    private static bool _hookedSceneLoaded;
    private static Sprite _sharedPillSprite;
    private static Texture2D _sharedPillTexture;
    private static Font _cachedFont;

    [Header("Character Name")]
    [SerializeField] private string persianName;
    [SerializeField] private string englishName;

    private SpriteRenderer _npcSr;
    private enterdialouge _enterDialogue;
    private GameObject _canvasObj;
    private Canvas _canvas;
    private RectTransform _canvasRect;
    private RectTransform _shadowRect;
    private RectTransform _pillRect;
    private Text _nameText;
    private bool _built;

    public bool IsVisible => _built && _canvasObj != null && _canvasObj.activeInHierarchy;

    public float TopWorldY
    {
        get
        {
            float baseTop = _npcSr != null ? _npcSr.bounds.max.y : transform.position.y + 0.9f;
            return baseTop + HeadGap + (PillHeight * WorldScale);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        if (_hookedSceneLoaded)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _hookedSceneLoaded = false;
        }
        _sharedPillSprite = null;
        _sharedPillTexture = null;
        _cachedFont = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeAutoAttach()
    {
        if (!_hookedSceneLoaded)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _hookedSceneLoaded = true;
        }

        AttachToSceneCharacters();
    }

    private static void OnSceneLoaded(Scene _, LoadSceneMode __)
    {
        AttachToSceneCharacters();
    }

    private static void AttachToSceneCharacters()
    {
        enterdialouge[] npcs = FindObjectsByType<enterdialouge>(FindObjectsInactive.Include);
        for (int i = 0; i < npcs.Length; i++)
        {
            enterdialouge npc = npcs[i];
            if (npc == null) continue;

            string trimmedName = npc.gameObject.name.Trim();
            if (!CharacterNames.TryGetValue(trimmedName, out var names))
                continue;

            SpecialCharacterNameTag tag = npc.GetComponent<SpecialCharacterNameTag>();
            if (tag == null)
            {
                tag = npc.gameObject.AddComponent<SpecialCharacterNameTag>();
            }
            tag.Configure(names.persian, names.english);
        }
    }

    public void Configure(string faName, string enName)
    {
        persianName = faName;
        englishName = enName;

        ResolveReferences();
        EnsureNameplateBuilt();
        RefreshDisplay(LocalizationManager.CurrentLanguage);
        UpdateTransform();
    }

    private void Awake()
    {
        ResolveReferences();
        if (string.IsNullOrEmpty(persianName) && CharacterNames.TryGetValue(gameObject.name.Trim(), out var names))
        {
            persianName = names.persian;
            englishName = names.english;
        }
    }

    private void Start()
    {
        if (string.IsNullOrEmpty(persianName) && string.IsNullOrEmpty(englishName))
            return;

        EnsureNameplateBuilt();
        RefreshDisplay(LocalizationManager.CurrentLanguage);
        UpdateTransform();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshDisplay;
        LocalizationManager.OnLanguageChanged += RefreshDisplay;
        if (_built)
        {
            RefreshDisplay(LocalizationManager.CurrentLanguage);
        }
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshDisplay;
    }

    private void LateUpdate()
    {
        if (!_built || _canvasObj == null) return;
        UpdateTransform();
    }

    private void ResolveReferences()
    {
        if (_enterDialogue == null)
            _enterDialogue = GetComponent<enterdialouge>();

        if (_npcSr == null)
            _npcSr = GetComponent<SpriteRenderer>();
        if (_npcSr == null)
            _npcSr = GetComponentInChildren<SpriteRenderer>();
    }

    private void EnsureNameplateBuilt()
    {
        if (_built) return;

        Transform existing = transform.Find("Overhead_NameTag");
        if (existing != null)
        {
            _canvasObj = existing.gameObject;
            _canvas = _canvasObj.GetComponent<Canvas>();
            _canvasRect = _canvasObj.GetComponent<RectTransform>();
            _nameText = _canvasObj.GetComponentInChildren<Text>(true);
            _built = _canvas != null && _nameText != null;
            if (_built) return;
        }

        _canvasObj = new GameObject("Overhead_NameTag", typeof(RectTransform), typeof(Canvas));
        _canvasObj.layer = gameObject.layer;
        _canvasObj.transform.SetParent(transform, false);

        _canvasRect = _canvasObj.GetComponent<RectTransform>();
        _canvasRect.pivot = new Vector2(0.5f, 0.5f);
        _canvasRect.sizeDelta = new Vector2(MinPillWidth + 20f, PillHeight + 20f);

        _canvas = _canvasObj.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.overrideSorting = true;
        _canvas.sortingLayerID = _npcSr != null ? _npcSr.sortingLayerID : 0;
        _canvas.sortingOrder = (_npcSr != null ? _npcSr.sortingOrder : 10) + 8;

        Sprite pillSprite = GetOrCreatePillSprite();

        // Subtle warm drop shadow behind the pill
        GameObject shadowObj = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
        shadowObj.layer = gameObject.layer;
        _shadowRect = shadowObj.GetComponent<RectTransform>();
        _shadowRect.SetParent(_canvasRect, false);
        _shadowRect.anchorMin = new Vector2(0.5f, 0.5f);
        _shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
        _shadowRect.pivot = new Vector2(0.5f, 0.5f);
        _shadowRect.anchoredPosition = new Vector2(0f, -4f);
        _shadowRect.sizeDelta = new Vector2(MinPillWidth, PillHeight);

        Image shadowImg = shadowObj.GetComponent<Image>();
        shadowImg.sprite = pillSprite;
        shadowImg.type = Image.Type.Sliced;
        shadowImg.color = ShadowColor;
        shadowImg.raycastTarget = false;

        // Main parchment pill background
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.layer = gameObject.layer;
        _pillRect = bgObj.GetComponent<RectTransform>();
        _pillRect.SetParent(_canvasRect, false);
        _pillRect.anchorMin = new Vector2(0.5f, 0.5f);
        _pillRect.anchorMax = new Vector2(0.5f, 0.5f);
        _pillRect.pivot = new Vector2(0.5f, 0.5f);
        _pillRect.anchoredPosition = Vector2.zero;
        _pillRect.sizeDelta = new Vector2(MinPillWidth, PillHeight);

        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.sprite = pillSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;

        // Crisp centered name text
        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textObj.layer = gameObject.layer;
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.SetParent(_pillRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 4f);
        textRect.offsetMax = new Vector2(-18f, -2f);

        _nameText = textObj.GetComponent<Text>();
        _nameText.font = ResolveFont();
        _nameText.fontSize = NameFontSize;
        _nameText.fontStyle = FontStyle.Normal;
        _nameText.color = InkColor;
        _nameText.alignment = TextAnchor.MiddleCenter;
        _nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
        _nameText.verticalOverflow = VerticalWrapMode.Overflow;
        _nameText.supportRichText = false;
        _nameText.raycastTarget = false;

        _built = true;
    }

    private void RefreshDisplay(GameLanguage language)
    {
        if (!_built || _nameText == null) return;

        bool isEnglish = language == GameLanguage.English;
        string displayText;

        if (isEnglish)
        {
            if (!string.IsNullOrEmpty(englishName))
                displayText = englishName;
            else
                displayText = LocalizationManager.Translate(persianName);
        }
        else
        {
            displayText = ArabicFixer.Fix(persianName ?? string.Empty, true, true);
        }

        _nameText.text = displayText;

        // Measure preferred width cleanly so the pill hugs both Persian and English names tightly.
        TextGenerationSettings settings = _nameText.GetGenerationSettings(new Vector2(MaxPillWidth, PillHeight));
        settings.scaleFactor = 1f;
        settings.fontSize = NameFontSize;
        float preferredWidth = _nameText.cachedTextGeneratorForLayout.GetPreferredWidth(displayText, settings);
        float pillWidth = Mathf.Clamp(preferredWidth + HorizontalPadding, MinPillWidth, MaxPillWidth);

        if (_pillRect != null)
            _pillRect.sizeDelta = new Vector2(pillWidth, PillHeight);
        if (_shadowRect != null)
            _shadowRect.sizeDelta = new Vector2(pillWidth, PillHeight);
        if (_canvasRect != null)
            _canvasRect.sizeDelta = new Vector2(pillWidth + 20f, PillHeight + 20f);
    }

    private void UpdateTransform()
    {
        if (_canvasObj == null) return;

        if (_npcSr != null && _canvas != null)
        {
            _canvas.sortingLayerID = _npcSr.sortingLayerID;
            _canvas.sortingOrder = _npcSr.sortingOrder + 8;
        }

        // Compensate for parent scale (and horizontal flips) so the nameplate stays upright and crisp.
        Vector3 parentLossy = transform.lossyScale;
        float invX = Mathf.Abs(parentLossy.x) > 0.0001f ? WorldScale / parentLossy.x : WorldScale;
        float invY = Mathf.Abs(parentLossy.y) > 0.0001f ? WorldScale / parentLossy.y : WorldScale;
        _canvasObj.transform.localScale = new Vector3(invX, invY, 1f);
        _canvasObj.transform.rotation = Quaternion.identity;

        float centerX = _npcSr != null ? _npcSr.bounds.center.x : transform.position.x;
        float baseTopY = _npcSr != null ? _npcSr.bounds.max.y : transform.position.y + 0.9f;
        float centerY = baseTopY + HeadGap + (PillHeight * 0.5f * WorldScale);
        _canvasObj.transform.position = new Vector3(centerX, centerY, transform.position.z);
    }

    private Font ResolveFont()
    {
        if (_cachedFont != null) return _cachedFont;

        if (_enterDialogue != null && _enterDialogue.dialouge != null)
        {
            Text dlgText = _enterDialogue.dialouge.GetComponentInChildren<Text>(true);
            if (dlgText != null && dlgText.font != null)
            {
                _cachedFont = dlgText.font;
                return _cachedFont;
            }
        }

        Text[] allTexts = FindObjectsByType<Text>(FindObjectsInactive.Include);
        for (int i = 0; i < allTexts.Length; i++)
        {
            Font f = allTexts[i] != null ? allTexts[i].font : null;
            if (f != null && f.name.IndexOf("Vazirmatn", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _cachedFont = f;
                return _cachedFont;
            }
        }

        _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _cachedFont;
    }

    private static Sprite GetOrCreatePillSprite()
    {
        if (_sharedPillSprite != null) return _sharedPillSprite;

        const int size = 96;
        const float cornerRadius = 24f;
        const float outerBorderWidth = 4.5f;
        const float innerTrimWidth = 2.5f;

        _sharedPillTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[size * size];
        float halfSize = size * 0.5f;
        float boxExtent = halfSize - 1.5f;

        for (int y = 0; y < size; y++)
        {
            float v = y / (float)(size - 1);
            Color fill = Color.Lerp(FillBottomColor, FillTopColor, v);
            float py = (y + 0.5f) - halfSize;

            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - halfSize;
                float sdf = RoundedRectSdf(px, py, boxExtent, boxExtent, cornerRadius);

                float alpha = Mathf.Clamp01(0.5f - sdf);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                Color pixel = fill;
                if (sdf > -outerBorderWidth)
                {
                    float t = Mathf.Clamp01(sdf + outerBorderWidth);
                    pixel = Color.Lerp(fill, OuterBorderColor, t);
                }
                else if (sdf > -(outerBorderWidth + innerTrimWidth))
                {
                    float t = Mathf.Clamp01(sdf + outerBorderWidth + innerTrimWidth);
                    pixel = Color.Lerp(fill, InnerTrimColor, t);
                }

                pixel.a *= alpha;
                pixels[y * size + x] = pixel;
            }
        }

        _sharedPillTexture.SetPixels(pixels);
        _sharedPillTexture.Apply();

        _sharedPillSprite = Sprite.Create(
            _sharedPillTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(30f, 30f, 30f, 30f));
        _sharedPillSprite.hideFlags = HideFlags.HideAndDontSave;

        return _sharedPillSprite;
    }

    private static float RoundedRectSdf(float px, float py, float halfWidth, float halfHeight, float radius)
    {
        float qx = Mathf.Abs(px) - (halfWidth - radius);
        float qy = Mathf.Abs(py) - (halfHeight - radius);
        float ox = Mathf.Max(qx, 0f);
        float oy = Mathf.Max(qy, 0f);
        float outside = Mathf.Sqrt(ox * ox + oy * oy);
        float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
        return outside + inside - radius;
    }
}
