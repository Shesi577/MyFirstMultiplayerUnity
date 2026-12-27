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
    private static readonly Color Accent = new Color32(226, 98, 42, 255);
    private static readonly Color AccentShade = new Color32(178, 66, 24, 255);
    private static readonly Color DangerFill = new Color32(192, 57, 43, 255);
    private static readonly Color DangerShade = new Color32(140, 38, 30, 255);
    private static readonly Color TextMain = new Color32(247, 238, 220, 255);
    private static readonly Color TextMutedColor = new Color32(206, 196, 178, 255);
    private static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    private static readonly Color PanelBorder = new Color32(242, 227, 198, 255);
    private static readonly Color BadgeRim = new Color32(242, 227, 198, 255);

    private static ChefCustomizationUI instance;

    private GameObject canvasRoot;
    private GameObject panelRoot;
    private Image dotImage;

    private readonly List<Image> swatchRings = new List<Image>();
    private readonly List<Texture2D> ownedTextures = new List<Texture2D>();

    private Sprite panelSprite;
    private Sprite ribbonSprite;
    private Sprite backRibbonSprite;
    private Sprite plateSprite;
    private Sprite rimSprite;
    private Sprite ringSprite;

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

        panelSprite = CreateDashedSprite(192, 28, PanelFill, PanelBorder, 4, 20, true);
        ribbonSprite = CreateRibbonSprite(128, 44, 18, Accent, AccentShade);
        backRibbonSprite = CreateRibbonSprite(128, 44, 18, DangerFill, DangerShade);
        plateSprite = CreateRoundedSprite(96, 48, Color.white, Color.white, 0, false);
        rimSprite = CreateRoundedSprite(96, 48, new Color32(0, 0, 0, 0), BadgeRim, 10, false);
        ringSprite = CreateRoundedSprite(96, 48, new Color32(0, 0, 0, 0), Accent, 7, false);

        BuildOpenButton(root);
        BuildPanel(root);

        Refresh();
        SetPanelVisible(false);
    }

    /// <summary>Orange ribbon in the bottom right corner that opens the badge board.</summary>
    private void BuildOpenButton(Transform root)
    {
        RectTransform rect = CreateRect("ChefButton", root);
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 32f);
        rect.sizeDelta = new Vector2(300f, 84f);

        MakeButton(rect, ribbonSprite, () => SetPanelVisible(true));

        RectTransform dot = CreateRect("Dot", rect);
        SetTopLeft(dot, 34f, 22f, 40f, 40f);
        dotImage = AddImage(dot, plateSprite, Image.Type.Simple, false);

        RectTransform label = CreateRect("Label", rect);
        SetTopLeft(label, 88f, 10f, 190f, 64f);
        TextMeshProUGUI text = AddText(label, "CHEF", 30f, TextMain, TextAlignmentOptions.Left, true);
        text.characterSpacing = 4f;
    }

    /// <summary>Badge board with one round patch per colour, closed with a red BACK ribbon.</summary>
    private void BuildPanel(Transform root)
    {
        RectTransform holder = CreateRect("ChefPanelRoot", root);
        Stretch(holder);
        panelRoot = holder.gameObject;

        RectTransform dim = CreateRect("Dim", holder);
        Stretch(dim);
        Image dimImage = AddImage(dim, null, Image.Type.Simple, true);
        dimImage.color = new Color(0f, 0f, 0f, 0.65f);

        Button dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.targetGraphic = dimImage;
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(() => SetPanelVisible(false));

        RectTransform panel = CreateRect("Panel", holder);
        SetCentered(panel, 0f, 0f, 820f, 560f);
        AddImage(panel, panelSprite, Image.Type.Sliced, true);

        RectTransform title = CreateRect("Title", panel);
        SetTopLeft(title, 0f, 20f, 820f, 64f);
        TextMeshProUGUI titleText = AddText(title, "CHEF", 52f, TextMain, TextAlignmentOptions.Center, true);
        titleText.characterSpacing = 10f;

        RectTransform subtitle = CreateRect("Subtitle", panel);
        SetTopLeft(subtitle, 0f, 84f, 820f, 26f);
        TextMeshProUGUI subtitleText = AddText(subtitle, "PICK A COLOUR", 20f, TextMutedColor, TextAlignmentOptions.Center, true);
        subtitleText.characterSpacing = 6f;

        float size = 140f;
        float gap = 30f;
        int columns = 4;
        float width = columns * size + (columns - 1) * gap;
        float startX = (820f - width) * 0.5f;
        float startY = 118f;

        swatchRings.Clear();

        for (int i = 0; i < ChefCustomization.Palette.Length; i++)
        {
            int index = i;
            Color color = ChefCustomization.Palette[i];

            RectTransform badge = CreateRect("Badge" + i, panel);
            SetTopLeft(badge, startX + (i % columns) * (size + gap), startY + (i / columns) * (size + gap), size, size);

            RectTransform rim = CreateRect("Rim", badge);
            SetTopLeft(rim, -8f, -8f, size + 16f, size + 16f);
            AddImage(rim, rimSprite, Image.Type.Simple, false);

            RectTransform swatch = CreateRect("Swatch", badge);
            SetTopLeft(swatch, 5f, 5f, size - 10f, size - 10f);
            Button button = MakeButton(swatch, plateSprite, () => SelectColor(ChefCustomization.Palette[index]));

            Image plate = button.targetGraphic as Image;
            if (plate != null) plate.color = color;

            RectTransform ring = CreateRect("Selected", badge);
            SetTopLeft(ring, -18f, -18f, size + 36f, size + 36f);
            Image ringImage = AddImage(ring, ringSprite, Image.Type.Simple, false);
            ringImage.gameObject.SetActive(false);

            swatchRings.Add(ringImage);
        }

        RectTransform back = CreateRect("BackButton", panel);
        SetTopLeft(back, 290f, 452f, 240f, 68f);
        MakeButton(back, backRibbonSprite, () => SetPanelVisible(false));

        RectTransform backLabel = CreateRect("Label", back);
        Stretch(backLabel);
        TextMeshProUGUI backText = AddText(backLabel, "BACK", 26f, TextMain, TextAlignmentOptions.Center, true);
        backText.characterSpacing = 6f;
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
        Sprite sprite = PeakUiStyle.CreateRoundedSprite(size, radius, fill, stroke, strokeWidth, sliced);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }

    /// <summary>Rounded panel with a dashed outline, like the hand drawn frames of PEAK.</summary>
    private Sprite CreateDashedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, int dashes, bool sliced)
    {
        Sprite sprite = PeakUiStyle.CreateDashedSprite(size, radius, fill, stroke, strokeWidth, dashes, sliced);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }

    /// <summary>Scout style ribbon: a filled banner with a notch cut into both ends.</summary>
    private Sprite CreateRibbonSprite(int width, int height, int notch, Color fill, Color shade)
    {
        Sprite sprite = PeakUiStyle.CreateRibbonSprite(width, height, notch, fill, shade);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }
}
