using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button exitButton;

    private Sprite playRibbon;
    private Sprite exitRibbon;

    private void Awake()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(() => { Loader.Load(Loader.Scene.GameScene); });
        }

        if (exitButton != null)
        {
            exitButton.onClick.AddListener(() => { Application.Quit(); });
        }
    }

    private void Start()
    {
        // The scene ships with plain Unity buttons, so the PEAK ribbons are made here.
        playRibbon = PeakUiStyle.CreateRibbonSprite(192, 64, 22, PeakUiStyle.Accent, PeakUiStyle.AccentShade);
        exitRibbon = PeakUiStyle.CreateRibbonSprite(192, 64, 22, PeakUiStyle.Danger, PeakUiStyle.DangerShade);

        StyleButton(playButton, playRibbon, "PLAY");
        StyleButton(exitButton, exitRibbon, "EXIT");
    }

    private void OnDestroy()
    {
        DestroySprite(playRibbon);
        DestroySprite(exitRibbon);
    }

    /// <summary>Swaps the stock Unity button look for a PEAK ribbon with cream capital letters.</summary>
    private static void StyleButton(Button button, Sprite sprite, string label)
    {
        if (button == null || sprite == null) return;

        Image image = button.targetGraphic as Image;
        if (image == null) image = button.GetComponent<Image>();

        if (image != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 1f;
            button.targetGraphic = image;
        }

        TextMeshProUGUI caption = button.GetComponentInChildren<TextMeshProUGUI>();
        if (caption == null) return;

        caption.text = label;
        caption.color = PeakUiStyle.InkOnAccent;
        caption.fontStyle = FontStyles.Bold;
        caption.fontSize = 30f;
        caption.characterSpacing = 8f;
        caption.alignment = TextAlignmentOptions.Center;
    }

    private static void DestroySprite(Sprite sprite)
    {
        if (sprite == null) return;

        Texture2D texture = sprite.texture;
        Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
