using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dress up board for the main menu, built to look like the PEAK customisation screens:
/// a navy panel with a dashed frame, ribbons for the tabs and round badges for the picks.
/// Four tabs cover the body colour plus the hat, face and body items. Everything is stored by
/// <see cref="ChefCustomization"/> and worn by the chef when a game scene loads.
/// </summary>
public class ChefCustomizationUI : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    private const float PanelWidth = 820f;
    private const float PanelHeight = 640f;
    private const float BadgeSize = 130f;
    private const float BadgeGap = 40f;
    private const float BadgeRowPitch = 168f;
    private const float GridTop = 200f;
    private const int Columns = 4;

    private const int ColourTab = 0;

    // ------------------------------------------------------------------ palette
    private static readonly Color Accent = new Color32(226, 98, 42, 255);
    private static readonly Color AccentShade = new Color32(178, 66, 24, 255);
    private static readonly Color DangerFill = new Color32(192, 57, 43, 255);
    private static readonly Color DangerShade = new Color32(140, 38, 30, 255);
    private static readonly Color TextMain = new Color32(247, 238, 220, 255);
    private static readonly Color TextMutedColor = new Color32(206, 196, 178, 255);
    private static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    private static readonly Color PanelBorder = new Color32(242, 227, 198, 255);
    private static readonly Color TabFill = new Color32(40, 47, 90, 255);
    private static readonly Color TabBorder = new Color32(242, 227, 198, 120);

    private static ChefCustomizationUI instance;

    private GameObject canvasRoot;
    private GameObject panelRoot;
    private RectTransform gridRoot;
    private Image dotImage;
    private TextMeshProUGUI subtitleLabel;

    private int activeTab;

    private readonly List<Image> tabImages = new List<Image>();
    private readonly List<TextMeshProUGUI> tabTexts = new List<TextMeshProUGUI>();
    private readonly List<GameObject> badgeObjects = new List<GameObject>();
    private readonly List<Image> badgeRings = new List<Image>();
    private readonly List<Texture2D> ownedTextures = new List<Texture2D>();

    private Sprite panelSprite;
    private Sprite ribbonSprite;
    private Sprite backRibbonSprite;
    private Sprite tabSprite;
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
        // Only the main menu gets the board; game scenes just wear the saved look.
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
        tabSprite = CreateRoundedSprite(96, 20, TabFill, TabBorder, 3, true);
        plateSprite = CreateRoundedSprite(96, 48, Color.white, Color.white, 0, false);
        rimSprite = CreateRoundedSprite(96, 48, new Color32(0, 0, 0, 0), PanelBorder, 10, false);
        ringSprite = CreateRoundedSprite(96, 48, new Color32(0, 0, 0, 0), Accent, 7, false);

        BuildOpenButton(root);
        BuildPanel(root);

        Refresh();
        SetPanelVisible(false);
    }

    /// <summary>Orange ribbon in the bottom right corner that opens the board.</summary>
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

    /// <summary>Panel frame: title, tab ribbons, badge grid and the red BACK ribbon.</summary>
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
        SetCentered(panel, 0f, 0f, PanelWidth, PanelHeight);
        AddImage(panel, panelSprite, Image.Type.Sliced, true);

        RectTransform title = CreateRect("Title", panel);
        SetTopLeft(title, 0f, 20f, PanelWidth, 64f);
        TextMeshProUGUI titleText = AddText(title, "CHEF", 52f, TextMain, TextAlignmentOptions.Center, true);
        titleText.characterSpacing = 10f;

        RectTransform subtitle = CreateRect("Subtitle", panel);
        SetTopLeft(subtitle, 0f, 88f, PanelWidth, 26f);
        subtitleLabel = AddText(subtitle, "PICK A COLOUR", 20f, TextMutedColor, TextAlignmentOptions.Center, true);
        subtitleLabel.characterSpacing = 6f;

        BuildTabs(panel);

        gridRoot = CreateRect("Grid", panel);
        SetTopLeft(gridRoot, 0f, 0f, PanelWidth, PanelHeight);

        RectTransform back = CreateRect("BackButton", panel);
        SetTopLeft(back, (PanelWidth - 240f) * 0.5f, 552f, 240f, 68f);
        MakeButton(back, backRibbonSprite, () => SetPanelVisible(false));

        RectTransform backLabel = CreateRect("Label", back);
        Stretch(backLabel);
        TextMeshProUGUI backText = AddText(backLabel, "BACK", 26f, TextMain, TextAlignmentOptions.Center, true);
        backText.characterSpacing = 8f;
    }

    /// <summary>Colour, hat, face and body tabs, drawn as small ribbons.</summary>
    private void BuildTabs(Transform panel)
    {
        tabImages.Clear();
        tabTexts.Clear();

        float width = 178f;
        float height = 50f;
        float gap = 12f;
        int count = ChefCustomization.SlotLabels.Length + 1;
        float total = count * width + (count - 1) * gap;
        float startX = (PanelWidth - total) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            string label = i == ColourTab ? "COLOUR" : ChefCustomization.SlotLabels[i - 1];

            RectTransform tab = CreateRect("Tab_" + label, panel);
            SetTopLeft(tab, startX + i * (width + gap), 126f, width, height);

            Button button = MakeButton(tab, tabSprite, () => SetTab(index));
            Image image = button.targetGraphic as Image;
            if (image != null) tabImages.Add(image);

            RectTransform labelRect = CreateRect("Label", tab);
            Stretch(labelRect);
            TextMeshProUGUI text = AddText(labelRect, label, 22f, TextMutedColor, TextAlignmentOptions.Center, true);
            text.characterSpacing = 5f;
            tabTexts.Add(text);
        }
    }

    // ================================================================== badge grid

    private void SetTab(int tab)
    {
        if (activeTab == tab)
        {
            RefreshSelection();
            return;
        }

        activeTab = tab;
        RebuildGrid();
        RefreshSelection();
        RefreshTabs();
    }

    /// <summary>Clears the grid and lays out the picks of the active tab.</summary>
    private void RebuildGrid()
    {
        for (int i = 0; i < badgeObjects.Count; i++)
        {
            if (badgeObjects[i] != null) Destroy(badgeObjects[i]);
        }

        badgeObjects.Clear();
        badgeRings.Clear();

        if (gridRoot == null) return;

        int count = CountForTab(activeTab);
        int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)Columns));
        float width = Columns * BadgeSize + (Columns - 1) * BadgeGap;
        float startX = (PanelWidth - width) * 0.5f;
        float startY = rows == 1 ? GridTop + 80f : GridTop;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            int column = i % Columns;
            int row = i / Columns;

            RectTransform badge = CreateRect("Badge" + i, gridRoot);
            SetTopLeft(
                badge,
                startX + column * (BadgeSize + BadgeGap),
                startY + row * BadgeRowPitch,
                BadgeSize,
                BadgeSize);
            badgeObjects.Add(badge.gameObject);

            RectTransform rim = CreateRect("Rim", badge);
            SetTopLeft(rim, -8f, -8f, BadgeSize + 16f, BadgeSize + 16f);
            AddImage(rim, rimSprite, Image.Type.Simple, false);

            RectTransform swatch = CreateRect("Swatch", badge);
            SetTopLeft(swatch, 5f, 5f, BadgeSize - 10f, BadgeSize - 10f);
            Button button = MakeButton(swatch, plateSprite, () => SelectEntry(index));

            Image plate = button.targetGraphic as Image;
            if (plate != null) plate.color = ColorForEntry(activeTab, i);

            RectTransform ring = CreateRect("Selected", badge);
            SetTopLeft(ring, -18f, -18f, BadgeSize + 36f, BadgeSize + 36f);
            Image ringImage = AddImage(ring, ringSprite, Image.Type.Simple, false);
            ringImage.gameObject.SetActive(false);
            badgeRings.Add(ringImage);

            string caption = CaptionForEntry(activeTab, i);
            if (string.IsNullOrEmpty(caption)) continue;

            RectTransform captionRect = CreateRect("Caption", badge);
            SetTopLeft(captionRect, -BadgeGap * 0.5f, BadgeSize + 16f, BadgeSize + BadgeGap, 24f);
            TextMeshProUGUI captionText = AddText(captionRect, caption, 17f, TextMutedColor, TextAlignmentOptions.Center, true);
            captionText.characterSpacing = 3f;
        }
    }

    private static int CountForTab(int tab)
    {
        if (tab == ColourTab) return ChefCustomization.Palette.Length;
        return ChefCustomization.Items[tab - 1].Length;
    }

    private static Color ColorForEntry(int tab, int index)
    {
        if (tab == ColourTab) return ChefCustomization.Palette[index];
        return ChefCustomization.ItemColors[tab - 1][index];
    }

    private static string CaptionForEntry(int tab, int index)
    {
        if (tab == ColourTab) return string.Empty;
        return ChefCustomization.Items[tab - 1][index];
    }

    // ================================================================== state

    private void SelectEntry(int index)
    {
        if (activeTab == ColourTab)
        {
            ChefCustomization.SaveColor(ChefCustomization.Palette[index]);
        }
        else
        {
            ChefCustomization.SaveItem((ChefCustomization.Slot)(activeTab - 1), index);
        }

        // Only the rings change, so the grid itself can stay.
        RefreshDot();
        RefreshSelection();
    }

    private void Refresh()
    {
        RefreshDot();
        RefreshTabs();
        RebuildGrid();
        RefreshSelection();
    }

    private void RefreshDot()
    {
        if (dotImage == null) return;

        dotImage.color = ChefCustomization.TryGetColor(out Color color)
            ? color
            : ChefCustomization.Palette[0];
    }

    private void RefreshTabs()
    {
        for (int i = 0; i < tabImages.Count; i++)
        {
            bool active = i == activeTab;
            Image image = tabImages[i];
            if (image != null) image.sprite = active ? ribbonSprite : tabSprite;
            if (i < tabTexts.Count && tabTexts[i] != null)
            {
                tabTexts[i].color = active ? TextMain : TextMutedColor;
            }
        }

        if (subtitleLabel == null) return;

        if (activeTab == ColourTab)
        {
            subtitleLabel.text = "PICK A COLOUR";
        }
        else
        {
            subtitleLabel.text = "PICK YOUR " + ChefCustomization.SlotLabels[activeTab - 1];
        }
    }

    private void RefreshSelection()
    {
        if (activeTab == ColourTab)
        {
            bool hasColor = ChefCustomization.TryGetColor(out Color color);
            if (!hasColor) color = ChefCustomization.Palette[0];

            for (int i = 0; i < badgeRings.Count; i++)
            {
                SetRing(badgeRings[i], hasColor && IsSameColor(ChefCustomization.Palette[i], color));
            }

            return;
        }

        int selected = ChefCustomization.GetItem((ChefCustomization.Slot)(activeTab - 1));
        for (int i = 0; i < badgeRings.Count; i++)
        {
            SetRing(badgeRings[i], i == selected);
        }
    }

    private static void SetRing(Image ring, bool active)
    {
        if (ring == null) return;
        if (ring.gameObject.activeSelf != active) ring.gameObject.SetActive(active);
    }

    private static bool IsSameColor(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null) return;

        if (visible) Refresh();
        panelRoot.SetActive(visible);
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
