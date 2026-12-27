using System;
using UnityEngine;

/// <summary>
/// The whole award shelf in one place: the catalogue, the saved progress and the unlock event
/// the toast listens to. Progress lives in PlayerPrefs as one integer per award, so a fresh
/// install starts at zero and a returning player keeps everything. Awards only ever go up -
/// a value is clamped to the target and never written back smaller.
/// </summary>
public static class Achievements
{
    /// <summary>One award: what to show and how much work it takes.</summary>
    public sealed class Entry
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Goal;
        public readonly int Target;

        public Entry(string id, string title, string goal, int target)
        {
            Id = id;
            Title = title;
            Goal = goal;
            Target = Mathf.Max(1, target);
        }
    }

    // ------------------------------------------------------------------ ids

    public const string FirstPlate = "first_plate";
    public const string LineCook = "line_cook";
    public const string HeadChef = "head_chef";
    public const string RushHour = "rush_hour";
    public const string ClosingTime = "closing_time";
    public const string QuickServe = "quick_serve";
    public const string FirstPurchase = "first_purchase";
    public const string BigKitchen = "big_kitchen";
    public const string Rearranger = "rearranger";
    public const string Moneybags = "moneybags";
    public const string DressedUp = "dressed_up";
    public const string FullOutfit = "full_outfit";
    public const string NewLook = "new_look";
    public const string FashionWeek = "fashion_week";
    public const string Clumsy = "clumsy";

    /// <summary>Catalogue in board order: kitchen work first, then style.</summary>
    public static readonly Entry[] All =
    {
        new Entry(FirstPlate, "FIRST PLATE", "DELIVER 1 PLATE", 1),
        new Entry(LineCook, "LINE COOK", "DELIVER 10 PLATES", 10),
        new Entry(HeadChef, "HEAD CHEF", "DELIVER 30 PLATES", 30),
        new Entry(RushHour, "RUSH HOUR", "4 PLATES IN ONE SHIFT", 4),
        new Entry(ClosingTime, "CLOSING TIME", "FINISH 5 SHIFTS", 5),
        new Entry(QuickServe, "QUICK SERVE", "PLATE WITH 20 S LEFT", 1),
        new Entry(FirstPurchase, "FIRST BUY", "BUY A COUNTER", 1),
        new Entry(BigKitchen, "BIG KITCHEN", "BUY 3 COUNTERS", 3),
        new Entry(Rearranger, "REARRANGER", "DRAG 5 COUNTERS", 5),
        new Entry(Moneybags, "MONEYBAGS", "HOLD 20 POINTS", 20),
        new Entry(DressedUp, "DRESSED UP", "WEAR A HAT", 1),
        new Entry(FullOutfit, "FULL OUTFIT", "HAT, FACE AND BODY", 1),
        new Entry(NewLook, "NEW LOOK", "PRESS RANDOM ONCE", 1),
        new Entry(FashionWeek, "FASHION WEEK", "PICK 10 PIECES", 10),
        new Entry(Clumsy, "CLUMSY", "DROP AN UNWANTED PLATE", 1),
    };

    /// <summary>Fired the moment an award fills up; the toast subscribes to this.</summary>
    public static event Action<Entry> OnUnlocked;

    private const string KeyPrefix = "Achievement.";

    // Disk flushes are throttled: a plate bumps three counters at once.
    private static float lastSaveTime = -10f;

    // ------------------------------------------------------------------ reading

    public static int TotalCount => All.Length;

    public static Entry GetEntry(int index)
    {
        if (index < 0 || index >= All.Length) return null;
        return All[index];
    }

    public static Entry Find(string id)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Id == id) return All[i];
        }

        return null;
    }

    /// <summary>Saved progress clamped to the target, so the board never shows 12 of 10.</summary>
    public static int GetProgress(string id)
    {
        Entry entry = Find(id);
        if (entry == null) return 0;

        return Mathf.Clamp(PlayerPrefs.GetInt(KeyPrefix + id, 0), 0, entry.Target);
    }

    public static bool IsUnlocked(string id)
    {
        Entry entry = Find(id);
        if (entry == null) return false;

        return PlayerPrefs.GetInt(KeyPrefix + id, 0) >= entry.Target;
    }

    public static int UnlockedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < All.Length; i++)
            {
                if (IsUnlocked(All[i].Id)) count++;
            }

            return count;
        }
    }

    /// <summary>0..1 across the whole shelf, used by the header bar of the board.</summary>
    public static float ShelfProgress
    {
        get
        {
            if (All.Length == 0) return 0f;
            return UnlockedCount / (float)All.Length;
        }
    }

    // ------------------------------------------------------------------ writing

    /// <summary>Adds to a counter award, e.g. one more delivered plate.</summary>
    public static void Add(string id, int amount)
    {
        if (amount <= 0) return;

        Entry entry = Find(id);
        if (entry == null) return;

        SetProgress(entry, GetProgress(id) + amount);
    }

    /// <summary>Marks a one-shot award as done, e.g. a plate dropped by mistake.</summary>
    public static void Unlock(string id)
    {
        Entry entry = Find(id);
        if (entry == null) return;

        SetProgress(entry, entry.Target);
    }

    /// <summary>Keeps the best value seen so far, used by "hold 20 points" and per-shift runs.</summary>
    public static void ReportMax(string id, int value)
    {
        Entry entry = Find(id);
        if (entry == null) return;

        SetProgress(entry, value);
    }

    /// <summary>Wipes every award; only the debug menu uses this.</summary>
    public static void ResetAll()
    {
        for (int i = 0; i < All.Length; i++)
        {
            PlayerPrefs.DeleteKey(KeyPrefix + All[i].Id);
        }

        PlayerPrefs.Save();
    }

    private static void SetProgress(Entry entry, int value)
    {
        int previous = GetProgress(entry.Id);
        int clamped = Mathf.Clamp(value, 0, entry.Target);
        if (clamped == previous) return;

        PlayerPrefs.SetInt(KeyPrefix + entry.Id, clamped);

        // Unity flushes PlayerPrefs on quit, so a burst of unlocks needs no disk write per step.
        float now = Time.unscaledTime;
        if (now - lastSaveTime >= 1f)
        {
            lastSaveTime = now;
            PlayerPrefs.Save();
        }

        // The event fires on the frame the award fills up, never again on later updates.
        if (previous < entry.Target && clamped >= entry.Target)
        {
            OnUnlocked?.Invoke(entry);
        }
    }

    // ------------------------------------------------------------------ outfit checks

    /// <summary>
    /// Turns the look saved by <see cref="ChefCustomization"/> into the two fashion awards.
    /// Cheap enough to call on every pick and once on scene load.
    /// </summary>
    public static void EvaluateOutfit()
    {
        bool hat = ChefCustomization.GetItem(ChefCustomization.Slot.Hat) > 0;
        bool face = ChefCustomization.GetItem(ChefCustomization.Slot.Face) > 0;
        bool body = ChefCustomization.GetItem(ChefCustomization.Slot.Body) > 0;

        if (hat || face || body) Unlock(DressedUp);
        if (hat && face && body) Unlock(FullOutfit);
    }
}
