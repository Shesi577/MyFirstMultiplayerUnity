using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Feeds the award shelf with what happens in the kitchen. It lives across scenes, watches the
/// delivery and game managers, and re-binds itself whenever a new game scene starts a fresh pair
/// of managers. Everything else (points, purchases, drags, cosmetics) calls the static helpers
/// below, so no other script needs a reference to this object.
/// </summary>
public class AchievementsTracker : MonoBehaviour
{
    private const string HolderName = "AchievementsTracker";

    private DeliveryManager delivery;
    private KitchenGameManager gameManager;

    // Plates delivered inside the current shift, used by the RUSH HOUR award.
    private int shiftDeliveries;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= EnsureExists_SceneLoaded;
        SceneManager.sceneLoaded += EnsureExists_SceneLoaded;
        CreateIfMissing();
    }

    private static void EnsureExists_SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CreateIfMissing();
    }

    /// <summary>Keeps the tracker alive even when a scene change wipes the holder object.</summary>
    private static void CreateIfMissing()
    {
        if (FindFirstObjectByType<AchievementsTracker>() != null) return;

        GameObject holder = new GameObject(HolderName);
        holder.AddComponent<AchievementsTracker>();
        DontDestroyOnLoad(holder);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded -= SceneManager_SceneLoaded;
        SceneManager.sceneLoaded += SceneManager_SceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneManager_SceneLoaded;
        Unbind();
    }

    private static void SceneManager_SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // A saved outfit is already an award even if the board is never opened.
        Achievements.EvaluateOutfit();
    }

    private void Update()
    {
        // The managers are created by their own scenes, so bind by polling instead of by wiring.
        if (delivery != DeliveryManager.Instance)
        {
            UnbindDelivery();
            delivery = DeliveryManager.Instance;
            if (delivery != null)
            {
                delivery.OnDeliverySuccess += Delivery_OnDeliverySuccess;
                delivery.OnDeliveryFailed += Delivery_OnDeliveryFailed;
            }
        }

        if (gameManager != KitchenGameManager.Instance)
        {
            UnbindGameManager();
            gameManager = KitchenGameManager.Instance;
            if (gameManager != null) gameManager.OnStateChanged += GameManager_OnStateChanged;
        }
    }

    private void Unbind()
    {
        UnbindDelivery();
        UnbindGameManager();
    }

    private void UnbindDelivery()
    {
        if (delivery == null) return;

        delivery.OnDeliverySuccess -= Delivery_OnDeliverySuccess;
        delivery.OnDeliveryFailed -= Delivery_OnDeliveryFailed;
        delivery = null;
    }

    private void UnbindGameManager()
    {
        if (gameManager == null) return;

        gameManager.OnStateChanged -= GameManager_OnStateChanged;
        gameManager = null;
    }

    // ------------------------------------------------------------------ game events

    private void Delivery_OnDeliverySuccess(object sender, EventArgs e)
    {
        Achievements.Add(Achievements.FirstPlate, 1);
        Achievements.Add(Achievements.LineCook, 1);
        Achievements.Add(Achievements.HeadChef, 1);

        shiftDeliveries++;
        Achievements.ReportMax(Achievements.RushHour, shiftDeliveries);

        // Served early in the shift, while the clock still has plenty of time on it.
        if (gameManager != null && gameManager.IsGamePLaying() && gameManager.gamePlayingTimer > 20f)
        {
            Achievements.Unlock(Achievements.QuickServe);
        }
    }

    private void Delivery_OnDeliveryFailed(object sender, EventArgs e)
    {
        Achievements.Add(Achievements.Clumsy, 1);
    }

    private void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (gameManager == null) return;

        if (gameManager.IsGamePLaying())
        {
            shiftDeliveries = 0;
        }
        else if (gameManager.IsGameOver())
        {
            Achievements.Add(Achievements.ClosingTime, 1);
        }
    }

    // ------------------------------------------------------------------ reports from other systems

    /// <summary>Called by the counter screen whenever the point balance changes.</summary>
    public static void ReportPoints(int points)
    {
        Achievements.ReportMax(Achievements.Moneybags, points);
    }

    /// <summary>Called by the counter shop after a successful purchase.</summary>
    public static void ReportPurchase()
    {
        Achievements.Add(Achievements.FirstPurchase, 1);
        Achievements.Add(Achievements.BigKitchen, 1);
    }

    /// <summary>Called by the counter screen when a counter was actually dragged somewhere new.</summary>
    public static void ReportMove()
    {
        Achievements.Add(Achievements.Rearranger, 1);
    }

    /// <summary>Called by the dress up board whenever a piece is picked.</summary>
    public static void ReportCosmeticPick()
    {
        Achievements.Add(Achievements.FashionWeek, 1);
        Achievements.EvaluateOutfit();
    }

    /// <summary>Called by the RANDOM ribbon of the dress up board.</summary>
    public static void ReportRandomize()
    {
        Achievements.Unlock(Achievements.NewLook);
        Achievements.EvaluateOutfit();
    }
}
