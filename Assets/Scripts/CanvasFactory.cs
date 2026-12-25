using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class CanvasFactory
{
    private static readonly Color Ink = new Color(.93f, .97f, 1f);
    private static readonly Color Surface = new Color(.04f, .08f, .14f, .97f);
    private static readonly Color Control = new Color(.16f, .27f, .40f);

    public static RectTransform Create(Transform parent)
    {
        var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(parent, false);
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        Configure(root.GetComponent<CanvasScaler>());
        var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(root.transform, false);
        InputSystemUIInputModule input = events.GetComponent<InputSystemUIInputModule>();
        if (input.actionsAsset == null)
            input.AssignDefaultActions();
        return root.GetComponent<RectTransform>();
    }

    public static void Configure(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
    }

    public static RectTransform Card(RectTransform parent, string name, float width, float height, bool corner = false)
    {
        RectTransform card = Element(parent, name);
        card.anchorMin = card.anchorMax = corner ? new Vector2(0, 1) : new Vector2(.5f, .5f);
        card.pivot = corner ? new Vector2(0, 1) : new Vector2(.5f, .5f);
        card.anchoredPosition = corner ? new Vector2(18, -18) : Vector2.zero;
        card.sizeDelta = new Vector2(width, height);
        card.gameObject.AddComponent<Image>().color = Surface;
        var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 15, 15);
        layout.spacing = 7f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return card;
    }

    public static Text Label(RectTransform parent, string value, float height = 28, int size = 17)
    {
        RectTransform rect = Element(parent, "Text");
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        Text label = TextOn(rect, value, size);
        label.alignment = TextAnchor.MiddleLeft;
        return label;
    }

    public static RectTransform Row(RectTransform parent)
    {
        RectTransform row = Element(parent, "Row");
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        return row;
    }

    public static Button Button(RectTransform parent, string value, UnityAction handler)
    {
        RectTransform rect = Element(parent, value);
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Control;
        colors.highlightedColor = new Color(.24f, .39f, .57f);
        colors.pressedColor = new Color(.09f, .18f, .29f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(.10f, .14f, .19f);
        button.colors = colors;
        button.onClick.AddListener(handler);
        RectTransform caption = Element(rect, "Caption");
        Stretch(caption, 7f);
        var label = TextOn(caption, value, 17);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    public static Slider Slider(RectTransform parent, UnityAction<float> changed)
    {
        RectTransform rect = Element(parent, "Volume");
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
        var slider = rect.gameObject.AddComponent<Slider>();

        RectTransform track = Element(rect, "Track");
        track.anchorMin = new Vector2(0f, .38f);
        track.anchorMax = new Vector2(1f, .62f);
        track.offsetMin = new Vector2(10f, 0f);
        track.offsetMax = new Vector2(-10f, 0f);
        track.gameObject.AddComponent<Image>().color = Control;

        RectTransform movement = Element(rect, "Handle Area");
        Stretch(movement, 10f);
        RectTransform handle = Element(movement, "Handle");
        handle.sizeDelta = new Vector2(20, 12);
        var graphic = handle.gameObject.AddComponent<Image>();
        graphic.color = new Color(.52f, .82f, 1f);
        slider.handleRect = handle;
        slider.targetGraphic = graphic;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(changed);
        return slider;
    }

    public static Toggle Toggle(RectTransform parent, string caption, UnityAction<bool> changed)
    {
        RectTransform rect = Element(parent, "Effects");
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
        var toggle = rect.gameObject.AddComponent<Toggle>();
        var background = rect.gameObject.AddComponent<Image>();
        background.color = Control;
        toggle.targetGraphic = background;

        RectTransform box = Element(rect, "Check Box");
        box.anchorMin = box.anchorMax = new Vector2(0, .5f);
        box.sizeDelta = new Vector2(22, 22);
        box.anchoredPosition = new Vector2(22, 0);
        box.gameObject.AddComponent<Image>().color = Surface;
        RectTransform marker = Element(box, "Check");
        Stretch(marker, 4f);
        var mark = marker.gameObject.AddComponent<Image>();
        mark.color = new Color(.42f, .83f, .62f);
        toggle.graphic = mark;

        RectTransform title = Element(rect, "Caption");
        Stretch(title, 0);
        title.offsetMin = new Vector2(45, 0);
        TextOn(title, caption, 17).alignment = TextAnchor.MiddleLeft;
        toggle.onValueChanged.AddListener(changed);
        return toggle;
    }

    private static RectTransform Element(RectTransform parent, string name)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private static Text TextOn(RectTransform rect, string value, int size)
    {
        Text label = rect.gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = size;
        label.color = Ink;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect, float pad)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(pad, pad);
        rect.offsetMax = new Vector2(-pad, -pad);
    }
}
