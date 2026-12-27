using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Award shelf of the main menu, built like the PEAK boards: a dashed navy panel, a wide progress
/// bar under the title and one card per award with its goal and progress. Cards light up in orange
/// once the award is done. It bootstraps itself on the menu scene and opens from the gold ribbon in
/// the bottom left corner, opposite the dress up ribbon.
/// </summary>
public class AchievementsUI : MonoBehaviour
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    private const float PanelWidth = 960f;
    private const float PanelHeight = 900f;

    private const float CardWidth = 292f;
    private const float CardHeight = 118f;
    private const float CardGapX = 16f;
    private const float CardPitchY = 132f;
    private const float CardsTop = 148f;
    private const int Columns = 3;

    private static readonly Color Accent = new Color32(226, 98, 42, 255);
    private static readonly Color AccentShade = new Color32(178, 66, 24, 255);
    private static readonly Color DangerFill = new Color32(192, 57, 43, 255);
    private static readonly Color DangerShade = new Color32(140, 38, 30, 255);
    private static readonly Color TextMain = new Color32(247, 238, 220, 255);
    private static readonly Color TextMuted = new Color32(206, 196, 178, 255);
    private static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    private static readonly Color PanelBorder = new Color32(242, 227, 198, 255);
    private static readonly Color CardFill = new Color32(36, 42, 82, 255);
    private static readonly Color CardBorder = new Color32(242, 227, 198, 90);
    private static readonly Color CardFillDone = new Color32(58, 52, 46, 255);
    private static readonly Color Gold = new Color32(255, 179, 64, 255);
    private static readonly Color BarTrack = new Color32(16, 19, 44, 255);

    private static AchievementsUI instance;

    private GameObject canvasRoot;
    private GameObject panelRoot;
    private GameObject openButton;
    private RectTransform gridRoot;
    private RectTransform headerBarFill;
    private TextMeshProUGUI subtitleLabel;

    private readonly List<GameObject> cardObjects = new List<GameObject>();
    private readonly List<Texture> ownedTextures = new List<Texture>();

    private Sprite panelSprite;
    private Sprite ribbonSprite;
    private Sprite backRibbonSprite;
    private Sprite cardSprite;
    private Sprite cardDoneSprite;
    private Sprite plateSprite;
    private Sprite barSprite;
    private Sprite barFillSprite;

    /// <summary>True while the board covers the screen; the dress up ribbon hides itself then.</summary>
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
        if (FindFirstObjectByType<AchievementsUI>() != null) return;
        // Only the main menu gets the shelf; the kitchen is busy with plates.
        if (FindFirstObjectByType<MainMenuUI>() == null) return;

        GameObject holder = new GameObject("AchievementsUI");
        holder.AddComponent<AchievementsUI>();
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
        // Two boards never share the screen: the other ribbon disappears while this one is open,
        // and the chef board wins if both try to open on the same frame.
        if (ChefCustomizationUI.BoardOpen && BoardOpen) SetPanelVisible(false);

        if (openButton == null) return;

        bool show = !BoardOpen && !ChefCustomizationUI.BoardOpen;
        if (openButton.activeSelf != show) openButton.SetActive(show);
    }

    private void OnDestroy()
    {
        for (int i = 0; i < ownedTextures.Count; i++)
        {
            if (ownedTextures[i] != null) Destroy(ownedTextures[i]);
        }

        ownedTextures.Clear();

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
            "AchievementsCanvas",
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

        panelSprite = Track(PeakUiStyle.CreateDashedSprite(192, 28, PanelFill, PanelBorder, 4, 20, true));
        ribbonSprite = Track(PeakUiStyle.CreateRibbonSprite(128, 44, 18, Accent, AccentShade));
        backRibbonSprite = Track(PeakUiStyle.CreateRibbonSprite(128, 44, 18, DangerFill, DangerShade));
        cardSprite = Track(PeakUiStyle.CreateRoundedSprite(96, 22, CardFill, CardBorder, 3, true));
        cardDoneSprite = Track(PeakUiStyle.CreateRoundedSprite(96, 22, CardFillDone, Accent, 3, true));
        plateSprite = Track(PeakUiStyle.CreateRoundedSprite(96, 48, Color.white, Color.white, 0, false));
        barSprite = Track(PeakUiStyle.CreateRoundedSprite(32, 14, BarTrack, BarTrack, 0, false));
        barFillSprite = Track(PeakUiStyle.CreateRoundedSprite(32, 14, Accent, Accent, 0, false));

        BuildOpenButton(root);
        BuildPanel(root);

        Refresh();
        SetPanelVisible(false);
    }

    /// <summary>Gold ribbon in the bottom left corner that opens the shelf.</summary>
    private void BuildOpenButton(Transform root)
    {
        RectTransform rect = CreateRect("AwardsButton", root);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(32f, 32f);
        rect.sizeDelta = new Vector2(300f, 84f);

        MakeButton(rect, ribbonSprite, () => SetPanelVisible(true));
        openButton = rect.gameObject;

        RectTransform dot = CreateRect("Dot", rect);
        SetTopLeft(dot, 34f, 22f, 40f, 40f);
        Image dotImage = AddImage(dot, plateSprite, Image.Type.Simple, false);
        dotImage.color = Gold;

        RectTransform label = CreateRect("Label", rect);
        SetTopLeft(label, 88f, 10f, 200f, 64f);
        TextMeshProUGUI text = AddText(label, "AWARDS", 30f, TextMain, TextAlignmentOptions.Left, true);
        text.characterSpacing = 4f;
    }

    private void BuildPanel(Transform root)
    {
        RectTransform holder = CreateRect("AwardsPanelRoot", root);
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
        SetTopLeft(title, 0f, 14f, PanelWidth, 60f);
        TextMeshProUGUI titleText = AddText(title, "AWARDS", 50f, TextMain, TextAlignmentOptions.Center, true);
        titleText.characterSpacing = 10f;

        RectTransform subtitle = CreateRect("Subtitle", panel);
        SetTopLeft(subtitle, 0f, 76f, PanelWidth, 24f);
        subtitleLabel = AddText(subtitle, string.Empty, 18f, TextMuted, TextAlignmentOptions.Center, true);
        subtitleLabel.characterSpacing = 6f;

        RectTransform bar = CreateRect("HeaderBar", panel);
        SetTopLeft(bar, (PanelWidth - 560f) * 0.5f, 108f, 560f, 16f);
        AddImage(bar, barSprite, Image.Type.Sliced, false);

        RectTransform barFill = CreateRect("Fill", bar);
        SetTopLeft(barFill, 3f, 3f, 0f, 10f);
        Image fillImage = AddImage(barFill, barFillSprite, Image.Type.Sliced, false);
        fillImage.color = Gold;
        headerBarFill = barFill;

        gridRoot = CreateRect("Grid", panel);
        SetTopLeft(gridRoot, 0f, 0f, PanelWidth, PanelHeight);

        RectTransform back = CreateRect("BackButton", panel);
        SetTopLeft(back, (PanelWidth - 220f) * 0.5f, 820f, 220f, 56f);
        MakeButton(back, backRibbonSprite, () => SetPanelVisible(false));

        RectTransform backLabel = CreateRect("Label", back);
        Stretch(backLabel);
        TextMeshProUGUI backText = AddText(backLabel, "BACK", 24f, TextMain, TextAlignmentOptions.Center, true);
        backText.characterSpacing = 8f;
    }

    // ================================================================== cards

    private void Refresh()
    {
        int unlocked = Achievements.UnlockedCount;
        int total = Achievements.TotalCount;

        if (subtitleLabel != null) subtitleLabel.text = unlocked + " OF " + total + " UNLOCKED";

        if (headerBarFill != null)
        {
            float width = 554f * (total > 0 ? unlocked / (float)total : 0f);
            headerBarFill.sizeDelta = new Vector2(width, 10f);
        }

        if (gridRoot == null) return;

        for (int i = 0; i < cardObjects.Count; i++)
        {
            if (cardObjects[i] != null) Destroy(cardObjects[i]);
        }

        cardObjects.Clear();

        float totalWidth = Columns * CardWidth + (Columns - 1) * CardGapX;
        float startX = (PanelWidth - totalWidth) * 0.5f;

        for (int i = 0; i < Achievements.TotalCount; i++)
        {
            Achievements.Entry entry = Achievements.GetEntry(i);
            if (entry == null) continue;

            int column = i % Columns;
            int row = i / Columns;

            RectTransform card = CreateRect("Award_" + entry.Id, gridRoot);
            SetTopLeft(
                card,
                startX + column * (CardWidth + CardGapX),
                CardsTop + row * CardPitchY,
                CardWidth,
                CardHeight);
            cardObjects.Add(card.gameObject);

            bool done = Achievements.IsUnlocked(entry.Id);
            AddImage(card, done ? cardDoneSprite : cardSprite, Image.Type.Sliced, true);

            RectTransform dot = CreateRect("Dot", card);
            SetTopLeft(dot, 14f, 14f, 34f, 34f);
            Image dotImage = AddImage(dot, plateSprite, Image.Type.Simple, false);
            dotImage.color = done ? Gold : new Color32(60, 68, 120, 255);

            RectTransform titleRect = CreateRect("Title", card);
            SetTopLeft(titleRect, 58f, 12f, 220f, 24f);
            TextMeshProUGUI titleText = AddText(titleRect, entry.Title, 19f, done ? Accent : TextMain, TextAlignmentOptions.Left, true);
            titleText.characterSpacing = 2f;

            RectTransform goalRect = CreateRect("Goal", card);
            SetTopLeft(goalRect, 58f, 36f, 224f, 20f);
            AddText(goalRect, entry.Goal, 14f, TextMuted, TextAlignmentOptions.Left, false);

            int progress = Achievements.GetProgress(entry.Id);
            float normalized = Mathf.Clamp01(progress / (float)entry.Target);

            RectTransform track = CreateRect("Track", card);
            SetTopLeft(track, 14f, 88f, 264f, 14f);
            AddImage(track, barSprite, Image.Type.Sliced, false);

            RectTransform fill = CreateRect("Fill", track);
            SetTopLeft(fill, 2f, 2f, Mathf.Max(0f, 260f * normalized), 10f);
            Image fillImage = AddImage(fill, barFillSprite, Image.Type.Sliced, false);
            fillImage.color = done ? Gold : Accent;

            RectTransform valueRect = CreateRect("Value", card);
            SetTopLeft(valueRect, 14f, 64f, 264f, 20f);
            string value = entry.Target <= 1
                ? (done ? "DONE" : "LOCKED")
                : progress + " / " + entry.Target;
            AddText(valueRect, value, 15f, done ? Gold : TextMuted, TextAlignmentOptions.Right, true);
        }
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null) return;

        if (visible) Refresh();
        if (openButton != null) openButton.SetActive(!visible);
        panelRoot.SetActive(visible);
        BoardOpen = visible;
    }

    // ================================================================== ui helpers

    private Sprite Track(Sprite sprite)
    {
        if (sprite != null && sprite.texture != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }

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
}
