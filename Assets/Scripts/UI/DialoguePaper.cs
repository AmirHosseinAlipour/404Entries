using UnityEngine;
using UnityEngine.UI;

public sealed class DialoguePaper : ScriptableObject
{
    [SerializeField] private Sprite background;

    private static readonly Color Ink = new Color32(53, 41, 28, 255);
    private static DialoguePaper _paper;

    private static DialoguePaper Paper =>
        _paper != null ? _paper : _paper = Resources.Load<DialoguePaper>("UI/DialoguePaper");

    public static Sprite Background => Paper != null ? Paper.background : null;

    public static bool UsePaperInk(Text text)
    {
        Sprite sprite = Background;
        if (text == null || sprite == null) return false;

        for (Transform node = text.transform; node != null; node = node.parent)
        {
            if (!node.TryGetComponent(out Image image) || image.sprite == null || image.color.a == 0f)
                continue;

            if (image.sprite != sprite && image.sprite.name != "professor_prompt_panel" &&
                image.sprite.name != "professor_choice_normal") return false;
            text.color = Ink;
            if (text.TryGetComponent(out Shadow shadow)) shadow.enabled = false;
            return true;
        }

        return false;
    }
}
