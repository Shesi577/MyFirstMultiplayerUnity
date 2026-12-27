using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// The career between shifts: banked points, the current round, the score of the running shift
/// and the kitchen the player has built so far. Points, the round number and the bought counters
/// live in PlayerPrefs, so closing the game keeps the progress and the next round starts in the
/// kitchen the player upgraded. Score itself is per shift and only lives in memory.
/// </summary>
public static class KitchenProgress
{
    private const string PointsKey = "Kitchen.Points";
    private const string RoundKey = "Kitchen.Round";
    private const string LayoutKey = "Kitchen.Layout";

    /// <summary>Recipe tiers the kitchen can reach; every bought counter unlocks one more.</summary>
    public const int MaxRecipeTier = 4;

    /// <summary>One bought counter: what it is, which copy it is and where it stands.</summary>
    public sealed class PlacedCounter
    {
        public string Label;
        public int Slot;
        public Vector3 Position;

        public PlacedCounter(string label, int slot, Vector3 position)
        {
            Label = label;
            Slot = slot;
            Position = position;
        }
    }

    private static int score;

    // Recipe tier is read on every shop refresh; it only changes when the layout does.
    private static int cachedTier = -1;

    // PlayerPrefs writes to disk are throttled: a shift earns points on every delivery.
    private static float lastSaveTime = -10f;

    // ------------------------------------------------------------------ career

    public static int Points => Mathf.Max(0, PlayerPrefs.GetInt(PointsKey, 0));

    public static int Round => Mathf.Max(1, PlayerPrefs.GetInt(RoundKey, 1));

    /// <summary>Points earned in the running shift; the round is cleared once it reaches the target.</summary>
    public static int Score => score;

    public static int Target => TargetForRound(Round);

    public static float ScoreNormalized => Mathf.Clamp01(score / (float)Mathf.Max(1, Target));

    public static bool RoundCleared => score >= Target;

    /// <summary>Each round is a little longer, so the higher targets stay reachable.</summary>
    public static int ShiftSeconds => Mathf.Min(95, 30 + 7 * (Round - 1));

    /// <summary>Points needed inside one shift; the first round is two cheap plates.</summary>
    public static int TargetForRound(int round)
    {
        return 8 + 7 * Mathf.Max(0, round - 1);
    }

    /// <summary>
    /// Recipe tier the kitchen can serve: the base burger plus one tier per distinct station the
    /// player bought, so upgrading the kitchen is what unlocks the better paid recipes.
    /// </summary>
    public static int RecipeTier
    {
        get
        {
            if (cachedTier >= 0) return cachedTier;

            List<PlacedCounter> layout = LoadLayout();
            HashSet<string> stations = new HashSet<string>();

            for (int i = 0; i < layout.Count; i++)
            {
                PlacedCounter counter = layout[i];
                if (counter == null || string.IsNullOrEmpty(counter.Label)) continue;
                // Only real stations count: a spare table or a bin never unlocks a recipe.
                if (!UnlocksRecipes(counter.Label)) continue;
                stations.Add(counter.Label);
            }

            cachedTier = Mathf.Clamp(1 + stations.Count, 1, MaxRecipeTier);
            return cachedTier;
        }
    }

    // snapshot of the shift that just ended, read by the game over card
    public static bool LastRoundCleared { get; private set; }
    public static int LastRoundScore { get; private set; }
    public static int LastRoundTarget { get; private set; }
    public static int LastRoundNumber { get; private set; }
    public static int LastRoundBonus { get; private set; }
    private static bool roundFinished;

    // ------------------------------------------------------------------ writing

    public static void SetPoints(int value)
    {
        PlayerPrefs.SetInt(PointsKey, Mathf.Max(0, value));
        SaveThrottled();
    }

    /// <summary>
    /// Unity already flushes PlayerPrefs when the game closes, so writing to disk on every single
    /// delivery is wasted work. At most one flush per second keeps the data safe and the frame free.
    /// </summary>
    private static void SaveThrottled()
    {
        float now = Time.unscaledTime;
        if (now - lastSaveTime < 1f) return;

        lastSaveTime = now;
        PlayerPrefs.Save();
    }

    /// <summary>First launch: hand the player the starting purse so the shop is usable.</summary>
    public static void EnsureStartingPoints(int startingPoints)
    {
        if (PlayerPrefs.HasKey(PointsKey)) return;

        SetPoints(Mathf.Max(0, startingPoints));
    }

    public static void AddScore(int amount)
    {
        if (amount <= 0) return;

        score += amount;
    }

    /// <summary>Called when a shift starts, so the old score never leaks into the new round.</summary>
    public static void ResetScore()
    {
        score = 0;
        roundFinished = false;
    }

    /// <summary>
    /// Closes the shift: stores the result, banks the clear bonus and moves on to the next round.
    /// Safe to call twice - the second call is ignored, so the UI cannot double advance.
    /// </summary>
    public static void FinishRound()
    {
        if (roundFinished) return;
        roundFinished = true;

        LastRoundNumber = Round;
        LastRoundTarget = Target;
        LastRoundScore = score;
        LastRoundCleared = score >= Target;
        LastRoundBonus = LastRoundCleared ? Mathf.Max(1, Target / 2) : 0;

        if (!LastRoundCleared) return;

        SetPoints(Points + LastRoundBonus);
        PlayerPrefs.SetInt(RoundKey, Round + 1);
        lastSaveTime = -10f;
        PlayerPrefs.Save();
    }

    private static bool UnlocksRecipes(string label)
    {
        return label == "CONTAINER"
            || label == "CUTTING"
            || label == "STOVE"
            || label == "PLATES"
            || label == "DELIVERY";
    }

    /// <summary>Wipes the career and the kitchen; used by the panel's debug reset.</summary>
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(PointsKey);
        PlayerPrefs.DeleteKey(RoundKey);
        PlayerPrefs.DeleteKey(LayoutKey);
        PlayerPrefs.Save();

        score = 0;
        roundFinished = false;
        cachedTier = -1;
    }

    // ------------------------------------------------------------------ kitchen layout

    /// <summary>Bought counters as "LABEL:slot:x:z" entries in one pref.</summary>
    public static List<PlacedCounter> LoadLayout()
    {
        List<PlacedCounter> result = new List<PlacedCounter>();

        string raw = PlayerPrefs.GetString(LayoutKey, string.Empty);
        if (string.IsNullOrEmpty(raw)) return result;

        string[] entries = raw.Split(';');
        for (int i = 0; i < entries.Length; i++)
        {
            string entry = entries[i];
            if (string.IsNullOrEmpty(entry)) continue;

            string[] parts = entry.Split(':');
            if (parts.Length != 4) continue;

            int slot;
            float x;
            float z;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out slot)) continue;
            if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) continue;
            if (!float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;

            result.Add(new PlacedCounter(parts[0], slot, new Vector3(x, 0f, z)));
        }

        return result;
    }

    public static void SaveLayout(List<PlacedCounter> layout)
    {
        if (layout == null || layout.Count == 0)
        {
            PlayerPrefs.DeleteKey(LayoutKey);
            cachedTier = -1;
            SaveThrottled();
            return;
        }

        string raw = string.Empty;
        for (int i = 0; i < layout.Count; i++)
        {
            PlacedCounter counter = layout[i];
            if (counter == null || string.IsNullOrEmpty(counter.Label)) continue;

            string entry = counter.Label
                + ":" + counter.Slot.ToString(CultureInfo.InvariantCulture)
                + ":" + counter.Position.x.ToString("0.###", CultureInfo.InvariantCulture)
                + ":" + counter.Position.z.ToString("0.###", CultureInfo.InvariantCulture);

            raw = string.IsNullOrEmpty(raw) ? entry : raw + ";" + entry;
        }

        PlayerPrefs.SetString(LayoutKey, raw);
        cachedTier = -1;
        SaveThrottled();
    }

    /// <summary>Next free copy number of a label, so two stoves keep their own positions.</summary>
    public static int NextSlot(List<PlacedCounter> layout, string label)
    {
        int slot = 0;
        if (layout == null) return slot;

        for (int i = 0; i < layout.Count; i++)
        {
            if (layout[i] == null || layout[i].Label != label) continue;
            slot = Mathf.Max(slot, layout[i].Slot + 1);
        }

        return slot;
    }
}
