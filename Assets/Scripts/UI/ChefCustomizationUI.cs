using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The locker room: a whole screen of its own where the chef stands in a 3D changing room and the
/// player dresses him up. Unlike the other panels this one has no board behind the character - the
/// room is the background, the tabs and the item tray sit on a dark strip at the bottom, and the
/// title, BACK and RANDOM float in the top corners. Dragging anywhere turns the chef.
/// </summary>
public class ChefCustomizationUI : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    private const float BadgeSize = 112f;
    private const float BadgeGap = 30f;
    private const float BadgeRowPitch = 156f;
    private const float GridTop = 748f;
    private const int Columns = 8;

    private const float TabsY = 676f;
    private const int SortingOrder = 300;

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
    private static readonly Color TrayScrim = new Color32(6, 8, 22, 176);

    private static ChefCustomizationUI instance;

    private GameObject canvasRoot;
    private GameObject panelRoot;
    private GameObject openButton;
    private RectTransform gridRoot;
    private Image dotImage;
    private TextMeshProUGUI subtitleLabel;
    private ChefPreviewStage stage;

    private int activeTab;

    private readonly List<Image> tabImages = new List<Image>();
    private readonly List<TextMeshProUGUI> tabTexts = new List<TextMeshProUGUI>();
    private readonly List<GameObject> badgeObjects = new List<GameObject>();
    private readonly List<Image> badgeRings = new List<Image>();
    private readonly List<Texture> ownedTextures = new List<Texture>();

    // Menu canvases put away while the room is on screen, so the menu buttons stay out of it.
    private readonly List<GameObject> hiddenCanvases = new List<GameObject>();

    private Sprite panelSprite;
    private Sprite ribbonSprite;
    private Sprite backRibbonSprite;
    private Sprite tabSprite;
    private Sprite plateSprite;
    private Sprite rimSprite;
    private Sprite ringSprite;

    /// <summary>True while the board covers the menu; the awards ribbon hides itself then.</summary>
    public static bool BoardOpen { get; private set; }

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
        // Only the main menu gets the locker room; game scenes just wear the saved look.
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

    private void Update()
    {
        // Two menu boards never share the screen: the ribbon of the other one is put away.
        if (openButton == null) return;

        bool show = !BoardOpen && !AchievementsUI.BoardOpen;
        if (openButton.activeSelf != show) openButton.SetActive(show);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < ownedTextures.Count; i++)
        {
            if (ownedTextures[i] != null) Destroy(ownedTextures[i]);
        }
        ownedTextures.Clear();

        ShowMenuCanvases();
        if (stage != null) Destroy(stage.gameObject);
        if (canvasRoot != null) Destroy(canvasRoot);
        if (instance == this)
        {
            instance = null;
            BoardOpen = false;
        }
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
        canvas.sortingOrder = SortingOrder;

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

        // The room itself: a camera that draws the locker room straight to the screen.
        stage = ChefPreviewStage.CreateStudio();

        BuildOpenButton(root);
        BuildBoard(root);

        Refresh();
        SetPanelVisible(false);
    }

    /// <summary>Orange ribbon in the bottom right corner of the menu that opens the board.</summary>
    private void BuildOpenButton(Transform root)
    {
        RectTransform rect = CreateRect("ChefButton", root);
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 32f);
        rect.sizeDelta = new Vector2(300f, 84f);

        MakeButton(rect, ribbonSprite, () => SetPanelVisible(true));
        openButton = rect.gameObject;

        RectTransform dot = CreateRect("Dot", rect);
        SetTopLeft(dot, 34f, 22f, 40f, 40f);
        dotImage = AddImage(dot, plateSprite, Image.Type.Simple, false);

        RectTransform label = CreateRect("Label", rect);
        SetTopLeft(label, 88f, 10f, 190f, 64f);
        TextMeshProUGUI text = AddText(label, "LOCKER", 30f, TextMain, TextAlignmentOptions.Left, true);
        text.characterSpacing = 4f;
    }

    /// <summary>The whole screen: title plate, corner ribbons, bottom tray and the drag area.</summary>
    private void BuildBoard(Transform root)
    {
        RectTransform holder = CreateRect("LockerRoom", root);
        Stretch(holder);
        panelRoot = holder.gameObject;

        // Invisible full screen catcher: dragging anywhere turns the chef around.
        RectTransform dragSurface = CreateRect("DragSurface", holder);
        Stretch(dragSurface);
        Image dragImage = AddImage(dragSurface, null, Image.Type.Simple, true);
        dragImage.color = new Color(0f, 0f, 0f, 0f);

        UIDragHandler drag = dragSurface.gameObject.AddComponent<UIDragHandler>();
        drag.onDrag = data =>
        {
            if (stage != null) stage.Rotate(-data.delta.x * 0.6f);
        };

        // Top left: title plate with the tab hint under it.
        RectTransform titlePlate = CreateRect("TitlePlate", holder);
        SetTopLeft(titlePlate, 36f, 28f, 560f, 112f);
        AddImage(titlePlate, panelSprite, Image.Type.Sliced, false);

        RectTransform title = CreateRect("Title", titlePlate);
        SetTopLeft(title, 28f, 14f, 500f, 56f);
        TextMeshProUGUI titleText = AddText(title, "LOCKER ROOM", 44f, TextMain, TextAlignmentOptions.Left, true);
        titleText.characterSpacing = 8f;

        RectTransform subtitle = CreateRect("Subtitle", titlePlate);
        SetTopLeft(subtitle, 30f, 72f, 500f, 26f);
        subtitleLabel = AddText(subtitle, "PICK A COLOUR", 20f, TextMutedColor, TextAlignmentOptions.Left, true);
        subtitleLabel.characterSpacing = 5f;

        // Top right: RANDOM and BACK.
        RectTransform random = CreateRect("RandomButton", holder);
        SetTopLeft(random, ReferenceWidth - 260f - 220f, 40f, 200f, 60f);
        MakeButton(random, ribbonSprite, Randomize);

        RectTransform randomLabel = CreateRect("Label", random);
        Stretch(randomLabel);
        TextMeshProUGUI randomText = AddText(randomLabel, "RANDOM", 24f, TextMain, TextAlignmentOptions.Center, true);
        randomText.characterSpacing = 6f;

        RectTransform back = CreateRect("BackButton", holder);
        SetTopLeft(back, ReferenceWidth - 260f, 40f, 200f, 60f);
        MakeButton(back, backRibbonSprite, () => SetPanelVisible(false));

        RectTransform backLabel = CreateRect("Label", back);
        Stretch(backLabel);
        TextMeshProUGUI backText = AddText(backLabel, "BACK", 24f, TextMain, TextAlignmentOptions.Center, true);
        backText.characterSpacing = 8f;

        // Bottom strip keeps the tabs and the badges readable over the room.
        RectTransform scrim = CreateRect("Scrim", holder);
        scrim.anchorMin = new Vector2(0f, 0f);
        scrim.anchorMax = new Vector2(1f, 0f);
        scrim.pivot = new Vector2(0.5f, 0f);
        scrim.anchoredPosition = Vector2.zero;
        scrim.sizeDelta = new Vector2(0f, 400f);
        Image scrimImage = AddImage(scrim, null, Image.Type.Simple, false);
        scrimImage.color = TrayScrim;

        BuildTabs(holder);

        gridRoot = CreateRect("Grid", holder);
        SetTopLeft(gridRoot, 0f, 0f, ReferenceWidth, ReferenceHeight);

        RectTransform hint = CreateRect("Hint", holder);
        SetTopLeft(hint, 0f, 1000f, ReferenceWidth, 24f);
        TextMeshProUGUI hintText = AddText(hint, "DRAG ANYWHERE TO TURN THE CHEF", 16f, TextMutedColor, TextAlignmentOptions.Center, true);
        hintText.characterSpacing = 6f;
    }

    /// <summary>Colour, hat, face and body tabs, drawn as small ribbons.</summary>
    private void BuildTabs(Transform panel)
    {
        tabImages.Clear();
        tabTexts.Clear();

        float width = 196f;
        float height = 50f;
        float gap = 14f;
        int count = ChefCustomization.SlotLabels.Length + 1;
        float total = count * width + (count - 1) * gap;
        float startX = (ReferenceWidth - total) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            string label = i == ColourTab ? "COLOUR" : ChefCustomization.SlotLabels[i - 1];

            RectTransform tab = CreateRect("Tab_" + label, panel);
            SetTopLeft(tab, startX + i * (width + gap), TabsY, width, height);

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

    // ================================================================== badge tray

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

    /// <summary>Clears the tray and lays out the picks of the active tab in one row of eight.</summary>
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
        float width = Columns * BadgeSize + (Columns - 1) * BadgeGap;
        float startX = (ReferenceWidth - width) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            int column = i % Columns;
            int row = i / Columns;

            RectTransform badge = CreateRect("Badge" + i, gridRoot);
            SetTopLeft(
                badge,
                startX + column * (BadgeSize + BadgeGap),
                GridTop + row * BadgeRowPitch,
                BadgeSize,
                BadgeSize);
            badgeObjects.Add(badge.gameObject);

            RectTransform rim = CreateRect("Rim", badge);
            SetTopLeft(rim, -7f, -7f, BadgeSize + 14f, BadgeSize + 14f);
            AddImage(rim, rimSprite, Image.Type.Simple, false);

            RectTransform swatch = CreateRect("Swatch", badge);
            SetTopLeft(swatch, 4f, 4f, BadgeSize - 8f, BadgeSize - 8f);
            Button button = MakeButton(swatch, plateSprite, () => SelectEntry(index));

            Image plate = button.targetGraphic as Image;
            if (plate != null) plate.color = ColorForEntry(activeTab, i);

            RectTransform ring = CreateRect("Selected", badge);
            SetTopLeft(ring, -16f, -16f, BadgeSize + 32f, BadgeSize + 32f);
            Image ringImage = AddImage(ring, ringSprite, Image.Type.Simple, false);
            ringImage.gameObject.SetActive(false);
            badgeRings.Add(ringImage);

            string caption = CaptionForEntry(activeTab, i);
            if (string.IsNullOrEmpty(caption)) continue;

            RectTransform captionRect = CreateRect("Caption", badge);
            SetTopLeft(captionRect, -BadgeGap * 0.5f, BadgeSize + 14f, BadgeSize + BadgeGap, 22f);
            TextMeshProUGUI captionText = AddText(captionRect, caption, 15f, TextMutedColor, TextAlignmentOptions.Center, true);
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

        if (activeTab != ColourTab && index > 0) AchievementsTracker.ReportCosmeticPick();

        // Only the rings and the model change, so the tray itself can stay.
        RefreshDot();
        RefreshSelection();
        RefreshStage();
    }

    /// <summary>Rolls a whole new look: one random colour and one random item per slot.</summary>
    private void Randomize()
    {
        int colour = UnityEngine.Random.Range(0, ChefCustomization.Palette.Length);
        ChefCustomization.SaveColor(ChefCustomization.Palette[colour]);

        for (int slot = 0; slot < ChefCustomization.Items.Length; slot++)
        {
            int item = UnityEngine.Random.Range(0, ChefCustomization.Items[slot].Length);
            ChefCustomization.SaveItem((ChefCustomization.Slot)slot, item);
        }

        AchievementsTracker.ReportRandomize();
        Refresh();
    }

    private void Refresh()
    {
        RefreshDot();
        RefreshTabs();
        RebuildGrid();
        RefreshSelection();
        RefreshStage();
    }

    private void RefreshStage()
    {
        if (stage == null) return;

        stage.ApplyLook();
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

        subtitleLabel.text = activeTab == ColourTab
            ? "PICK A COLOUR"
            : "PICK YOUR " + ChefCustomization.SlotLabels[activeTab - 1];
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
        if (stage != null) stage.SetActive(visible);
        if (openButton != null) openButton.SetActive(!visible);
        panelRoot.SetActive(visible);
        BoardOpen = visible;

        if (visible) HideMenuCanvases();
        else ShowMenuCanvases();
    }

    /// <summary>
    /// The room is drawn by its own camera, so any overlay canvas of the menu would float on top
    /// of it. They are switched off while the board is open and brought back on the way out.
    /// </summary>
    private void HideMenuCanvases()
    {
        ShowMenuCanvases();

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null || canvas.gameObject == canvasRoot) continue;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            // Banners drawn above the board (the award toast) stay on screen.
            if (canvas.sortingOrder > SortingOrder) continue;
            if (!canvas.gameObject.activeSelf) continue;

            canvas.gameObject.SetActive(false);
            hiddenCanvases.Add(canvas.gameObject);
        }
    }

    private void ShowMenuCanvases()
    {
        for (int i = 0; i < hiddenCanvases.Count; i++)
        {
            if (hiddenCanvases[i] != null) hiddenCanvases[i].SetActive(true);
        }

        hiddenCanvases.Clear();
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
