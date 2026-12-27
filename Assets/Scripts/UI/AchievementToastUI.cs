using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Small banner that drops out of the top edge of the screen whenever an award fills up.
/// It lives across scenes with a canvas of its own, so a plate delivered in the kitchen and a
/// hat picked in the menu both announce themselves the same way.
/// </summary>
public class AchievementToastUI : MonoBehaviour
{
    private const string HolderName = "AchievementToastUI";
    private const float CardWidth = 460f;
    private const float CardHeight = 110f;
    private const float ShownY = -28f;
    private const float HiddenY = -150f;
    private const float SlideTime = 0.25f;
    private const float HoldTime = 2.6f;

    private static readonly Color Accent = new Color32(226, 98, 42, 255);
    private static readonly Color AccentShade = new Color32(178, 66, 24, 255);
    private static readonly Color Ink = new Color32(247, 238, 220, 255);
    private static readonly Color InkMuted = new Color32(206, 196, 178, 255);
    private static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    private static readonly Color PanelInk = new Color32(242, 227, 198, 255);
    private static readonly Color Gold = new Color32(255, 179, 64, 255);

    private static AchievementToastUI instance;

    private readonly Queue<Achievements.Entry> pending = new Queue<Achievements.Entry>();
    private readonly List<Texture> ownedTextures = new List<Texture>();

    private GameObject canvasRoot;
    private CanvasGroup group;
    private RectTransform card;
    private TextMeshProUGUI titleLabel;
    private Sprite panelSprite;
    private Sprite ribbonSprite;
    private Sprite dotSprite;
    private Coroutine routine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Achievements.OnUnlocked -= Achievements_OnUnlocked;
        Achievements.OnUnlocked += Achievements_OnUnlocked;

        SceneManager.sceneLoaded -= EnsureExists_SceneLoaded;
        SceneManager.sceneLoaded += EnsureExists_SceneLoaded;
        CreateIfMissing();
    }

    private static void EnsureExists_SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CreateIfMissing();
    }

    /// <summary>Rebuilds the banner if a scene change took the previous holder with it.</summary>
    private static void CreateIfMissing()
    {
        if (FindFirstObjectByType<AchievementToastUI>() != null) return;

        GameObject holder = new GameObject(HolderName);
        holder.AddComponent<AchievementToastUI>();
        DontDestroyOnLoad(holder);
    }

    private static void Achievements_OnUnlocked(Achievements.Entry entry)
    {
        if (instance == null || entry == null) return;

        instance.pending.Enqueue(entry);
        if (instance.group != null && instance.routine == null)
        {
            instance.routine = instance.StartCoroutine(instance.ShowQueue());
        }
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
        HideImmediate();

        // Awards that filled up before the canvas existed still get their banner.
        if (pending.Count > 0 && routine == null) routine = StartCoroutine(ShowQueue());
    }

    private void OnDestroy()
    {
        if (instance != this) return;

        instance = null;
        for (int i = 0; i < ownedTextures.Count; i++)
        {
            if (ownedTextures[i] != null) Destroy(ownedTextures[i]);
        }

        ownedTextures.Clear();
        if (canvasRoot != null) Destroy(canvasRoot);
    }

    // ------------------------------------------------------------------ interface

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject(
            "AchievementToastCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // The banner must never eat clicks meant for the game or the menu below it.
        GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
        if (raycaster != null) raycaster.enabled = false;

        canvasRoot = canvasObject;
        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        panelSprite = Track(PeakUiStyle.CreateDashedSprite(192, 28, PanelFill, PanelInk, 4, 20, true));
        ribbonSprite = Track(PeakUiStyle.CreateRibbonSprite(128, 44, 18, Accent, AccentShade));
        dotSprite = Track(PeakUiStyle.CreateRoundedSprite(96, 48, Gold, Gold, 0, false));

        card = CreateRect("Card", canvasObject.transform);
        card.anchorMin = new Vector2(0.5f, 1f);
        card.anchorMax = new Vector2(0.5f, 1f);
        card.pivot = new Vector2(0.5f, 1f);
        card.sizeDelta = new Vector2(CardWidth, CardHeight);

        Image background = card.gameObject.AddComponent<Image>();
        background.sprite = panelSprite;
        background.type = Image.Type.Sliced;
        background.raycastTarget = false;
        background.pixelsPerUnitMultiplier = 1f;

        RectTransform tab = CreateRect("Tab", card);
        SetTopLeft(tab, -6f, 0f, 132f, CardHeight);
        Image tabImage = tab.gameObject.AddComponent<Image>();
        tabImage.sprite = ribbonSprite;
        tabImage.type = Image.Type.Sliced;
        tabImage.raycastTarget = false;
        tabImage.pixelsPerUnitMultiplier = 1f;

        RectTransform tabLabel = CreateRect("Label", tab);
        Stretch(tabLabel);
        TextMeshProUGUI tabText = AddText(tabLabel, "NEW!", 24f, Ink, TextAlignmentOptions.Center, true);
        tabText.characterSpacing = 4f;

        RectTransform dot = CreateRect("Dot", card);
        SetTopLeft(dot, 142f, 34f, 42f, 42f);
        Image dotImage = dot.gameObject.AddComponent<Image>();
        dotImage.sprite = dotSprite;
        dotImage.raycastTarget = false;
        dotImage.pixelsPerUnitMultiplier = 1f;

        RectTransform caption = CreateRect("Caption", card);
        SetTopLeft(caption, 196f, 22f, 246f, 22f);
        TextMeshProUGUI captionText = AddText(caption, "AWARD UNLOCKED", 16f, InkMuted, TextAlignmentOptions.Left, true);
        captionText.characterSpacing = 6f;

        RectTransform title = CreateRect("Title", card);
        SetTopLeft(title, 194f, 46f, 250f, 46f);
        titleLabel = AddText(title, string.Empty, 34f, Accent, TextAlignmentOptions.Left, true);
        titleLabel.characterSpacing = 3f;
    }

    // ------------------------------------------------------------------ animation

    private IEnumerator ShowQueue()
    {
        while (pending.Count > 0)
        {
            Achievements.Entry entry = pending.Dequeue();
            if (entry != null && titleLabel != null) titleLabel.text = entry.Title;

            yield return Slide(HiddenY, ShownY, 0f, 1f, SlideTime);
            yield return WaitUnscaled(HoldTime);
            yield return Slide(ShownY, HiddenY, 1f, 0f, SlideTime);
        }

        routine = null;
    }

    private IEnumerator Slide(float fromY, float toY, float fromAlpha, float toAlpha, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            // Ease out, so the banner settles instead of stopping dead.
            float eased = 1f - (1f - t) * (1f - t);

            card.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, toY, eased));
            group.alpha = Mathf.Lerp(fromAlpha, toAlpha, eased);
            yield return null;
        }

        card.anchoredPosition = new Vector2(0f, toY);
        group.alpha = toAlpha;
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        float time = 0f;
        while (time < seconds)
        {
            time += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void HideImmediate()
    {
        if (group != null) group.alpha = 0f;
        if (card != null) card.anchoredPosition = new Vector2(0f, HiddenY);
    }

    // ------------------------------------------------------------------ plumbing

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

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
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
}
