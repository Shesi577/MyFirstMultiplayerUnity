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
        new[] { "NONE", "CHEF HAT", "CAP", "BEANIE", "BUCKET HAT", "BANDANA", "CROWN", "TOP HAT" },
        new[] { "NONE", "GLASSES", "MOUSTACHE", "SHADES", "BEARD", "MONOCLE", "EYE PATCH", "GOGGLES" },
        new[] { "NONE", "APRON", "BACKPACK", "BADGE", "SCARF", "SUSPENDERS", "TIE", "CAPE" },
    };

    /// <summary>Badge colours per item, so the board reads without imported icons.</summary>
    public static readonly Color[][] ItemColors =
    {
        new Color[]
        {
            Shade(46, 53, 100), Shade(240, 236, 226), Shade(86, 148, 232), Shade(226, 98, 42),
            Shade(222, 196, 140), Shade(196, 72, 60), Shade(255, 179, 64), Shade(40, 38, 54),
        },
        new Color[]
        {
            Shade(46, 53, 100), Shade(150, 118, 226), Shade(120, 86, 58), Shade(24, 26, 36),
            Shade(104, 70, 46), Shade(255, 179, 64), Shade(32, 30, 38), Shade(72, 172, 176),
        },
        new Color[]
        {
            Shade(46, 53, 100), Shade(52, 66, 118), Shade(72, 196, 200), Shade(255, 179, 64),
            Shade(196, 72, 60), Shade(58, 74, 132), Shade(150, 118, 226), Shade(176, 48, 58),
        },
    };

    /// <summary>Colours offered in the menu.</summary>
    public static readonly Color[] Palette =
    {
        Shade(255, 179, 64),
        Shade(238, 106, 72),
        Shade(226, 88, 138),
        Shade(150, 118, 226),
        Shade(86, 148, 232),
        Shade(72, 196, 200),
        Shade(120, 198, 108),
        Shade(240, 236, 226),
    };

    /// <summary>Opaque colour from 0-255 channels; keeps the tables short and type safe.</summary>
    private static Color Shade(int red, int green, int blue)
    {
        return new Color(red / 255f, green / 255f, blue / 255f, 1f);
    }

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
        string html = ColorUtility.ToHtmlStringRGB(color);
        PlayerPrefs.SetString(PrefsKey, html);
        PlayerPrefs.SetString(LegacyPrefsKey, html);
        SaveThrottled();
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
        SaveThrottled();
    }

    // The menu can fire one save per click; Unity flushes PlayerPrefs when the game closes anyway,
    // so writing to disk at most once per second is enough and keeps the clicking smooth.
    private static float lastSaveTime = -10f;

    private static void SaveThrottled()
    {
        float now = Time.unscaledTime;
        if (now - lastSaveTime < 1f) return;

        lastSaveTime = now;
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