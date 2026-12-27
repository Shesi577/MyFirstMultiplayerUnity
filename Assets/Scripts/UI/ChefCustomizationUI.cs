using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Chef colour picker for the main menu.
/// The whole screen is generated at runtime, so the menu scene needs no extra objects.
/// The chosen colour is stored by <see cref="ChefCustomization"/> and applied to the chef
/// when a game scene loads.
/// </summary>
public class ChefCustomizationUI : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    // ------------------------------------------------------------------ palette
    private static readonly Color Accent = new Color32(255, 179, 64, 255);
    private static readonly Color TextMain = new Color32(247, 242, 233, 255);
    private static readonly Color PanelFill = new Color32(18, 18, 19, 252);
    private static readonly Color PanelBorder = new Color32(86, 75, 60, 255);
    private static readonly Color HeaderFill = new Color32(35, 33, 30, 255);
    private static readonly Color ButtonFill = new Color32(44, 41, 36, 255);
    private static readonly Color ButtonBorder = new Color32(82, 74, 61, 255);
    private static readonly Color PillFill = new Color32(12, 12, 12, 255);

    private static ChefCustomizationUI instance;

    private GameObject canvasRoot;
    private GameObject panelRoot;
    private Image dotImage;

    private readonly List<Image> swatchRings = new List<Image>();
    private readonly List<Texture2D> ownedTextures = new List<Texture2D>();

    private Sprite panelSprite;
    private Sprite headerSprite;
    private Sprite roundSprite;
    private Sprite pillSprite;
    private Sprite circleSprite;
    private Sprite ringSprite;
    private Sprite barSprite;

    // ================================================================== lifecycle

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneBootstrap()
    {
        SceneManager.sceneLoaded -= SceneManager_SceneLoaded;
        SceneManager.sceneLoaded += SceneManager_SceneLoaded;
    }

    private static void SceneManager_SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<ChefCustomizationUI>() != null) return;
        // Only the main menu gets the picker; game scenes just apply the saved colour.
        if (FindFirstObjectByType<MainMenuUI>() == null) return;

        GameObject holder = new GameObject("ChefCustomizationUI");
        holder.AddComponent<ChefCustomizationUI>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        BuildInterface();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < ownedTextures.Count; i++)
        {
            if (ownedTextures[i] != null) Destroy(ownedTextures[i]);
        }
        ownedTextures.Clear();

        if (canvasRoot != null) Destroy(canvasRoot);
        if (instance == this) instance = null;
    }

    // ================================================================== interface

    private void BuildInterface()
    {
        EnsureEventSystem();

        GameObject canvasObject = new GameObject(
            "ChefCustomizationCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot = canvasObject;
        Transform root = canvasObject.transform;

        panelSprite = CreateRoundedSprite(128, 30, PanelFill, PanelBorder, 3, true);
        headerSprite = CreateRoundedSprite(64, 18, HeaderFill, PanelBorder, 2, true);
        roundSprite = CreateRoundedSprite(64, 32, ButtonFill, ButtonBorder, 2, false);
        pillSprite = CreateRoundedSprite(128, 30, PillFill, Accent, 2, true);
        circleSprite = CreateRoundedSprite(64, 32, Color.white, Color.white, 0, false);
        ringSprite = CreateRoundedSprite(64, 32, new Color32(0, 0, 0, 0), Color.white, 4, false);
        barSprite = CreateRoundedSprite(32, 14, Accent, Accent, 0, false);

        BuildOpenButton(root);
        BuildPanel(root);

        Refresh();
        SetPanelVisible(false);
    }

    /// <summary>Pill in the bottom right corner that opens the picker.</summary>
    private void BuildOpenButton(Transform root)
    {
        RectTransform rect = CreateRect("ChefButton", root);
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 32f);
        rect.sizeDelta = new Vector2(260f, 78f);

        MakeButton(rect, pillSprite, () => SetPanelVisible(true));

        RectTransform dot = CreateRect("Dot", rect);
        SetTopLeft(dot, 20f, 19f, 40f, 40f);
        dotImage = AddImage(dot, circleSprite, Image.Type.Simple, false);

        RectTransform label = CreateRect("Label", rect);
        SetTopLeft(label, 74f, 8f, 166f, 62f);
        AddText(label, "CHEF", 30f, TextMain, TextAlignmentOptions.Left, true);
    }

    private void BuildPanel(Transform root)
    {
        RectTransform holder = CreateRect("ChefPanelRoot", root);
        Stretch(holder);
        panelRoot = holder.gameObject;

        RectTransform dim = CreateRect("Dim", holder);
        Stretch(dim);
        Image dimImage = AddImage(dim, null, Image.Type.Simple, true);
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);

        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.targetGraphic = dimImage;
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(() => SetPanelVisible(false));

        RectTransform panel = CreateRect("Panel", holder);
        SetCentered(panel, 0f, 0f, 820f, 520f);
        AddImage(panel, panelSprite, Image.Type.Sliced, true);

        RectTransform header = CreateRect("Header", panel);
        SetTopLeft(header, 10f, 10f, 800f, 80f);
        AddImage(header, headerSprite, Image.Type.Sliced, false);

        RectTransform bar = CreateRect("Accent", header);
        SetTopLeft(bar, 20f, 20f, 6f, 40f);
        AddImage(bar, barSprite, Image.Type.Simple, false);

        RectTransform title = CreateRect("Title", header);
        SetTopLeft(title, 42f, 0f, 400f, 80f);
        AddText(title, "CHEF", 34f, TextMain, TextAlignmentOptions.Left, true);

        RectTransform close = CreateRect("CloseButton", header);
        SetTopLeft(close, 736f, 18f, 44f, 44f);
        MakeButton(close, roundSprite, () => SetPanelVisible(false));

        RectTransform closeLabel = CreateRect("Label", close);
        Stretch(closeLabel);
        AddText(closeLabel, "X", 24f, TextMain, TextAlignmentOptions.Center, true);

        float size = 140f;
        float gap = 20f;
        int columns = 4;
        float width = columns * size + (columns - 1) * gap;
        float startX = (820f - width) * 0.5f;
        float startY = 132f;

        swatchRings.Clear();

        for (int i = 0; i < ChefCustomization.Palette.Length; i++)
        {
            int index = i;
            Color color = ChefCustomization.Palette[i];

            RectTransform swatch = CreateRect("Color" + i, panel);
            SetTopLeft(swatch, startX + (i % columns) * (size + gap), startY + (i / columns) * (size + gap), size, size);

            Button button = MakeButton(swatch, circleSprite, () => SelectColor(ChefCustomization.Palette[index]));

            Image plate = button.targetGraphic as Image;
            if (plate != null) plate.color = color;

            RectTransform ring = CreateRect("Ring", swatch);
            SetTopLeft(ring, -8f, -8f, size + 16f, size + 16f);
            Image ringImage = AddImage(ring, ringSprite, Image.Type.Simple, false);
            ringImage.color = TextMain;
            ringImage.gameObject.SetActive(false);

            swatchRings.Add(ringImage);
        }
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null) return;

        if (visible) Refresh();
        panelRoot.SetActive(visible);
    }

    private void SelectColor(Color color)
    {
        ChefCustomization.SaveColor(color);
        Refresh();
    }

    private void Refresh()
    {
        bool hasColor = ChefCustomization.TryGetColor(out Color color);
        if (!hasColor) color = ChefCustomization.Palette[0];

        if (dotImage != null) dotImage.color = color;

        for (int i = 0; i < swatchRings.Count; i++)
        {
            Image ring = swatchRings[i];
            if (ring == null) continue;

            bool active = hasColor && IsSameColor(ChefCustomization.Palette[i], color);
            if (ring.gameObject.activeSelf != active) ring.gameObject.SetActive(active);
        }
    }

    private static bool IsSameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
    }

    // ================================================================== ui helpers

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject created = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)created.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetCentered(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static Image AddImage(RectTransform rect, Sprite sprite, Image.Type type, bool raycast)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = Color.white;
        image.raycastTarget = raycast;
        image.pixelsPerUnitMultiplier = 1f;
        return image;
    }

    private static TextMeshProUGUI AddText(RectTransform rect, string value, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;

        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static ColorBlock ButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.98f, 0.93f, 1f);
        colors.pressedColor = new Color(0.88f, 0.84f, 0.76f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.28f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        return colors;
    }

    private static Button MakeButton(RectTransform rect, Sprite sprite, UnityEngine.Events.UnityAction onClick)
    {
        Image image = AddImage(rect, sprite, Image.Type.Sliced, true);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = ButtonColors();

        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ================================================================== generated sprites

    private Sprite CreateRoundedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, bool sliced)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };

        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        float innerHalf = Mathf.Max(half - radius, 0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;
                float py = y + 0.5f - half;
                float dx = Mathf.Max(Mathf.Abs(px) - innerHalf, 0f);
                float dy = Mathf.Max(Mathf.Abs(py) - innerHalf, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                float alpha = Mathf.Clamp01(0.5f - distance);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                Color color = strokeWidth > 0 && distance > -strokeWidth ? stroke : fill;
                color.a *= alpha;
                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        ownedTextures.Add(texture);

        Vector4 border = sliced ? new Vector4(radius + 2f, radius + 2f, radius + 2f, radius + 2f) : Vector4.zero;
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }
}
