using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class UIFactory
{
    public static readonly Color32 PanelColor = new Color32(0x2B, 0x2B, 0x2B, 0xFF);
    public static readonly Color32 ButtonColor = new Color32(0x46, 0x55, 0x66, 0xFF);
    public static readonly Color32 TextColor = new Color32(0xE8, 0xE6, 0xE1, 0xFF);

    public static Sprite PanelSprite()
    {
        ResourceBar bar = Object.FindAnyObjectByType<ResourceBar>();
        Image image = bar != null ? bar.GetComponent<Image>() : null;
        return image != null ? image.sprite : null;
    }

    public static TMP_DefaultControls.Resources DefaultResources()
    {
        Sprite sprite = PanelSprite();
        return new TMP_DefaultControls.Resources { standard = sprite, inputField = sprite, background = sprite };
    }

    public static GameObject CreatePanel(Transform parent, string name)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(parent, false);
        Image background = panel.GetComponent<Image>();
        background.sprite = PanelSprite();
        background.type = background.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        background.color = PanelColor;

        VerticalLayoutGroup layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return panel;
    }

    public static Button CreateButton(TMP_DefaultControls.Resources resources, Transform parent, string label)
    {
        GameObject go = TMP_DefaultControls.CreateButton(resources);
        go.transform.SetParent(parent, false);

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = new Color32(0x56, 0x67, 0x7A, 0xFF);
        colors.pressedColor = new Color32(0x36, 0x42, 0x4F, 0xFF);
        colors.selectedColor = ButtonColor;
        colors.disabledColor = new Color32(0x3A, 0x3A, 0x3A, 0xFF);
        button.colors = colors;
        go.GetComponent<Image>().color = Color.white;

        TMP_Text text = go.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.color = TextColor;
        text.fontSize = 18;
        return button;
    }

    public static TMP_Text CreateText(Transform parent, string content, float size)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.color = TextColor;
        return text;
    }

    public static LayoutElement Height(GameObject go, float height)
    {
        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
        return element;
    }
}
