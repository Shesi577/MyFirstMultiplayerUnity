using System;
using UnityEngine;

/// <summary>
/// Stores the chef colour picked in the main menu and applies it to the player model.
/// </summary>
public static class ChefCustomization
{
    public const string PrefsKey = "Chef.Color";

    // Earlier versions stored the colour under this key, keep reading it as a fallback.
    private const string LegacyPrefsKey = "CounterManagement.ChefColor";

    /// <summary>Colours offered in the menu.</summary>
    public static readonly Color[] Palette =
    {
        new Color32(255, 179, 64, 255),
        new Color32(238, 106, 72, 255),
        new Color32(226, 88, 138, 255),
        new Color32(150, 118, 226, 255),
        new Color32(86, 148, 232, 255),
        new Color32(72, 196, 200, 255),
        new Color32(120, 198, 108, 255),
        new Color32(240, 236, 226, 255),
    };

    public static bool TryGetColor(out Color color)
    {
        color = Color.white;

        string html = PlayerPrefs.GetString(PrefsKey, string.Empty);
        if (string.IsNullOrEmpty(html)) html = PlayerPrefs.GetString(LegacyPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(html)) return false;

        return ColorUtility.TryParseHtmlString("#" + html, out color);
    }

    public static void SaveColor(Color color)
    {
        PlayerPrefs.SetString(PrefsKey, ColorUtility.ToHtmlStringRGB(color));
        PlayerPrefs.SetString(LegacyPrefsKey, ColorUtility.ToHtmlStringRGB(color));
        PlayerPrefs.Save();
    }

    /// <summary>Tints the body and the head of the chef, leaving eyes and particle effects alone.</summary>
    public static void ApplyTo(GameObject root)
    {
        if (root == null) return;
        if (!TryGetColor(out Color color)) return;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null) continue;
            if (renderer is ParticleSystemRenderer) continue;
            if (renderer.gameObject.name.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            Material material = renderer.material;
            if (material == null) continue;

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }
    }
}
