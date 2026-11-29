using System;
using UnityEngine;

public class BaseCounter : MonoBehaviour, IKitchenObjectParent
{
    [SerializeField] private Transform counterTopPoint;

    public static EventHandler OnPickUp;
    public static void ResetStaticData()
    {
        OnPickUp = null;
    }
    private KitchenObject kitchenObject;

    public virtual void Interact(Player player)
    {

    }

    public virtual void InteractAlternate(Player player)
    {

    }

    public Transform GetKitchenObjectFollowTransform()
    {
        OnPickUp?.Invoke(this, EventArgs.Empty);
        return counterTopPoint;
    }

    public void ClearKitchenObject()
    {
        kitchenObject = null;
    }

    public void SetKitchenObject(KitchenObject kitchenObject)
    {
        this.kitchenObject = kitchenObject;
    }

    public KitchenObject GetKitchenObject()
    {
        return kitchenObject;

    }

    public bool HasKitchenObject()
    {
        return kitchenObject != null;
    }
}
