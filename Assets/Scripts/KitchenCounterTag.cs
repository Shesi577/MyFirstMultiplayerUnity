using UnityEngine;

/// <summary>
/// Marks a counter the player bought, so the kitchen layout can be saved and the counter rebuilt
/// in the next scene. Counters that ship with the scene have no tag and are never saved.
/// </summary>
public class KitchenCounterTag : MonoBehaviour
{
    public string Label;
    public int Slot;

    public void Setup(string label, int slot)
    {
        Label = label;
        Slot = slot;
    }
}
