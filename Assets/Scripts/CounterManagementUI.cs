using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Counter management screen.
/// Lets the player rearrange the counters inside the kitchen and buy brand new counters
/// with points earned from delivered recipes. The whole interface is generated at runtime
/// (PEAK style cream and navy), so no prefab or scene wiring is required.
/// The panel is a floating window: drag its title bar to move it and drag the grip in the
/// bottom right corner to scale it. The position and the size are remembered in PlayerPrefs,
/// so the window stays where the player put it and never covers the counters by accident.
/// Opening the screen tilts the camera into a top down view of the kitchen (arrow keys
/// rotate it, click selects a counter, holding the mouse button drags it around),
/// darkens the world with a 50% black sheet and frames the selected counter.
/// Counters are dragged freely - no grid, no snapping, no placement checks.
/// Closing the screen flies the camera back to the gameplay angle.
/// </summary>
public class CounterManagementUI : MonoBehaviour
{
    public static CounterManagementUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Economy")]
    [SerializeField] private int startingPoints = 12;
    [SerializeField] private int pointsPerDelivery = 2;

    [Header("Placement")]
    // Only used when the shop looks for a spot for a brand new counter; dragging is free.
    [SerializeField] private float gridStep = 1.5f;

    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float PanelWidth = 720f;
    private const float PanelHeight = 780f;
    private const float PlayerClearance = 0.8f;
    private const float MinPanelScale = 0.7f;
    private const float MaxPanelScale = 1.4f;
    private const float ResizeSensitivity = 900f;
    private const float PanelVisibleMargin = 90f;
    private const float TopViewPadding = 1.15f;
    private const float CameraTransitionDuration = 0.45f;
    private const float TopViewMinHeight = 10f;
    private const float TopViewMaxHeight = 70f;
    private const float TopViewPlayerRange = 7f;
    private const float TopViewYawStep = 90f;
    private const float TopViewTiltStep = 15f;
    private const float TopViewMaxTilt = 45f;
    private const float SelectionHeight = 0.06f;
    private const float DimAlpha = 0.5f;

    private const string PanelXKey = "CounterManagement.PanelX";
    private const string PanelYKey = "CounterManagement.PanelY";
    private const string PanelScaleKey = "CounterManagement.PanelScale";

    // ------------------------------------------------------------------ palette
    private static readonly Color Accent = new Color32(226, 98, 42, 255);
    private static readonly Color TextMain = new Color32(247, 238, 220, 255);
    private static readonly Color TextMuted = new Color32(206, 196, 178, 255);
    private static readonly Color TextOnAccent = new Color32(252, 243, 226, 255);
    private static readonly Color Danger = new Color32(224, 90, 78, 255);

    private static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    private static readonly Color PanelBorder = new Color32(242, 227, 198, 255);
    private static readonly Color HeaderFill = new Color32(32, 38, 74, 255);
    private static readonly Color CardFill = new Color32(28, 33, 66, 255);
    private static readonly Color CardBorder = new Color32(242, 227, 198, 150);
    private static readonly Color RowFill = new Color32(41, 48, 92, 255);
    private static readonly Color RowBorder = new Color32(242, 227, 198, 80);
    private static readonly Color ButtonFill = new Color32(46, 53, 100, 255);
    private static readonly Color ButtonBorder = new Color32(242, 227, 198, 190);
    private static readonly Color PillFill = new Color32(16, 19, 44, 255);
    private static readonly Color SelectionLine = new Color32(255, 168, 96, 235);
    private static readonly Color RibbonShade = new Color32(178, 66, 24, 255);


    // ------------------------------------------------------------------ shop setup
    private sealed class CounterDefinition
    {
        public readonly string Label;
        public readonly Type Type;
        public readonly int Price;

        public CounterDefinition(string label, Type type, int price)
        {
            Label = label;
            Type = type;
            Price = price;
        }
    }

    private sealed class ShopItem
    {
        public CounterDefinition Definition;
        public GameObject Blueprint;
        public Vector3 Size;
        public float Bottom;
        public Button BuyButton;
        public TextMeshProUGUI BuyLabel;
    }

    private static readonly CounterDefinition[] Definitions =
    {
        new CounterDefinition("CLEAR", typeof(ClearCounter), 4),
        new CounterDefinition("CONTAINER", typeof(ContainerCounter), 6),
        new CounterDefinition("CUTTING", typeof(CuttingCounter), 9),
        new CounterDefinition("STOVE", typeof(StoveCounter), 12),
        new CounterDefinition("PLATES", typeof(PlatesCounter), 8),
        new CounterDefinition("TRASH", typeof(TrashCounter), 3),
        new CounterDefinition("DELIVERY", typeof(DeliveryCounter), 15),
    };

    // ------------------------------------------------------------------ runtime state
    private Player player;
    private DeliveryManager deliveryManager;
    private KitchenGameManager gameManager;

    private BaseCounter selected;
    private int points;
    private bool panelOpen;
    private bool gameOverVisible;
    private float statusHideTime;

    private BaseCounter pendingSelection;
    private int pendingSelectionFrame = -1;

    private readonly List<ShopItem> shopItems = new List<ShopItem>();
    private readonly List<BaseCounter> countersInKitchen = new List<BaseCounter>();

    // Bought counters with their saved spots; this is the kitchen that survives a reload.
    private List<KitchenProgress.PlacedCounter> kitchenLayout = new List<KitchenProgress.PlacedCounter>();
    private readonly List<Texture2D> ownedTextures = new List<Texture2D>();

    private Canvas canvas;
    private RectTransform panelRect;
    private float panelScale = 1f;

    private Camera worldCamera;
    private bool cameraDefaultCaptured;
    private bool cameraMoving;
    private float cameraBlend;

    // A short forced hold after the flight home, so nothing can leave the camera up in the air.
    private const int CameraRestoreHoldFrames = 12;
    private bool cameraReturningToDefault;
    private int cameraRestoreHold;
    private Vector3 cameraFromPosition;
    private Quaternion cameraFromRotation;
    private Vector3 cameraToPosition;
    private Quaternion cameraToRotation;
    private Vector3 cameraDefaultPosition;
    private Quaternion cameraDefaultRotation;
    private float topViewYaw;
    private float topViewTilt;

    private BaseCounter draggedCounter;
    private Vector3 draggedOrigin;
    private Vector3 dragOffset;

    private GameObject dimRoot;
    private GameObject selectionRoot;
    private GameObject canvasRoot;
    private GameObject hudRoot;
    private GameObject panelRoot;
    private GameObject gameOverRoot;
    private GameObject gameOverDimRoot;
    private TextMeshProUGUI hudPointsLabel;
    private TextMeshProUGUI panelPointsLabel;
    private TextMeshProUGUI roundLabel;
    private TextMeshProUGUI shopTitleLabel;
    private TextMeshProUGUI gameOverTitleLabel;
    private TextMeshProUGUI gameOverScoreTitle;
    private TextMeshProUGUI gameOverHintLabel;
    private TextMeshProUGUI restartLabel;
    private TextMeshProUGUI selectedLabel;
    private TextMeshProUGUI statusLabel;
    private TextMeshProUGUI deliveredLabel;
    private BaseCounter markedCounter;
    private Vector3 markedPosition;

    private Sprite panelSprite;
    private Sprite headerSprite;
    private Sprite cardSprite;
    private Sprite rowSprite;
    private Sprite accentButtonSprite;
    private Sprite darkButtonSprite;
    private Sprite roundButtonSprite;
    private Sprite pillSprite;
    private Sprite barSprite;
    private Sprite circleSprite;
    private Sprite triangleSprite;
    private Sprite frameSprite;

    // ================================================================== lifecycle

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("A second CounterManagementUI was found and will be ignored.", this);
            enabled = false;
            Destroy(this);
            return;
        }

        Instance = this;
        IsOpen = false;
        panelOpen = false;
    }

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        deliveryManager = DeliveryManager.Instance;
        gameManager = KitchenGameManager.Instance;

        worldCamera = Camera.main;
        CaptureDefaultCamera();

        if (deliveryManager != null) deliveryManager.OnDeliverySuccess += DeliveryManager_OnDeliverySuccess;
        if (gameManager != null) gameManager.OnStateChanged += GameManager_OnStateChanged;

        if (gridStep <= 0.01f) gridStep = 1.5f;
        KitchenProgress.EnsureStartingPoints(Mathf.Max(0, startingPoints));
        points = KitchenProgress.Points;

        BuildBlueprints();
        RestoreKitchen();
        RefreshCounterList();
        BuildInterface();
        RefreshInterface();

        SetPanelVisible(false);
        SetGameOverVisible(false);
        SetHudVisible(true);

        if (gameManager != null && gameManager.IsGameOver()) SetGameOverVisible(true);
    }

    private void OnDestroy()
    {
        if (deliveryManager != null) deliveryManager.OnDeliverySuccess -= DeliveryManager_OnDeliverySuccess;
        if (gameManager != null) gameManager.OnStateChanged -= GameManager_OnStateChanged;

        for (int i = 0; i < ownedTextures.Count; i++)
        {
            if (ownedTextures[i] != null) Destroy(ownedTextures[i]);
        }
        ownedTextures.Clear();

        if (gameManager != null) gameManager.SetRearranging(false);

        SyncKitchenLayoutPositions();
        SaveLayout();
        if (canvasRoot != null) Destroy(canvasRoot);
        if (selectionRoot != null) Destroy(selectionRoot);

        if (Instance == this)
        {
            Instance = null;
            IsOpen = false;
        }
    }

    /// <summary>Makes sure exactly one counter management screen exists in every game scene.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneBootstrap()
    {
        SceneManager.sceneLoaded -= SceneManager_SceneLoaded;
        SceneManager.sceneLoaded += SceneManager_SceneLoaded;
    }

    private static void SceneManager_SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IsOpen = false;

        if (FindFirstObjectByType<CounterManagementUI>() != null) return;
        // Only game scenes need the screen; menus have no kitchen manager.
        if (FindFirstObjectByType<KitchenGameManager>() == null) return;

        GameObject holder = new GameObject("CounterManagementUI");
        holder.AddComponent<CounterManagementUI>();
    }

    // ================================================================== update

    private void Update()
    {
        UpdateCameraMove();
        UpdateStatusLabel();
        ApplyPendingSelection();

        if (gameManager == null) return;

        if (gameManager.IsGameOver())
        {
            if (!gameOverVisible)
            {
                SetPanelVisible(false);
                SetGameOverVisible(true);
            }
            return;
        }

        if (gameOverVisible) SetGameOverVisible(false);

        if (Time.timeScale <= 0f)
        {
            if (panelOpen) SetPanelVisible(false);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
        {
            SetPanelVisible(!panelOpen);
        }

        if (!panelOpen) return;

        HandleViewKeys();
        HandleWorldPointer();
        UpdateSelectionMarker();
    }

    /// <summary>Left/right rotates the top down view, up/down changes how steep it is.</summary>
    private void HandleViewKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool changed = false;

        if (keyboard.leftArrowKey.wasPressedThisFrame)
        {
            topViewYaw -= TopViewYawStep;
            changed = true;
        }

        if (keyboard.rightArrowKey.wasPressedThisFrame)
        {
            topViewYaw += TopViewYawStep;
            changed = true;
        }

        if (keyboard.upArrowKey.wasPressedThisFrame)
        {
            topViewTilt = Mathf.Max(0f, topViewTilt - TopViewTiltStep);
            changed = true;
        }

        if (keyboard.downArrowKey.wasPressedThisFrame)
        {
            topViewTilt = Mathf.Min(TopViewMaxTilt, topViewTilt + TopViewTiltStep);
            changed = true;
        }

        if (!changed) return;

        topViewYaw = Mathf.Repeat(topViewYaw, 360f);
        EnterTopView();
    }

    /// <summary>Click selects a counter, holding the button drags it around the kitchen.</summary>
    private void HandleWorldPointer()
    {
        if (Mouse.current == null) return;

        if (draggedCounter != null)
        {
            if (Mouse.current.leftButton.isPressed) UpdateDrag();
            else FinishDrag();
            return;
        }

        if (!Mouse.current.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        BaseCounter counter = PickCounterUnderPointer();
        if (counter == null) return;

        SelectCounter(counter);
        BeginDrag(counter);
    }

    private void BeginDrag(BaseCounter counter)
    {
        Vector3 worldPosition = counter.transform.position;
        if (!TryGetGroundPoint(worldPosition.y, out Vector3 point)) return;

        draggedCounter = counter;
        draggedOrigin = worldPosition;
        dragOffset = worldPosition - point;
        dragOffset.y = 0f;
    }

    private void UpdateDrag()
    {
        if (draggedCounter == null) return;

        Vector3 current = draggedCounter.transform.position;
        if (!TryGetGroundPoint(current.y, out Vector3 point)) return;

        Vector3 position = point + dragOffset;
        position.y = current.y;

        draggedCounter.transform.position = position;
        Physics.SyncTransforms();
    }

    /// <summary>Dropping the counter leaves it exactly where the mouse let go.</summary>
    private void FinishDrag()
    {
        if (draggedCounter == null) return;

        // A tap without movement is not a rearrange, only a real drag counts for the award.
        if ((draggedCounter.transform.position - draggedOrigin).sqrMagnitude > 0.0025f)
        {
            AchievementsTracker.ReportMove();
        }

        draggedCounter = null;

        Physics.SyncTransforms();
        SyncKitchenLayoutPositions();
        UpdateSelectionMarker(true);
    }

    private bool TryGetGroundPoint(float planeHeight, out Vector3 point)
    {
        point = Vector3.zero;

        Camera gameCamera = Camera.main;
        if (gameCamera == null || Mouse.current == null) return false;

        Ray ray = gameCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
        if (!plane.Raycast(ray, out float enter)) return false;

        point = ray.GetPoint(enter);
        return true;
    }

    private BaseCounter PickCounterUnderPointer()
    {
        Camera gameCamera = Camera.main;
        if (gameCamera == null || Mouse.current == null) return null;

        Ray ray = gameCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(ray, 250f, ~0, QueryTriggerInteraction.Ignore);

        BaseCounter result = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || hit.distance >= bestDistance) continue;

            BaseCounter counter = hit.collider.GetComponentInParent<BaseCounter>();
            if (counter == null) continue;

            bestDistance = hit.distance;
            result = counter;
        }

        return result;
    }

    private void ApplyPendingSelection()
    {
        if (pendingSelection == null || Time.frameCount < pendingSelectionFrame) return;

        BaseCounter counter = pendingSelection;
        pendingSelection = null;
        if (counter != null) SelectCounter(counter);
    }

    // ================================================================== events

    private void DeliveryManager_OnDeliverySuccess(object sender, EventArgs e)
    {
        // A plate is worth two points per ingredient, and bigger recipes only appear once the
        // kitchen owns the stations for them.
        int value = deliveryManager != null ? deliveryManager.LastDeliveryValue : 0;
        if (value <= 0) value = Mathf.Max(1, pointsPerDelivery);

        points += value;
        KitchenProgress.SetPoints(points);
        KitchenProgress.AddScore(value);

        RefreshInterface();
    }

    private void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (gameManager == null) return;

        if (gameManager.IsGameOver())
        {
            SetPanelVisible(false);
            SetGameOverVisible(true);
        }
        else
        {
            SetGameOverVisible(false);
            if (!panelOpen) SetHudVisible(true);
        }
    }

    // ================================================================== panel visibility

    private void SetPanelVisible(bool visible)
    {
        if (panelRoot == null) return;
        if (visible && gameOverVisible) return;

        if (visible)
        {
            RefreshCounterList();
            ApplyPanelScale();
            EnsureWorldHelpers();
        }

        panelOpen = visible;
        IsOpen = visible;

        if (visible && player != null)
        {
            BaseCounter faced = player.GetSelectedCounter();
            if (faced != null) selected = faced;
        }

        panelRoot.SetActive(visible);
        SetHudVisible(true);

        // Rearranging is planning time: the shift clock stops while the window is open.
        if (gameManager != null) gameManager.SetRearranging(visible);
        RefreshRoundLabel();

        // Darken the kitchen while the window is open.
        if (dimRoot != null) dimRoot.SetActive(visible);
        if (!visible && selectionRoot != null) selectionRoot.SetActive(false);

        if (player != null) player.SelectCounter(visible ? selected : null);

        if (visible)
        {
            // Remember the gameplay angle right before the camera flies away, so closing the
            // screen puts the player back exactly where he was standing.
            if (!cameraMoving)
            {
                cameraDefaultCaptured = false;
                CaptureDefaultCamera();
            }

            RefreshInterface();
            ResetTopView();
            EnterTopView();
            UpdateSelectionMarker(true);
        }
        else
        {
            CancelDrag();
            ExitTopView();
        }
    }

    /// <summary>Drops the current drag and puts the counter back where it was picked up.</summary>
    private void CancelDrag()
    {
        if (draggedCounter == null) return;

        BaseCounter counter = draggedCounter;
        draggedCounter = null;

        if (counter != null)
        {
            counter.transform.position = draggedOrigin;
            Physics.SyncTransforms();
        }
    }

    private void RefreshRoundLabel()
    {
        if (roundLabel == null) return;

        roundLabel.text = "ROUND " + KitchenProgress.Round
            + "   ·   " + KitchenProgress.Score + " / " + KitchenProgress.Target
            + "   ·   TIER " + KitchenProgress.RecipeTier
            + (panelOpen ? "   ·   TIME PAUSED" : string.Empty);
    }

    private void SetHudVisible(bool visible)
    {
        if (hudRoot == null) return;
        hudRoot.SetActive(visible && !gameOverVisible);
    }

    private void SetGameOverVisible(bool visible)
    {
        gameOverVisible = visible;

        if (gameOverRoot != null) gameOverRoot.SetActive(visible);
        if (gameOverDimRoot != null) gameOverDimRoot.SetActive(visible);

        if (!visible) return;

        SetHudVisible(false);
        bool cleared = KitchenProgress.LastRoundCleared;

        if (deliveredLabel != null)
        {
            deliveredLabel.text = KitchenProgress.LastRoundScore + " / " + KitchenProgress.LastRoundTarget;
        }

        if (gameOverTitleLabel != null)
        {
            gameOverTitleLabel.text = cleared ? "ROUND CLEARED" : "ROUND FAILED";
            gameOverTitleLabel.color = cleared ? Accent : TextMain;
        }

        if (gameOverScoreTitle != null)
        {
            gameOverScoreTitle.text = "ROUND " + KitchenProgress.LastRoundNumber + " SCORE";
        }

        if (gameOverHintLabel != null)
        {
            gameOverHintLabel.text = cleared
                ? "BONUS +" + KitchenProgress.LastRoundBonus + " POINTS  ·  ROUND " + KitchenProgress.Round + " IS LONGER AND PAYS MORE"
                : "REACH " + KitchenProgress.LastRoundTarget + " POINTS TO CLEAR THIS ROUND";
        }

        if (restartLabel != null)
        {
            restartLabel.text = cleared ? "NEXT ROUND" : "TRY AGAIN";
        }
    }

    private void RestartGame()
    {
        IsOpen = false;
        Time.timeScale = 1f;
        Loader.Load(Loader.Scene.GameScene);
    }

    // ================================================================== counters

    private void RefreshCounterList()
    {
        countersInKitchen.Clear();

        BaseCounter[] found = FindObjectsByType<BaseCounter>(FindObjectsSortMode.None);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] != null) countersInKitchen.Add(found[i]);
        }

        countersInKitchen.Sort(CompareCounters);
    }

    private static int CompareCounters(BaseCounter left, BaseCounter right)
    {
        int typeOrder = TypeOrder(left).CompareTo(TypeOrder(right));
        if (typeOrder != 0) return typeOrder;

        int x = left.transform.position.x.CompareTo(right.transform.position.x);
        if (x != 0) return x;

        return left.transform.position.z.CompareTo(right.transform.position.z);
    }

    private static int TypeOrder(BaseCounter counter)
    {
        for (int i = 0; i < Definitions.Length; i++)
        {
            if (Definitions[i].Type.IsInstanceOfType(counter)) return i;
        }
        return Definitions.Length;
    }

    private void CycleSelection(int step)
    {
        if (countersInKitchen.Count == 0) RefreshCounterList();
        if (countersInKitchen.Count == 0) return;

        int index = selected == null ? -1 : countersInKitchen.IndexOf(selected);
        int next = index + step;

        if (next < 0) next = countersInKitchen.Count - 1;
        if (next >= countersInKitchen.Count) next = 0;

        SelectCounter(countersInKitchen[next]);
    }

    private void SelectCounter(BaseCounter counter)
    {
        selected = counter;
        if (player != null) player.SelectCounter(counter);
        RefreshInterface();
    }

    private void BuyCounter(ShopItem item)
    {
        if (item == null || item.Blueprint == null) return;

        if (points < item.Definition.Price)
        {
            SetStatus("NOT ENOUGH POINTS", true);
            return;
        }

        if (!TryFindFreeSpot(item, out Vector3 spot))
        {
            SetStatus("NO FREE SPACE", true);
            return;
        }

        GameObject counter = Instantiate(item.Blueprint, spot, item.Blueprint.transform.rotation, item.Blueprint.transform.parent);
        counter.name = item.Definition.Label + " COUNTER";
        counter.SetActive(true);

        points -= item.Definition.Price;
        KitchenProgress.SetPoints(points);
        AchievementsTracker.ReportPurchase();

        int slot = KitchenProgress.NextSlot(kitchenLayout, item.Definition.Label);
        kitchenLayout.Add(new KitchenProgress.PlacedCounter(
            item.Definition.Label,
            slot,
            new Vector3(counter.transform.position.x, 0f, counter.transform.position.z)));

        KitchenCounterTag tag = counter.GetComponent<KitchenCounterTag>();
        if (tag == null) tag = counter.AddComponent<KitchenCounterTag>();
        tag.Setup(item.Definition.Label, slot);
        SaveKitchenLayout();
        SetStatus(string.Empty, false);
        RefreshCounterList();
        RefreshInterface();

        BaseCounter purchased = counter.GetComponent<BaseCounter>();
        if (purchased != null)
        {
            SelectCounter(purchased);
            pendingSelection = purchased;
            pendingSelectionFrame = Time.frameCount + 2;
        }

        // Keep the freshly bought counter inside the top down view.
        if (panelOpen) EnterTopView();
    }

    private bool TryFindFreeSpot(ShopItem item, out Vector3 spot)
    {
        spot = Vector3.zero;

        Vector3 origin = player != null ? player.transform.position : Vector3.zero;
        float baseX = Mathf.Round(origin.x / gridStep) * gridStep;
        float baseZ = Mathf.Round(origin.z / gridStep) * gridStep;

        for (int ring = 1; ring <= 10; ring++)
        {
            for (int x = -ring; x <= ring; x++)
            {
                for (int z = -ring; z <= ring; z++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;

                    Vector3 candidate = new Vector3(baseX + x * gridStep, 0f, baseZ + z * gridStep);
                    Vector3 boxBase = new Vector3(candidate.x, item.Bottom, candidate.z);
                    if (!CanPlaceAt(boxBase, item.Size, candidate.y, null)) continue;

                    spot = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryGetBounds(BaseCounter counter, out Bounds bounds)
    {
        Collider collider = counter.GetComponent<Collider>();
        if (collider != null)
        {
            bounds = collider.bounds;
            return true;
        }

        bounds = new Bounds(counter.transform.position + Vector3.up * 0.75f, new Vector3(1.5f, 1.5f, 1.5f));
        return true;
    }

    private bool CanPlaceAt(Vector3 boxBase, Vector3 size, float groundLevel, Transform ignored)
    {
        if (player != null)
        {
            Vector3 playerPosition = player.transform.position;
            float dx = Mathf.Abs(playerPosition.x - boxBase.x);
            float dz = Mathf.Abs(playerPosition.z - boxBase.z);
            if (dx < size.x * 0.5f + PlayerClearance && dz < size.z * 0.5f + PlayerClearance) return false;
        }

        Vector3 extents = new Vector3(
            Mathf.Max(size.x * 0.5f - 0.03f, 0.02f),
            Mathf.Max(size.y * 0.5f - 0.03f, 0.02f),
            Mathf.Max(size.z * 0.5f - 0.03f, 0.02f));
        Vector3 center = boxBase + size * 0.5f;

        Physics.SyncTransforms();
        Collider[] overlapping = Physics.OverlapBox(center, extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < overlapping.Length; i++)
        {
            Collider hit = overlapping[i];
            if (hit == null || hit.isTrigger) continue;
            if (ignored != null && hit.transform.IsChildOf(ignored)) continue;
            // The kitchen floor (and any other low geometry) is not an obstacle.
            if (hit.bounds.max.y <= groundLevel + 0.06f) continue;
            return false;
        }

        // Every corner needs solid ground underneath it, so counters cannot leave the kitchen floor.
        float rayOriginY = groundLevel + 0.35f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 origin = new Vector3(
                    boxBase.x + x * Mathf.Max(size.x * 0.5f - 0.05f, 0.01f),
                    rayOriginY,
                    boxBase.z + z * Mathf.Max(size.z * 0.5f - 0.05f, 0.01f));

                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ground, 1f, ~0, QueryTriggerInteraction.Ignore)) return false;
                if (ignored != null && ground.transform.IsChildOf(ignored)) return false;
                if (ground.point.y > groundLevel + 0.1f) return false;
            }
        }

        return true;
    }

    private static string LabelFor(BaseCounter counter)
    {
        if (counter == null) return "-";

        for (int i = 0; i < Definitions.Length; i++)
        {
            if (Definitions[i].Type.IsInstanceOfType(counter)) return Definitions[i].Label;
        }

        return "COUNTER";
    }

    // ================================================================== saved kitchen

    /// <summary>Rebuilds every counter the player bought earlier, at its saved spot.</summary>
    private void RestoreKitchen()
    {
        kitchenLayout = KitchenProgress.LoadLayout();
        if (kitchenLayout.Count == 0) return;

        for (int i = 0; i < kitchenLayout.Count; i++)
        {
            KitchenProgress.PlacedCounter placed = kitchenLayout[i];
            if (placed == null) continue;

            ShopItem item = FindShopItem(placed.Label);
            if (item == null || item.Blueprint == null) continue;

            GameObject counter = Instantiate(
                item.Blueprint,
                placed.Position,
                item.Blueprint.transform.rotation,
                item.Blueprint.transform.parent);

            counter.name = placed.Label + " COUNTER";
            counter.SetActive(true);

            KitchenCounterTag tag = counter.GetComponent<KitchenCounterTag>();
            if (tag == null) tag = counter.AddComponent<KitchenCounterTag>();
            tag.Setup(placed.Label, placed.Slot);
        }
    }

    private ShopItem FindShopItem(string label)
    {
        for (int i = 0; i < shopItems.Count; i++)
        {
            if (shopItems[i] != null && shopItems[i].Definition.Label == label) return shopItems[i];
        }

        return null;
    }

    /// <summary>Copies the live positions of the bought counters back into the saved layout.</summary>
    private void SyncKitchenLayoutPositions()
    {
        if (kitchenLayout == null) return;

        KitchenCounterTag[] tags = FindObjectsByType<KitchenCounterTag>(FindObjectsSortMode.None);
        for (int i = 0; i < tags.Length; i++)
        {
            KitchenCounterTag tag = tags[i];
            if (tag == null) continue;

            for (int j = 0; j < kitchenLayout.Count; j++)
            {
                KitchenProgress.PlacedCounter placed = kitchenLayout[j];
                if (placed == null) continue;
                if (placed.Label != tag.Label || placed.Slot != tag.Slot) continue;

                placed.Position = new Vector3(tag.transform.position.x, 0f, tag.transform.position.z);
                break;
            }
        }

        SaveKitchenLayout();
    }

    private void SaveKitchenLayout()
    {
        if (kitchenLayout == null) return;

        KitchenProgress.SaveLayout(kitchenLayout);
    }

    // ================================================================== blueprint counters

    private void BuildBlueprints()
    {
        BaseCounter[] counters = FindObjectsByType<BaseCounter>(FindObjectsSortMode.None);
        if (counters.Length == 0) return;

        foreach (CounterDefinition definition in Definitions)
        {
            BaseCounter template = null;
            for (int i = 0; i < counters.Length; i++)
            {
                if (counters[i] == null || !definition.Type.IsInstanceOfType(counters[i])) continue;
                template = counters[i];
                break;
            }

            if (template == null) continue;

            // An inactive copy of a scene counter behaves like a clean, fully wired prefab.
            GameObject blueprint = Instantiate(template.gameObject, template.transform.parent);
            blueprint.name = template.name + " (shop blueprint)";
            blueprint.transform.position = new Vector3(0f, -100f, 0f);
            blueprint.SetActive(false);

            ShopItem item = new ShopItem
            {
                Definition = definition,
                Blueprint = blueprint,
            };

            Collider collider = template.GetComponent<Collider>();
            if (collider != null)
            {
                item.Size = collider.bounds.size;
                item.Bottom = collider.bounds.min.y - template.transform.position.y;
            }
            else
            {
                item.Size = new Vector3(1.5f, 1.5f, 1.5f);
                item.Bottom = 0f;
            }

            shopItems.Add(item);
        }
    }

    // ================================================================== interface refresh

    private void RefreshInterface()
    {
        string pointsText = points.ToString();
        if (hudPointsLabel != null) hudPointsLabel.text = pointsText;
        if (panelPointsLabel != null) panelPointsLabel.text = pointsText;
        AchievementsTracker.ReportPoints(points);

        RefreshRoundLabel();

        if (shopTitleLabel != null)
        {
            shopTitleLabel.text = "SHOP  ·  TIER " + KitchenProgress.RecipeTier;
        }
        if (selectedLabel != null) selectedLabel.text = selected != null ? LabelFor(selected) : "-";

        for (int i = 0; i < shopItems.Count; i++)
        {
            ShopItem item = shopItems[i];
            if (item.BuyButton != null) item.BuyButton.interactable = points >= item.Definition.Price;
            if (item.BuyLabel != null) item.BuyLabel.text = "BUY " + item.Definition.Price;
        }
    }

    private void SetStatus(string message, bool error)
    {
        if (statusLabel == null) return;

        statusLabel.text = message ?? string.Empty;
        statusLabel.color = error ? Danger : Accent;
        statusHideTime = string.IsNullOrEmpty(message) ? 0f : Time.unscaledTime + 1.8f;
    }

    private void UpdateStatusLabel()
    {
        if (statusLabel == null || statusHideTime <= 0f) return;
        if (Time.unscaledTime < statusHideTime) return;

        statusLabel.text = string.Empty;
        statusHideTime = 0f;
    }

    // ================================================================== interface layout

    private void BuildInterface()
    {
        EnsureEventSystem();

        GameObject canvasObject = new GameObject(
            "CounterManagementCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot = canvasObject;
        Transform root = canvasObject.transform;

        panelSprite = CreateDashedSprite(192, 28, PanelFill, PanelBorder, 4, 20, true);
        headerSprite = CreateRoundedSprite(96, 20, HeaderFill, PanelBorder, 3, true);
        cardSprite = CreateRoundedSprite(96, 20, CardFill, CardBorder, 2, true);
        rowSprite = CreateRoundedSprite(64, 14, RowFill, RowBorder, 2, true);
        accentButtonSprite = CreateRibbonSprite(128, 44, 18, Accent, RibbonShade);
        darkButtonSprite = CreateRoundedSprite(64, 16, ButtonFill, ButtonBorder, 2, true);
        roundButtonSprite = CreateRoundedSprite(64, 32, ButtonFill, ButtonBorder, 2, false);
        pillSprite = CreateDashedSprite(128, 30, PillFill, PanelBorder, 4, 12, true);
        barSprite = CreateRoundedSprite(32, 14, Accent, Accent, 0, false);
        circleSprite = CreateRoundedSprite(64, 32, Accent, Accent, 0, false);
        triangleSprite = CreateTriangleSprite(48);
        frameSprite = CreateFrameSprite(128);

        BuildDim(root);
        BuildHud(root);
        BuildPanel(root);
        BuildGameOver(root);
    }

    private void BuildHud(Transform root)
    {
        RectTransform hud = CreateRect("Hud", root);
        Stretch(hud);
        hudRoot = hud.gameObject;

        // Points sit in the middle of the top edge, so the amount is always in the same spot.
        RectTransform openRect = CreateRect("OpenButton", hud);
        openRect.anchorMin = new Vector2(0.5f, 1f);
        openRect.anchorMax = new Vector2(0.5f, 1f);
        openRect.pivot = new Vector2(0.5f, 1f);
        openRect.anchoredPosition = new Vector2(0f, -24f);
        openRect.sizeDelta = new Vector2(400f, 92f);

        MakeButton(openRect, pillSprite, ButtonColors(), () => SetPanelVisible(!panelOpen));

        RectTransform coin = CreateRect("Coin", openRect);
        SetTopLeft(coin, 22f, 26f, 40f, 40f);
        AddImage(coin, circleSprite, Image.Type.Simple, false);

        RectTransform pointsRect = CreateRect("Points", openRect);
        SetTopLeft(pointsRect, 74f, 14f, 126f, 64f);
        hudPointsLabel = AddText(pointsRect, "0", 42f, Accent, TextAlignmentOptions.Left, true);

        RectTransform labelRect = CreateRect("Label", openRect);
        SetTopLeft(labelRect, 200f, 14f, 180f, 64f);
        TextMeshProUGUI hudLabel = AddText(labelRect, "COUNTERS", 22f, TextMuted, TextAlignmentOptions.Right, true);
        hudLabel.characterSpacing = 4f;

        // Round tracker right under the purse: how far the shift is towards its target.
        RectTransform roundPill = CreateRect("RoundPill", hud);
        roundPill.anchorMin = new Vector2(0.5f, 1f);
        roundPill.anchorMax = new Vector2(0.5f, 1f);
        roundPill.pivot = new Vector2(0.5f, 1f);
        roundPill.anchoredPosition = new Vector2(0f, -122f);
        roundPill.sizeDelta = new Vector2(440f, 40f);
        AddImage(roundPill, pillSprite, Image.Type.Sliced, false);

        RectTransform roundValue = CreateRect("Value", roundPill);
        Stretch(roundValue);
        roundLabel = AddText(roundValue, string.Empty, 20f, TextMain, TextAlignmentOptions.Center, true);
        roundLabel.characterSpacing = 3f;
    }

    private void BuildPanel(Transform root)
    {
        RectTransform panel = CreateRect("Panel", root);
        panelRect = panel;
        panel.anchorMin = new Vector2(0f, 1f);
        panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panel.anchoredPosition = new Vector2(24f, -40f);
        AddImage(panel, panelSprite, Image.Type.Sliced, true);
        panelRoot = panel.gameObject;

        // ---- title bar: drag it to move the window
        RectTransform header = CreateRect("Header", panel);
        SetTopLeft(header, 12f, 12f, 696f, 76f);
        AddImage(header, headerSprite, Image.Type.Sliced, true);
        AddWindowDrag(header);

        // Ribbon title, the same shape the PEAK menus use for their headers.
        RectTransform ribbon = CreateRect("TitleRibbon", header);
        SetTopLeft(ribbon, 16f, 8f, 320f, 60f);
        AddImage(ribbon, accentButtonSprite, Image.Type.Sliced, false);

        RectTransform title = CreateRect("Title", ribbon);
        Stretch(title);
        TextMeshProUGUI titleText = AddText(title, "COUNTERS", 32f, TextMain, TextAlignmentOptions.Center, true);
        titleText.characterSpacing = 5f;

        RectTransform pointsPill = CreateRect("PointsPill", header);
        SetTopLeft(pointsPill, 484f, 16f, 140f, 44f);
        AddImage(pointsPill, pillSprite, Image.Type.Sliced, false);

        RectTransform pillValue = CreateRect("Value", pointsPill);
        Stretch(pillValue);
        panelPointsLabel = AddText(pillValue, "0", 26f, Accent, TextAlignmentOptions.Center, true);

        RectTransform closeRect = CreateRect("CloseButton", header);
        SetTopLeft(closeRect, 636f, 16f, 44f, 44f);
        MakeButton(closeRect, roundButtonSprite, ButtonColors(), () => SetPanelVisible(false));

        RectTransform closeLabel = CreateRect("Label", closeRect);
        Stretch(closeLabel);
        AddText(closeLabel, "X", 24f, TextMain, TextAlignmentOptions.Center, true);

        // ---- selected counter
        RectTransform selectedCard = CreateRect("SelectedCard", panel);
        SetTopLeft(selectedCard, 12f, 96f, 696f, 250f);
        AddImage(selectedCard, cardSprite, Image.Type.Sliced, true);
        AddWindowDrag(selectedCard);

        RectTransform selectedTitle = CreateRect("SelectedTitle", selectedCard);
        SetTopLeft(selectedTitle, 24f, 16f, 300f, 26f);
        TextMeshProUGUI selectedTitleText = AddText(selectedTitle, "SELECTED", 20f, TextMuted, TextAlignmentOptions.Left, true);
        selectedTitleText.characterSpacing = 6f;

        RectTransform selectedName = CreateRect("SelectedName", selectedCard);
        SetTopLeft(selectedName, 24f, 42f, 500f, 64f);
        selectedLabel = AddText(selectedName, "-", 40f, Accent, TextAlignmentOptions.Left, true);

        RectTransform previousRect = CreateRect("Previous", selectedCard);
        SetTopLeft(previousRect, 548f, 46f, 52f, 52f);
        MakeButton(previousRect, roundButtonSprite, ButtonColors(), () => CycleSelection(-1));
        AddTriangle(previousRect, 52f, 90f);

        RectTransform nextRect = CreateRect("Next", selectedCard);
        SetTopLeft(nextRect, 612f, 46f, 52f, 52f);
        MakeButton(nextRect, roundButtonSprite, ButtonColors(), () => CycleSelection(1));
        AddTriangle(nextRect, 52f, -90f);

        // No move pad any more: counters are dragged straight in the kitchen with the mouse.
        RectTransform hintTitle = CreateRect("HintTitle", selectedCard);
        SetTopLeft(hintTitle, 24f, 116f, 648f, 24f);
        TextMeshProUGUI hintTitleText = AddText(hintTitle, "MOVE IT", 18f, TextMuted, TextAlignmentOptions.Center, true);
        hintTitleText.characterSpacing = 6f;

        RectTransform hintRect = CreateRect("Hint", selectedCard);
        SetTopLeft(hintRect, 48f, 146f, 600f, 90f);
        TextMeshProUGUI hintText = AddText(hintRect, "HOLD THE LEFT MOUSE BUTTON\nAND DRAG THE COUNTER", 26f, TextMain, TextAlignmentOptions.Center, false);
        hintText.characterSpacing = 2f;

        // ---- shop
        RectTransform shopCard = CreateRect("ShopCard", panel);
        SetTopLeft(shopCard, 12f, 358f, 696f, 360f);
        AddImage(shopCard, cardSprite, Image.Type.Sliced, true);
        AddWindowDrag(shopCard);

        RectTransform shopTitle = CreateRect("ShopTitle", shopCard);
        SetTopLeft(shopTitle, 24f, 12f, 300f, 24f);
        shopTitleLabel = AddText(shopTitle, "SHOP", 20f, TextMuted, TextAlignmentOptions.Left, true);
        shopTitleLabel.characterSpacing = 6f;

        RectTransform statusRect = CreateRect("Status", shopCard);
        SetTopLeft(statusRect, 320f, 12f, 352f, 24f);
        statusLabel = AddText(statusRect, string.Empty, 20f, Accent, TextAlignmentOptions.Right, false);

        float itemWidth = 656f;
        float itemHeight = 40f;
        float rowGap = 2f;
        float startX = 20f;
        float startY = 40f;

        for (int i = 0; i < shopItems.Count; i++)
        {
            float y = startY + i * (itemHeight + rowGap);
            BuildShopItem(shopCard, shopItems[i], startX, y, itemWidth, itemHeight);
        }

        // ---- resize grip: drag it to change the window size
        RectTransform grip = CreateRect("ResizeGrip", panel);
        SetTopLeft(grip, 660f, 720f, 48f, 48f);
        AddImage(grip, darkButtonSprite, Image.Type.Sliced, true);

        UIDragHandler resizeHandler = grip.gameObject.AddComponent<UIDragHandler>();
        resizeHandler.onDrag = HandlePanelResize;
        resizeHandler.onEndDrag = eventData => SaveLayout();

        RectTransform gripIcon = CreateRect("Icon", grip);
        SetCentered(gripIcon, 0f, 0f, 24f, 24f);
        gripIcon.localRotation = Quaternion.Euler(0f, 0f, -135f);
        AddImage(gripIcon, triangleSprite, Image.Type.Simple, false);

        LoadLayout();
    }

    // ================================================================== world overlay

    /// <summary>Half transparent black sheet between the kitchen and the window.</summary>
    private void BuildDim(Transform root)
    {
        RectTransform dim = CreateRect("WorldDim", root);
        Stretch(dim);

        Image image = AddImage(dim, null, Image.Type.Simple, false);
        image.color = new Color(0f, 0f, 0f, DimAlpha);

        dimRoot = dim.gameObject;
        dimRoot.SetActive(false);
    }

    /// <summary>Creates the selection frame once, then reuses it.</summary>
    private void EnsureWorldHelpers()
    {
        if (selectionRoot == null && frameSprite != null)
        {
            selectionRoot = new GameObject("CounterSelectionFrame");
            SpriteRenderer renderer = selectionRoot.AddComponent<SpriteRenderer>();
            renderer.sprite = frameSprite;
            renderer.color = SelectionLine;
            selectionRoot.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            selectionRoot.SetActive(false);
        }
    }

    /// <summary>Keeps a bright frame on the floor around the counter that is being edited.</summary>
    private void UpdateSelectionMarker(bool force = false)
    {
        if (selectionRoot == null) return;

        bool show = panelOpen && selected != null;
        if (selectionRoot.activeSelf != show) selectionRoot.SetActive(show);
        if (!show) return;

        if (!force && markedCounter == selected && markedPosition == selected.transform.position) return;

        markedCounter = selected;
        markedPosition = selected.transform.position;

        if (!TryGetBounds(selected, out Bounds bounds)) return;

        selectionRoot.transform.localScale = new Vector3(bounds.size.x + 0.32f, bounds.size.z + 0.32f, 1f);
        selectionRoot.transform.position = new Vector3(bounds.center.x, SelectionHeight, bounds.center.z);
    }

    // ================================================================== camera framing

    private void CaptureDefaultCamera()
    {
        if (worldCamera == null || cameraDefaultCaptured) return;

        cameraDefaultPosition = worldCamera.transform.position;
        cameraDefaultRotation = worldCamera.transform.rotation;
        cameraDefaultCaptured = true;
    }

    /// <summary>Flies the camera to a top down view of the kitchen (arrow keys rotate it).</summary>
    private void EnterTopView()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;

        // Opened again while the camera still travels home: the top view wins this time.
        cameraReturningToDefault = false;
        cameraRestoreHold = 0;

        CaptureDefaultCamera();

        float tanHalf = Mathf.Tan(worldCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        if (tanHalf <= 0.001f) return;

        float aspect = Mathf.Max(0.5f, worldCamera.aspect);

        Bounds bounds;
        if (!TryGetKitchenBounds(out bounds))
        {
            bounds = new Bounds(new Vector3(3.2f, 0f, -5.4f), new Vector3(11f, 1f, 12f));
        }

        float yawRad = topViewYaw * Mathf.Deg2Rad;
        float pitchRad = (90f - topViewTilt) * Mathf.Deg2Rad;

        // Screen axes on the ground, so the framing also works for a rotated view.
        Vector3 right = new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad));
        Vector3 forward = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));

        float extentRight = Mathf.Abs(right.x) * bounds.extents.x + Mathf.Abs(right.z) * bounds.extents.z;
        float extentForward = Mathf.Abs(forward.x) * bounds.extents.x + Mathf.Abs(forward.z) * bounds.extents.z;

        float depthScale = Mathf.Max(0.35f, Mathf.Sin(pitchRad));
        float distanceForDepth = Mathf.Max(2f, extentForward) * TopViewPadding * depthScale / tanHalf;
        float distanceForWidth = Mathf.Max(2f, extentRight) * TopViewPadding / (tanHalf * aspect);
        float distance = Mathf.Clamp(Mathf.Max(distanceForDepth, distanceForWidth), TopViewMinHeight, TopViewMaxHeight);

        // Push the kitchen to the free part of the screen so the window does not hide it.
        float horizontalShift = ComputeFreeAreaShift(distance, tanHalf);
        Vector3 target = bounds.center - right * horizontalShift;

        Quaternion rotation = Quaternion.Euler(90f - topViewTilt, topViewYaw, 0f);
        Vector3 position = target - rotation * Vector3.forward * distance;

        StartCameraMove(position, rotation);
    }

    private void ResetTopView()
    {
        topViewYaw = 0f;
        topViewTilt = 0f;
    }

    /// <summary>
    /// Flies the camera back to the gameplay angle. Called whenever the screen closes, so the
    /// kitchen is never left in the top down view.
    /// </summary>
    private void ExitTopView()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;

        // The pose is normally captured in Start. Capture it now as a fallback, so an early close
        // (or a missed main camera) can never leave the view stuck above the kitchen.
        if (!cameraDefaultCaptured) CaptureDefaultCamera();
        if (!cameraDefaultCaptured) return;

        cameraReturningToDefault = true;
        StartCameraMove(cameraDefaultPosition, cameraDefaultRotation);
    }

    /// <summary>Bounding box of every counter in the kitchen, plus the player when close by.</summary>
    private bool TryGetKitchenBounds(out Bounds bounds)
    {
        bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        for (int i = 0; i < countersInKitchen.Count; i++)
        {
            BaseCounter counter = countersInKitchen[i];
            if (counter == null) continue;

            Renderer[] renderers = counter.GetComponentsInChildren<Renderer>();
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null || !renderer.enabled) continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
        }

        if (!hasBounds) return false;

        if (player != null)
        {
            Vector3 playerPosition = player.transform.position;
            float horizontalDistance = Vector2.Distance(
                new Vector2(playerPosition.x, playerPosition.z),
                new Vector2(bounds.center.x, bounds.center.z));

            if (horizontalDistance <= Mathf.Max(bounds.extents.x, bounds.extents.z) + TopViewPlayerRange)
            {
                bounds.Encapsulate(new Vector3(playerPosition.x, 0f, playerPosition.z));
            }
        }

        return true;
    }

    /// <summary>
    /// World space shift that moves the kitchen away from the window, so the counters appear
    /// in the free part of the screen instead of behind the panel.
    /// </summary>
    private float ComputeFreeAreaShift(float distance, float tanHalf)
    {
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRect == null || panelRect == null) return 0f;

        float canvasWidth = canvasRect.rect.width;
        if (canvasWidth < 10f) return 0f;

        float panelLeft = Mathf.Clamp(panelRect.anchoredPosition.x, 0f, canvasWidth);
        float panelRight = Mathf.Clamp(panelLeft + PanelWidth * panelScale, 0f, canvasWidth);
        float covered = panelRight - panelLeft;
        if (covered <= 0f || covered >= canvasWidth * 0.75f) return 0f;

        bool windowOnLeft = (panelLeft + covered * 0.5f) < canvasWidth * 0.5f;
        float freeCenter = windowOnLeft ? (panelRight + canvasWidth) * 0.5f : panelLeft * 0.5f;

        float offsetUnits = Mathf.Clamp(freeCenter - canvasWidth * 0.5f, -canvasWidth * 0.3f, canvasWidth * 0.3f);
        if (Mathf.Abs(offsetUnits) < 1f) return 0f;

        float aspect = Mathf.Max(0.5f, worldCamera != null ? worldCamera.aspect : 16f / 9f);
        float worldPerUnit = (2f * distance * tanHalf * aspect) / canvasWidth;
        return offsetUnits * worldPerUnit;
    }

    private void StartCameraMove(Vector3 position, Quaternion rotation)
    {
        if (worldCamera == null) return;

        cameraFromPosition = worldCamera.transform.position;
        cameraFromRotation = worldCamera.transform.rotation;
        cameraToPosition = position;
        cameraToRotation = rotation;
        cameraBlend = 0f;
        cameraMoving = true;
    }

    private void UpdateCameraMove()
    {
        if (!cameraMoving)
        {
            HoldCameraRestore();
            return;
        }

        if (worldCamera == null)
        {
            cameraMoving = false;
            return;
        }

        // Unscaled time: the transition has to finish even when the game is paused or over.
        cameraBlend = Mathf.Min(1f, cameraBlend + Time.unscaledDeltaTime / CameraTransitionDuration);
        float eased = cameraBlend * cameraBlend * (3f - 2f * cameraBlend);

        Transform cameraTransform = worldCamera.transform;
        cameraTransform.position = Vector3.Lerp(cameraFromPosition, cameraToPosition, eased);
        cameraTransform.rotation = Quaternion.Slerp(cameraFromRotation, cameraToRotation, eased);

        if (cameraBlend < 1f) return;

        cameraMoving = false;
        cameraTransform.position = cameraToPosition;
        cameraTransform.rotation = cameraToRotation;

        if (!cameraReturningToDefault) return;

        cameraReturningToDefault = false;
        cameraRestoreHold = CameraRestoreHoldFrames;
    }

    /// <summary>
    /// Keeps the camera on the gameplay angle for a few frames after the flight home. If anything
    /// nudges the camera in that window, the pose is put back, so the view can never stay above.
    /// </summary>
    private void HoldCameraRestore()
    {
        if (cameraRestoreHold <= 0) return;
        if (worldCamera == null || !cameraDefaultCaptured)
        {
            cameraRestoreHold = 0;
            return;
        }

        cameraRestoreHold--;

        Transform cameraTransform = worldCamera.transform;
        bool moved = Vector3.SqrMagnitude(cameraTransform.position - cameraDefaultPosition) > 0.000001f;
        bool turned = Quaternion.Angle(cameraTransform.rotation, cameraDefaultRotation) > 0.05f;
        if (!moved && !turned) return;

        cameraTransform.position = cameraDefaultPosition;
        cameraTransform.rotation = cameraDefaultRotation;
    }

    // ================================================================== window layout

    private void LoadLayout()
    {
        if (panelRect == null) return;

        panelScale = Mathf.Clamp(PlayerPrefs.GetFloat(PanelScaleKey, 1f), MinPanelScale, MaxPanelScale);
        float x = PlayerPrefs.GetFloat(PanelXKey, 24f);
        float y = PlayerPrefs.GetFloat(PanelYKey, -40f);

        panelRect.anchoredPosition = new Vector2(x, y);
        ApplyPanelScale();
    }

    private void SaveLayout()
    {
        if (panelRect == null) return;

        PlayerPrefs.SetFloat(PanelXKey, panelRect.anchoredPosition.x);
        PlayerPrefs.SetFloat(PanelYKey, panelRect.anchoredPosition.y);
        PlayerPrefs.SetFloat(PanelScaleKey, panelScale);
        PlayerPrefs.Save();
    }

    /// <summary>Makes a piece of the window draggable; buttons inside keep working as usual.</summary>
    private void AddWindowDrag(RectTransform target)
    {
        UIDragHandler handler = target.gameObject.AddComponent<UIDragHandler>();
        handler.onDrag = HandlePanelDrag;
        handler.onEndDrag = eventData => SaveLayout();
    }

    private void HandlePanelDrag(PointerEventData eventData)
    {
        if (panelRect == null || canvas == null || canvas.scaleFactor <= 0f) return;

        Vector2 delta = eventData.delta / canvas.scaleFactor;
        panelRect.anchoredPosition = ClampPanelPosition(panelRect.anchoredPosition + delta);
    }

    private void HandlePanelResize(PointerEventData eventData)
    {
        if (panelRect == null || canvas == null || canvas.scaleFactor <= 0f) return;

        Vector2 delta = eventData.delta / canvas.scaleFactor;
        panelScale = Mathf.Clamp(panelScale + (delta.x + delta.y) / ResizeSensitivity, MinPanelScale, MaxPanelScale);
        ApplyPanelScale();
    }

    private void ApplyPanelScale()
    {
        if (panelRect == null) return;

        panelRect.localScale = new Vector3(panelScale, panelScale, 1f);
        panelRect.anchoredPosition = ClampPanelPosition(panelRect.anchoredPosition);
    }

    private Vector2 ClampPanelPosition(Vector2 position)
    {
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRect == null) return position;

        float canvasWidth = canvasRect.rect.width;
        float canvasHeight = canvasRect.rect.height;
        if (canvasWidth < 10f || canvasHeight < 10f) return position;

        float width = PanelWidth * panelScale;
        float height = PanelHeight * panelScale;

        position.x = Mathf.Clamp(position.x, PanelVisibleMargin - width, canvasWidth - PanelVisibleMargin);
        position.y = Mathf.Clamp(position.y, PanelVisibleMargin - height, height - PanelVisibleMargin);

        return position;
    }

    private void BuildShopItem(Transform parent, ShopItem item, float x, float y, float width, float height)
    {
        RectTransform card = CreateRect("Item_" + item.Definition.Label, parent);
        SetTopLeft(card, x, y, width, height);
        AddImage(card, rowSprite, Image.Type.Sliced, false);

        RectTransform nameRect = CreateRect("Name", card);
        SetTopLeft(nameRect, 18f, 0f, width - 190f, height);
        AddText(nameRect, item.Definition.Label, 24f, TextMain, TextAlignmentOptions.Left, true);

        RectTransform buyRect = CreateRect("Buy", card);
        SetTopLeft(buyRect, width - 16f - 130f, (height - 34f) * 0.5f, 130f, 34f);

        item.BuyButton = MakeButton(buyRect, accentButtonSprite, ButtonColors(), () => BuyCounter(item));

        RectTransform buyLabelRect = CreateRect("Label", buyRect);
        Stretch(buyLabelRect);
        item.BuyLabel = AddText(buyLabelRect, "BUY " + item.Definition.Price, 20f, TextOnAccent, TextAlignmentOptions.Center, true);
    }

    private void BuildGameOver(Transform root)
    {
        RectTransform dim = CreateRect("GameOverDim", root);
        Stretch(dim);
        Image dimImage = AddImage(dim, null, Image.Type.Simple, true);
        dimImage.color = new Color(0f, 0f, 0f, 0.72f);
        gameOverDimRoot = dim.gameObject;

        RectTransform card = CreateRect("GameOverCard", root);
        SetCentered(card, 0f, -40f, 900f, 560f);
        AddImage(card, panelSprite, Image.Type.Sliced, true);
        gameOverRoot = card.gameObject;

        RectTransform title = CreateRect("Title", card);
        SetTopLeft(title, 0f, 46f, 900f, 110f);
        gameOverTitleLabel = AddText(title, "ROUND OVER", 74f, TextMain, TextAlignmentOptions.Center, true);
        gameOverTitleLabel.characterSpacing = 6f;

        RectTransform accentLine = CreateRect("AccentLine", card);
        SetTopLeft(accentLine, 390f, 162f, 120f, 6f);
        AddImage(accentLine, barSprite, Image.Type.Simple, false);

        RectTransform deliveredTitle = CreateRect("DeliveredTitle", card);
        SetTopLeft(deliveredTitle, 0f, 176f, 900f, 40f);
        gameOverScoreTitle = AddText(deliveredTitle, "ROUND SCORE", 26f, TextMuted, TextAlignmentOptions.Center, true);
        gameOverScoreTitle.characterSpacing = 8f;

        RectTransform deliveredValue = CreateRect("DeliveredValue", card);
        SetTopLeft(deliveredValue, 0f, 210f, 900f, 110f);
        deliveredLabel = AddText(deliveredValue, "0 / 0", 88f, TextMain, TextAlignmentOptions.Center, true);

        RectTransform hintRect = CreateRect("Hint", card);
        SetTopLeft(hintRect, 60f, 322f, 780f, 40f);
        gameOverHintLabel = AddText(hintRect, string.Empty, 22f, TextMuted, TextAlignmentOptions.Center, true);
        gameOverHintLabel.characterSpacing = 4f;

        RectTransform restartRect = CreateRect("RestartButton", card);
        SetTopLeft(restartRect, 190f, 390f, 520f, 110f);
        MakeButton(restartRect, accentButtonSprite, ButtonColors(), RestartGame);

        RectTransform restartLabelRect = CreateRect("Label", restartRect);
        Stretch(restartLabelRect);
        restartLabel = AddText(restartLabelRect, "NEXT ROUND", 44f, TextOnAccent, TextAlignmentOptions.Center, true);
        restartLabel.characterSpacing = 6f;
    }

    private void AddTriangle(RectTransform parent, float buttonSize, float rotation)
    {
        RectTransform icon = CreateRect("Icon", parent);
        SetCentered(icon, 0f, 0f, buttonSize * 0.42f, buttonSize * 0.42f);
        icon.localRotation = Quaternion.Euler(0f, 0f, rotation);

        Image image = AddImage(icon, triangleSprite, Image.Type.Simple, false);
        image.color = Accent;
    }

    // ================================================================== ui helpers

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject created = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)created.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetCentered(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static Image AddImage(RectTransform rect, Sprite sprite, Image.Type type, bool raycast)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = Color.white;
        image.raycastTarget = raycast;
        image.pixelsPerUnitMultiplier = 1f;
        return image;
    }

    private static TextMeshProUGUI AddText(RectTransform rect, string value, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;

        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static ColorBlock ButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.98f, 0.93f, 1f);
        colors.pressedColor = new Color(0.88f, 0.84f, 0.76f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.28f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        return colors;
    }

    private static Button MakeButton(RectTransform rect, Sprite sprite, ColorBlock colors, UnityEngine.Events.UnityAction onClick)
    {
        Image image = AddImage(rect, sprite, Image.Type.Sliced, true);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = colors;

        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ================================================================== generated sprites

    private Sprite CreateRoundedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, bool sliced)
    {
        Sprite sprite = PeakUiStyle.CreateRoundedSprite(size, radius, fill, stroke, strokeWidth, sliced);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }


    /// <summary>Rounded panel with a dashed outline, like the hand drawn frames of PEAK.</summary>
    private Sprite CreateDashedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, int dashes, bool sliced)
    {
        Sprite sprite = PeakUiStyle.CreateDashedSprite(size, radius, fill, stroke, strokeWidth, dashes, sliced);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }


    /// <summary>Scout style ribbon: a filled banner with a notch cut into both ends.</summary>
    private Sprite CreateRibbonSprite(int width, int height, int notch, Color fill, Color shade)
    {
        Sprite sprite = PeakUiStyle.CreateRibbonSprite(width, height, notch, fill, shade);
        if (sprite != null) ownedTextures.Add(sprite.texture);
        return sprite;
    }

    private Sprite CreateFrameSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };

        Color32[] pixels = new Color32[size * size];
        int border = Mathf.Max(4, size / 20);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onBorder = x < border || y < border || x >= size - border || y >= size - border;
                pixels[y * size + x] = onBorder
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(255, 255, 255, 46);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        ownedTextures.Add(texture);

        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private Sprite CreateTriangleSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int covered = 0;

                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = (x + 0.25f + 0.5f * sx) / size;
                        float v = (y + 0.25f + 0.5f * sy) / size;
                        float halfWidth = 0.42f * (0.92f - v) / 0.84f;

                        if (v >= 0.08f && v <= 0.92f && Mathf.Abs(u - 0.5f) <= halfWidth) covered++;
                    }
                }

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(covered * 255 / 4));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        ownedTextures.Add(texture);

        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
