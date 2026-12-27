using System;
using UnityEngine;

/// <summary>
/// Stores the chef look picked in the main menu and applies it to the player model.
/// Colours live in one string pref, the worn items in one int pref per slot.
/// </summary>
public static class ChefCustomization
{
    public const string PrefsKey = "Chef.Color";

    // Earlier versions stored the colour under this key, keep reading it as a fallback.
    private const string LegacyPrefsKey = "CounterManagement.ChefColor";

    /// <summary>Dress up tabs, in the order the menu shows them.</summary>
    public enum Slot
    {
        Hat = 0,
        Face = 1,
        Body = 2,
    }

    public static readonly string[] SlotLabels = { "HAT", "FACE", "BODY" };

    private static readonly string[] SlotPrefsKeys = { "Chef.Hat", "Chef.Face", "Chef.Body" };

    /// <summary>Items offered per slot. Index 0 is always "nothing".</summary>
    public static readonly string[][] Items =
    {
        new[] { "NONE", "CHEF HAT", "CAP", "BEANIE" },
        new[] { "NONE", "GLASSES", "MOUSTACHE", "SHADES" },
        new[] { "NONE", "APRON", "BACKPACK", "BADGE" },
    };

    /// <summary>Badge colours per item, so the board reads without imported icons.</summary>
    public static readonly Color[][] ItemColors =
    {
        new Color[]
        {
            new Color32(46, 53, 100, 255),
            new Color32(240, 236, 226, 255),
            new Color32(86, 148, 232, 255),
            new Color32(226, 98, 42, 255),
        },
        new Color[]
        {
            new Color32(46, 53, 100, 255),
            new Color32(150, 118, 226, 255),
            new Color32(120, 86, 58, 255),
            new Color32(24, 26, 36, 255),
        },
        new Color[]
        {
            new Color32(46, 53, 100, 255),
            new Color32(52, 66, 118, 255),
            new Color32(72, 196, 200, 255),
            new Color32(255, 179, 64, 255),
        },
    };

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

    // ------------------------------------------------------------------ colour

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

    // ------------------------------------------------------------------ items

    /// <summary>Item saved for a slot, clamped so a stale pref can never index past the list.</summary>
    public static int GetItem(Slot slot)
    {
        int max = Items[(int)slot].Length - 1;
        return Mathf.Clamp(PlayerPrefs.GetInt(SlotPrefsKeys[(int)slot], 0), 0, max);
    }

    public static void SaveItem(Slot slot, int index)
    {
        int max = Items[(int)slot].Length - 1;
        PlayerPrefs.SetInt(SlotPrefsKeys[(int)slot], Mathf.Clamp(index, 0, max));
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ application

    /// <summary>Tints the body and the head of the chef, then hangs the chosen items on it.</summary>
    public static void ApplyTo(GameObject root)
    {
        if (root == null) return;

        if (TryGetColor(out Color color)) Tint(root, color);

        // Cosmetics are built after the tint, otherwise the hat would take the body colour.
        PlayerCosmetics.Apply(root);
    }

    private static void Tint(GameObject root, Color color)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null) continue;
            if (renderer is ParticleSystemRenderer) continue;
            if (renderer.gameObject.name.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (PlayerCosmetics.IsCosmetic(renderer.transform)) continue;

            Material material = renderer.material;
            if (material == null) continue;

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }
    }
}
