using System;
using System.Collections.Generic;
using UnityEngine;

public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance { get; private set; }

    public EventHandler OnRecipeSpawned;

    public EventHandler OnRecipeCompleted;
    public EventHandler OnDeliverySuccess;
    public EventHandler OnDeliveryFailed;

    [SerializeField] private RecipeListSO recipeListSO;

    private List<RecipeSO> waitingRecipeSOList;

    // One reusable buffer: the spawn tick no longer allocates a list every few seconds.
    private readonly List<RecipeSO> recipePool = new List<RecipeSO>();
    private float spawnRecipeTimer;
    private float spawnRecipeTimerMax = 4f;
    private int waitingRecipesMax = 3;
    private int successfulRecipeAmount;

    /// <summary>Points the last successful plate was worth; the round score uses this.</summary>
    public int LastDeliveryValue { get; private set; }

    private void Awake()
    {
        Instance = this;
        waitingRecipeSOList = new List<RecipeSO>();
    }

    private void Update()
    {

        if (!KitchenGameManager.Instance.IsGamePLaying()) return;
        // Rearranging the kitchen freezes the shift, so it freezes the order feed as well.
        if (KitchenGameManager.Instance.IsRearranging) return;

        spawnRecipeTimer -= Time.deltaTime;

        if (spawnRecipeTimer < 0f)
        {
            spawnRecipeTimer = spawnRecipeTimerMax;
            if (waitingRecipeSOList.Count < waitingRecipesMax)
            {
                RecipeSO waitingRecipeSO = PickRecipe();
                if (waitingRecipeSO != null)
                {
                    waitingRecipeSOList.Add(waitingRecipeSO);
                    OnRecipeSpawned?.Invoke(this, EventArgs.Empty);
                }
            }
        }
    }

    public void DeliveryRecipe(PlateKitchenObject plateKitchenObject)
    {
        for (int i = 0; i < waitingRecipeSOList.Count; i++)
        {
            RecipeSO waitingRecipeSO = waitingRecipeSOList[i];

            if (waitingRecipeSO.kitchenObjectSOList.Count == plateKitchenObject.GetKitchenObjectSOList().Count)
            {
                bool plateContentsMathesRecipe = true;
                foreach (KitchenObjectSO recipeKitchenObjectSO in waitingRecipeSO.kitchenObjectSOList)
                {
                    bool ingredientFound = false;
                    foreach (KitchenObjectSO plateKitchenObjectSO in plateKitchenObject.GetKitchenObjectSOList())
                    {
                        if (plateKitchenObjectSO == recipeKitchenObjectSO)
                        {
                            ingredientFound = true;
                            break;
                        }
                    }
                    if (!ingredientFound)
                    {
                        plateContentsMathesRecipe = false;
                    }
                }
                if (plateContentsMathesRecipe)
                {
                    successfulRecipeAmount++;
                    LastDeliveryValue = ValueOf(waitingRecipeSO);
                    waitingRecipeSOList.RemoveAt(i);
                    OnRecipeCompleted?.Invoke(this, EventArgs.Empty);
                    OnDeliverySuccess?.Invoke(this, EventArgs.Empty);
                    return;
                }
            }
        }

        OnDeliveryFailed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Recipes the current kitchen can serve. Tier 1 is the basic burger, every bought counter
    /// opens one more tier, so better stations pay with better paid recipes.
    /// </summary>
    private RecipeSO PickRecipe()
    {
        if (recipeListSO == null || recipeListSO.recipeSOList == null) return null;

        int unlockedTier = KitchenProgress.RecipeTier;

        recipePool.Clear();
        for (int i = 0; i < recipeListSO.recipeSOList.Count; i++)
        {
            RecipeSO recipe = recipeListSO.recipeSOList[i];
            if (recipe == null) continue;
            if (TierOf(recipe) > unlockedTier) continue;
            recipePool.Add(recipe);
        }

        if (recipePool.Count == 0) return recipeListSO.recipeSOList.Count > 0 ? recipeListSO.recipeSOList[0] : null;

        return recipePool[UnityEngine.Random.Range(0, recipePool.Count)];
    }

    /// <summary>A burger gets one tier per extra ingredient: 2 -> 1, 3 -> 2, 4 -> 3, 5+ -> 4.</summary>
    public static int TierOf(RecipeSO recipe)
    {
        if (recipe == null || recipe.kitchenObjectSOList == null) return 1;

        return Mathf.Clamp(recipe.kitchenObjectSOList.Count - 1, 1, KitchenProgress.MaxRecipeTier);
    }

    /// <summary>Every ingredient is worth two points, so a bigger burger pays better.</summary>
    public static int ValueOf(RecipeSO recipe)
    {
        if (recipe == null || recipe.kitchenObjectSOList == null) return 2;

        return Mathf.Max(2, recipe.kitchenObjectSOList.Count * 2);
    }

    public List<RecipeSO> GetWaitingRecipeSOList()
    {
        return waitingRecipeSOList;
    }

    public int GetSuccessfulRecipeAmount()
    {
        return successfulRecipeAmount;
    }
}
