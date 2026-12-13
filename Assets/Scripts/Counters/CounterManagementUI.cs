using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Attached to the player at runtime, so existing scenes need no additional wiring.
public class CounterManagementUI : MonoBehaviour
{
    private const string PointsKey = "CounterManagement.Points";
    private const string UnlockKey = "CounterManagement.Unlocked.";
    private const float Step = 1f;
    private static readonly string[] Names = { "Clear", "Container", "Cutting", "Stove", "Plates", "Delivery", "Trash" };
    private static readonly int[] Costs = { 0, 2, 3, 4, 3, 5, 2 };
    private readonly Collider[] hits = new Collider[128];
    private Player player;
    private DeliveryManager delivery;
    private BaseCounter selected;
    private int points;
    private string message = "";
    private bool open;

    public static bool IsOpen { get; private set; }

    private void Start()
    {
        player = GetComponent<Player>();
        points = Mathf.Max(0, PlayerPrefs.GetInt(PointsKey, 0));
        delivery = DeliveryManager.Instance;
        if (delivery != null) delivery.OnDeliverySuccess += OnDeliverySuccess;
    }

    private void OnDeliverySuccess(object sender, EventArgs e)
    {
        points++;
        PlayerPrefs.SetInt(PointsKey, points);
        PlayerPrefs.Save();
    }

    private void Update()
    {
        bool playing = KitchenGameManager.Instance != null && KitchenGameManager.Instance.IsGamePLaying() && Time.timeScale > 0f;
        if (!playing && open) Close();
        if (!playing || Keyboard.current == null || !Keyboard.current.bKey.wasPressedThisFrame) return;
        if (open) Close();
        else
        {
            selected = player.GetSelectedCounter();
            message = selected == null ? "Face a counter before opening this menu." : "";
            open = IsOpen = true;
        }
    }

    private void Close()
    {
        open = IsOpen = false;
        selected = null;
    }

    private void OnDestroy()
    {
        if (delivery != null) delivery.OnDeliverySuccess -= OnDeliverySuccess;
        Close();
    }

    private static int TypeIndex(BaseCounter counter)
    {
        if (counter is ClearCounter) return 0;
        if (counter is ContainerCounter) return 1;
        if (counter is CuttingCounter) return 2;
        if (counter is StoveCounter) return 3;
        if (counter is PlatesCounter) return 4;
        if (counter is DeliveryCounter) return 5;
        if (counter is TrashCounter) return 6;
        return -1;
    }

    private static bool Unlocked(int index)
    {
        return index == 0 || (index > 0 && PlayerPrefs.GetInt(UnlockKey + Names[index], 0) == 1);
    }

    private void Unlock(int index)
    {
        if (Unlocked(index) || points < Costs[index]) return;
        points -= Costs[index];
        PlayerPrefs.SetInt(PointsKey, points);
        PlayerPrefs.SetInt(UnlockKey + Names[index], 1);
        PlayerPrefs.Save();
        message = Names[index] + " movement unlocked.";
    }

    private void Move(Vector3 direction)
    {
        int index = selected == null ? -1 : TypeIndex(selected);
        if (index < 0) { message = "Select a supported counter first."; return; }
        if (!Unlocked(index)) { message = "Unlock this counter type first."; return; }
        Collider[] colliders = selected.GetComponentsInChildren<Collider>();
        bool hasCollider = false;
        Physics.SyncTransforms();
        foreach (Collider part in colliders)
        {
            if (!part.enabled || part.isTrigger || !part.gameObject.activeInHierarchy || part.GetComponentInParent<KitchenObject>() != null) continue;
            hasCollider = true;
            Bounds bounds = part.bounds;
            // A slight inset allows counters to touch without treating contact as overlap.
            Vector3 extents = Vector3.Max(bounds.extents - Vector3.one * 0.025f, Vector3.one * 0.005f);
            Vector3 target = bounds.center + direction * Step;
            int count = Physics.OverlapBoxNonAlloc(target, extents, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) { message = "Too many obstacles; move cancelled."; return; }
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i];
                if (hit.transform.IsChildOf(selected.transform)) continue;
                // Floor contact is allowed, but walls, players and other counters block placement.
                if (hit.bounds.max.y <= selected.transform.position.y + 0.04f) continue;
                message = "That space is occupied.";
                return;
            }
            // Require support under each corner so counters cannot be moved off the kitchen floor.
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 origin = new Vector3(target.x + x * extents.x, selected.transform.position.y + 0.15f, target.z + z * extents.z);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit floor, 0.35f, ~0, QueryTriggerInteraction.Ignore) || floor.transform.IsChildOf(selected.transform))
                    { message = "The counter needs floor underneath it."; return; }
                }
        }
        if (!hasCollider) { message = "This counter has no collider."; return; }
        // The player may not have a collider (movement uses a capsule cast).
        Vector3 destination = selected.transform.position + direction * Step;
        Vector3 playerDelta = destination - player.transform.position;
        playerDelta.y = 0;
        if (playerDelta.sqrMagnitude < 1.2f * 1.2f) { message = "The player is in the way."; return; }
        selected.transform.position = destination;
        Physics.SyncTransforms();
        message = "Counter moved.";
    }

    private void OnGUI()
    {
        if (!open)
        {
            if (KitchenGameManager.Instance != null && KitchenGameManager.Instance.IsGamePLaying() && Time.timeScale > 0f)
                GUI.Box(new Rect(10, 10, 210, 30), "B: Counter management");
            return;
        }
        float width = Mathf.Min(430, Screen.width - 20);
        float height = Mathf.Min(570, Screen.height - 20);
        GUILayout.BeginArea(new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height), GUI.skin.box);
        GUILayout.Label("COUNTER MANAGEMENT    |    Points: " + points);
        GUILayout.Label("Earn 1 point for each successful order.");
        GUILayout.Label("Unlock movement (existing counters remain usable):");
        for (int i = 0; i < Names.Length; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Names[i], GUILayout.Width(130));
            if (Unlocked(i)) GUILayout.Label("Unlocked");
            else if (GUILayout.Button("Unlock: " + Costs[i] + " points")) Unlock(i);
            GUILayout.EndHorizontal();
        }
        int type = selected == null ? -1 : TypeIndex(selected);
        GUILayout.Space(8);
        GUILayout.Label("Selected: " + (type < 0 ? "none" : Names[type]));
        GUILayout.Label("Move one world unit (X / Z):");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("X -")) Move(Vector3.left);
        if (GUILayout.Button("X +")) Move(Vector3.right);
        if (GUILayout.Button("Z -")) Move(Vector3.back);
        if (GUILayout.Button("Z +")) Move(Vector3.forward);
        GUILayout.EndHorizontal();
        GUILayout.Label(message);
        if (GUILayout.Button("Close (B)")) Close();
        GUILayout.EndArea();
    }
}
