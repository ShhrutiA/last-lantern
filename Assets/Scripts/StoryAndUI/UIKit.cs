using UnityEngine;
using UnityEngine.UI;

// Tiny helpers that build UI in code (so new screens need no scene editing).
public static class UIKit
{
    public static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
    public static readonly Color PanelDark = new Color(0.05f, 0.05f, 0.09f, 0.92f);
    public static readonly Color ButtonDark = new Color(0.15f, 0.15f, 0.2f, 0.9f);
    public static readonly Color Selected = new Color(1f, 0.72f, 0.3f);

    static Font font;
    public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Canvas MakeCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name);
        go.layer = LayerMask.NameToLayer("UI");
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sortOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        Place(rt, anchor, pos, size);
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align,
                             Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var rt = NewRect("Label", parent);
        Place(rt, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        rt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
        return t;
    }

    public static Button Button(Transform parent, string label, int fontSize, Vector2 anchor, Vector2 pos, Vector2 size,
                                UnityEngine.Events.UnityAction onClick)
    {
        var img = Panel(parent, "Button", ButtonDark, anchor, pos, size);
        img.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.35f, 0.5f);
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        var t = Label(img.rectTransform, label, fontSize, Color.white, TextAnchor.MiddleCenter,
                      new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        if (onClick != null) b.onClick.AddListener(onClick);
        return b;
    }

    public static void SetButtonLabel(Button b, string text) { b.GetComponentInChildren<Text>().text = text; }
}
