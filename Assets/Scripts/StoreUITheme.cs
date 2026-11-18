using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared colours and small factory helpers for the storefront panels.
/// Keeping the look here means the account, cart and checkout screens all
/// match the existing product detail panel.
/// </summary>
public static class StoreUITheme
{
    public static readonly Color Accent = new Color(1f, 0.78f, 0.35f, 1f);
    public static readonly Color AccentSoft = new Color(1f, 0.88f, 0.66f, 1f);
    public static readonly Color AccentInk = new Color(0.10f, 0.075f, 0.035f, 1f);
    public static readonly Color TextPrimary = new Color(0.99f, 0.98f, 0.96f, 1f);
    public static readonly Color TextMuted = new Color(1f, 1f, 1f, 0.80f);
    public static readonly Color TextFaint = new Color(1f, 1f, 1f, 0.64f);
    public static readonly Color Danger = new Color(1f, 0.55f, 0.48f, 1f);
    public static readonly Color Success = new Color(0.64f, 0.97f, 0.74f, 1f);
    public static readonly Color Panel = new Color(0.035f, 0.032f, 0.036f, 0.995f);
    public static readonly Color Field = new Color(1f, 1f, 1f, 0.10f);
    public static readonly Color Row = new Color(1f, 1f, 1f, 0.075f);

    /// <summary>
    /// Makes small design-time font sizes readable on phones and TVs. The
    /// layouts are authored for a 1280x720 canvas, so the tiniest labels get
    /// the biggest proportional lift.
    /// </summary>
    public static int ReadableSize(int designSize)
    {
        if (designSize <= 10) return designSize + 4;
        if (designSize <= 12) return designSize + 3;
        if (designSize <= 16) return designSize + 2;
        if (designSize <= 20) return designSize + 3;
        if (designSize <= 28) return designSize + 3;
        if (designSize <= 34) return designSize + 2;
        return designSize + 4;
    }

    public enum ButtonStyle
    {
        Accent,
        Ghost,
        Link
    }

    public static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Center(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }

    public static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static Text MakeText(Transform parent, string name, string content, int size, Color color,
        TextAnchor anchor, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        var text = go.AddComponent<Text>();
        text.font = VirtualStoreHUD.UIFont;
        text.text = content;
        text.fontSize = ReadableSize(size);
        text.color = color;
        text.alignment = anchor;
        text.fontStyle = style;
        text.lineSpacing = 1.1f;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    public static Image MakeImage(Transform parent, string name, Color color, Sprite sprite = null, bool raycast = false)
    {
        var rect = MakeRect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite != null ? sprite : VirtualStoreHUD.RoundedSprite;
        if (image.sprite != null && image.sprite.border.sqrMagnitude > 0f)
            image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static Button MakeButton(Transform parent, string name, string label, int fontSize,
        ButtonStyle style, out Text labelText)
    {
        var rect = MakeRect(name, parent);
        var background = rect.gameObject.AddComponent<Image>();
        background.sprite = VirtualStoreHUD.RoundedSprite;
        background.type = Image.Type.Sliced;

        Color textColor;
        Color normal;

        switch (style)
        {
            case ButtonStyle.Accent:
                background.color = Accent;
                textColor = AccentInk;
                normal = Color.white;
                break;
            case ButtonStyle.Link:
                background.color = new Color(1f, 1f, 1f, 0.012f);
                textColor = AccentSoft;
                normal = Color.white;
                break;
            default:
                background.color = new Color(1f, 1f, 1f, 0.13f);
                textColor = TextPrimary;
                normal = Color.white;
                break;
        }

        labelText = MakeText(rect, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter,
            FontStyle.Bold);
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = 10;
        labelText.resizeTextMaxSize = ReadableSize(fontSize);
        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        StoreUITheme.Stretch(labelText.rectTransform);
        labelText.rectTransform.offsetMin = new Vector2(14f, 2f);
        labelText.rectTransform.offsetMax = new Vector2(-14f, -2f);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        var colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = new Color(0.93f, 0.90f, 0.84f, 1f);
        colors.pressedColor = new Color(0.78f, 0.72f, 0.62f, 1f);
        colors.selectedColor = normal;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.30f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        return button;
    }

    public static InputField MakeInput(Transform parent, string name, string placeholder, bool password, int characterLimit)
    {
        var rect = MakeRect(name, parent);
        var background = rect.gameObject.AddComponent<Image>();
        background.sprite = VirtualStoreHUD.RoundedSprite;
        background.type = Image.Type.Sliced;
        background.color = Field;

        var textRect = MakeRect("Text", rect);
        Stretch(textRect);
        textRect.offsetMin = new Vector2(14f, 2f);
        textRect.offsetMax = new Vector2(-14f, -2f);

        var text = textRect.gameObject.AddComponent<Text>();
        text.font = VirtualStoreHUD.UIFont;
        text.fontSize = 20;
        text.fontStyle = FontStyle.Bold;
        text.color = TextPrimary;
        text.alignment = TextAnchor.MiddleLeft;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        var placeholderRect = MakeRect("Placeholder", rect);
        Stretch(placeholderRect);
        placeholderRect.offsetMin = new Vector2(14f, 2f);
        placeholderRect.offsetMax = new Vector2(-14f, -2f);

        var placeholderText = placeholderRect.gameObject.AddComponent<Text>();
        placeholderText.font = VirtualStoreHUD.UIFont;
        placeholderText.fontSize = 20;
        placeholderText.fontStyle = FontStyle.BoldAndItalic;
        placeholderText.color = new Color(1f, 1f, 1f, 0.30f);
        placeholderText.text = placeholder;
        placeholderText.alignment = TextAnchor.MiddleLeft;
        placeholderText.supportRichText = false;
        placeholderText.raycastTarget = false;
        placeholderText.horizontalOverflow = HorizontalWrapMode.Overflow;
        placeholderText.verticalOverflow = VerticalWrapMode.Truncate;

        var input = rect.gameObject.AddComponent<InputField>();
        input.targetGraphic = background;
        input.textComponent = text;
        input.placeholder = placeholderText;
        input.lineType = InputField.LineType.SingleLine;
        input.characterLimit = characterLimit;
        input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
        input.asteriskChar = '*';
        input.caretColor = Accent;
        input.customCaretColor = true;
        input.selectionColor = new Color(1f, 0.78f, 0.35f, 0.35f);
        input.caretWidth = 2;
        input.transition = Selectable.Transition.ColorTint;

        var colors = input.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.96f, 0.88f, 1f);
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
        colors.fadeDuration = 0.06f;
        input.colors = colors;

        return input;
    }

    public static void MakeDivider(Transform parent, string name, float alpha = 0.14f)
    {
        var image = MakeImage(parent, name, new Color(1f, 1f, 1f, alpha));
        image.type = Image.Type.Simple;
        image.sprite = null;
    }
}
