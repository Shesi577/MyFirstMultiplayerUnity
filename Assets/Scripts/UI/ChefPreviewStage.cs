using UnityEngine;

/// <summary>
/// The locker room the chef gets dressed in: a wooden changing room built from primitives on a
/// hidden layer far below the menu, lit by four lamps and rendered by its own camera. The camera
/// draws straight to the screen (no render texture), so the room becomes the backdrop of the whole
/// dress up board; closing the board only switches the camera off and the menu shows through again.
/// </summary>
public sealed class ChefPreviewStage : MonoBehaviour
{
    // A free layer keeps the room out of the menu camera and the menu lights out of the room.
    private const int StageLayer = 30;
    private const float StageY = -1000f;

    private static readonly Color FloorStone = new Color32(46, 50, 74, 255);
    private static readonly Color WallNavy = new Color32(34, 38, 66, 255);
    private static readonly Color LockerBody = new Color32(58, 74, 118, 255);
    private static readonly Color LockerDoor = new Color32(74, 94, 148, 255);
    private static readonly Color LockerDark = new Color32(30, 34, 58, 255);
    private static readonly Color Brass = new Color32(203, 160, 84, 255);
    private static readonly Color Wood = new Color32(124, 94, 62, 255);
    private static readonly Color WoodDark = new Color32(92, 68, 44, 255);
    private static readonly Color RugBrick = new Color32(150, 74, 52, 255);
    private static readonly Color MirrorGlass = new Color32(176, 196, 214, 255);
    private static readonly Color Cream = new Color32(242, 238, 228, 255);
    private static readonly Color AccentOrange = new Color32(226, 98, 42, 255);
    private static readonly Color StageBase = new Color32(30, 34, 60, 255);
    private static readonly Color SkinTone = new Color32(240, 236, 226, 255);
    private static readonly Color EyeInk = new Color32(32, 30, 38, 255);

    private Camera stageCamera;
    private GameObject roomRoot;
    private Transform model;
    private float yaw;

    /// <summary>Builds the studio once; it starts hidden and cheap, with its camera switched off.</summary>
    public static ChefPreviewStage CreateStudio()
    {
        GameObject holder = new GameObject("ChefLockerRoom");
        holder.transform.position = new Vector3(0f, StageY, 0f);

        ChefPreviewStage stage = holder.AddComponent<ChefPreviewStage>();
        stage.Build();
        return stage;
    }

    /// <summary>Dresses the model with the saved colours and items.</summary>
    public void ApplyLook()
    {
        if (model != null) ChefCustomization.ApplyTo(model.gameObject);
    }

    /// <summary>Turns the chef on his turntable, driven by dragging anywhere on the board.</summary>
    public void Rotate(float degrees)
    {
        yaw = Mathf.Repeat(yaw + degrees, 360f);
        if (model != null) model.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    /// <summary>
    /// Switches the whole room off instead of only the camera: closed board means no lights to
    /// evaluate and no renderers to cull, which keeps the menu frame cheap.
    /// </summary>
    public void SetActive(bool active)
    {
        if (stageCamera != null) stageCamera.enabled = active;
        if (roomRoot != null && roomRoot.activeSelf != active) roomRoot.SetActive(active);

        if (active) return;

        // Board closed: hand the screen straight back to the menu camera, so the view can never
        // stay on the empty locker room.
        Camera menuCamera = Camera.main;
        if (menuCamera != null && !menuCamera.enabled) menuCamera.enabled = true;
    }

    private void Build()
    {
        KeepOutOfMenuCamera();

        stageCamera = new GameObject("ChefStudioCamera").AddComponent<Camera>();
        stageCamera.transform.SetParent(transform, false);
        stageCamera.transform.localPosition = new Vector3(1f, 1.6f, 3.9f);
        stageCamera.transform.LookAt(transform.position + new Vector3(0f, 1.05f, 0f));

        stageCamera.orthographic = false;
        stageCamera.fieldOfView = 40f;
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color32(17, 20, 44, 255);
        stageCamera.cullingMask = 1 << StageLayer;
        stageCamera.nearClipPlane = 0.1f;
        stageCamera.farClipPlane = 30f;
        stageCamera.allowHDR = false;
        stageCamera.allowMSAA = true;
        // Above the menu camera, so the room covers the menu while the board is open.
        stageCamera.depth = 5f;
        stageCamera.enabled = false;

        roomRoot = new GameObject("LockerRoomGeometry");
        roomRoot.transform.SetParent(transform, false);
        roomRoot.layer = StageLayer;

        BuildLights();
        BuildRoom();
        BuildModel();
    }

    private void BuildLights()
    {
        CreateLight("ChefStudioKey", new Vector3(2.1f, 2.8f, 2.4f), 7f, 14f, new Color(1f, 0.95f, 0.88f));
        CreateLight("ChefStudioFill", new Vector3(-2.4f, 1.9f, 1.7f), 3.2f, 12f, new Color(0.72f, 0.8f, 1f));
        CreateLight("ChefStudioRim", new Vector3(0f, 2.5f, -1.7f), 4.5f, 11f, new Color(1f, 0.84f, 0.68f));
        CreateLight("ChefStudioLamp", new Vector3(0f, 3.1f, 0.3f), 3.5f, 9f, new Color(1f, 0.92f, 0.8f));
    }

    private void CreateLight(string name, Vector3 position, float intensity, float range, Color color)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetParent(roomRoot != null ? roomRoot.transform : transform, false);
        holder.transform.localPosition = position;
        holder.layer = StageLayer;

        Light light = holder.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = range;
        light.intensity = intensity;
        light.color = color;
        light.cullingMask = 1 << StageLayer;
        light.shadows = LightShadows.None;
    }

    // ------------------------------------------------------------------ the room

    private void BuildRoom()
    {
        // Shell: floor, three walls and a ceiling so the lights stay inside the room.
        Room(PrimitiveType.Cube, "Floor", new Vector3(0f, -0.1f, 0.4f), new Vector3(9f, 0.2f, 9f), FloorStone);
        Room(PrimitiveType.Cube, "WallBack", new Vector3(0f, 2f, -2.6f), new Vector3(9f, 4.4f, 0.2f), WallNavy);
        Room(PrimitiveType.Cube, "WallLeft", new Vector3(-3.4f, 2f, 1.3f), new Vector3(0.2f, 4.4f, 8f), WallNavy);
        Room(PrimitiveType.Cube, "WallRight", new Vector3(3.4f, 2f, 1.3f), new Vector3(0.2f, 4.4f, 8f), WallNavy);
        Room(PrimitiveType.Cube, "Ceiling", new Vector3(0f, 3.7f, 0.4f), new Vector3(9f, 0.2f, 9f), LockerDark);

        // Four lockers with doors, handles, vents and number plates.
        for (int i = 0; i < 4; i++)
        {
            float x = -1.5f + i;

            Room(PrimitiveType.Cube, "Locker", new Vector3(x, 1.2f, -2.35f), new Vector3(0.9f, 2.4f, 0.5f), LockerBody);
            Room(PrimitiveType.Cube, "LockerDoor", new Vector3(x, 1.2f, -2.08f), new Vector3(0.82f, 2.2f, 0.06f), LockerDoor);
            Room(PrimitiveType.Cube, "LockerHandle", new Vector3(x + 0.3f, 1.25f, -2.02f), new Vector3(0.06f, 0.3f, 0.06f), Brass);
            Room(PrimitiveType.Cube, "LockerPlate", new Vector3(x, 0.55f, -2.02f), new Vector3(0.2f, 0.13f, 0.03f), Cream);

            for (int vent = 0; vent < 3; vent++)
            {
                Room(
                    PrimitiveType.Cube,
                    "LockerVent",
                    new Vector3(x, 2.02f - vent * 0.07f, -2.02f),
                    new Vector3(0.42f, 0.03f, 0.03f),
                    LockerDark);
            }
        }

        // Bench in front of the lockers and a rug with the turntable the chef stands on.
        Room(PrimitiveType.Cube, "BenchSeat", new Vector3(0f, 0.46f, -1.55f), new Vector3(2.5f, 0.14f, 0.62f), Wood);
        Room(PrimitiveType.Cube, "BenchLegL", new Vector3(-1f, 0.22f, -1.55f), new Vector3(0.14f, 0.45f, 0.5f), WoodDark);
        Room(PrimitiveType.Cube, "BenchLegR", new Vector3(1f, 0.22f, -1.55f), new Vector3(0.14f, 0.45f, 0.5f), WoodDark);

        Room(PrimitiveType.Cylinder, "Rug", new Vector3(0f, 0.02f, 0f), new Vector3(3.3f, 0.015f, 3.3f), RugBrick);
        Room(PrimitiveType.Cylinder, "Turntable", new Vector3(0f, 0.04f, 0f), new Vector3(2.1f, 0.03f, 2.1f), StageBase);

        // Mirror and a towel on the side walls, crates in the corner, lamp on the ceiling.
        Room(PrimitiveType.Cube, "MirrorFrame", new Vector3(-3.29f, 1.5f, 0.4f), new Vector3(0.1f, 1.8f, 1.4f), Brass);
        Room(PrimitiveType.Cube, "MirrorGlass", new Vector3(-3.21f, 1.5f, 0.4f), new Vector3(0.04f, 1.62f, 1.22f), MirrorGlass);

        Room(PrimitiveType.Cube, "Towel", new Vector3(3.24f, 1.5f, 0.8f), new Vector3(0.08f, 0.7f, 0.45f), Cream);
        Room(PrimitiveType.Cube, "TowelRail", new Vector3(3.22f, 1.88f, 0.8f), new Vector3(0.06f, 0.06f, 0.55f), Brass);

        Room(PrimitiveType.Cube, "CrateLow", new Vector3(2.6f, 0.29f, -1.2f), new Vector3(0.58f, 0.58f, 0.58f), Wood);
        Room(PrimitiveType.Cube, "CrateHigh", new Vector3(2.55f, 0.83f, -1.25f), new Vector3(0.46f, 0.46f, 0.46f), WoodDark);

        Room(PrimitiveType.Cylinder, "Lamp", new Vector3(0f, 3.4f, 0.3f), new Vector3(0.6f, 0.04f, 0.6f), Cream);
        Room(PrimitiveType.Cylinder, "LampCord", new Vector3(0f, 3.55f, 0.3f), new Vector3(0.04f, 0.1f, 0.04f), LockerDark);

        // Sign above the lockers: orange plate with a cream stripe, like the board ribbons.
        Room(PrimitiveType.Cube, "Sign", new Vector3(0f, 2.78f, -2.42f), new Vector3(2.7f, 0.42f, 0.06f), AccentOrange);
        Room(PrimitiveType.Cube, "SignStripe", new Vector3(0f, 2.78f, -2.38f), new Vector3(2.2f, 0.1f, 0.04f), Cream);
    }

    // ------------------------------------------------------------------ the chef

    private void BuildModel()
    {
        GameObject root = new GameObject("ChefPreview");
        root.transform.SetParent(transform, false);
        root.layer = StageLayer;

        CreatePart(PrimitiveType.Sphere, "Body", root.transform, new Vector3(0f, 0.65f, 0f), Vector3.one * 1.3f, SkinTone);
        GameObject head = CreatePart(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.513f, 0f), Vector3.one * 0.9f, SkinTone);

        // The eyes are children of the head in the prefab, so they are mirrored here.
        CreatePart(PrimitiveType.Cube, "Eye_L", head.transform, new Vector3(-0.16033f, 0.15222f, 0.40233f), new Vector3(0.1111f, 0.2222f, 0.1111f), EyeInk);
        CreatePart(PrimitiveType.Cube, "Eye_R", head.transform, new Vector3(0.16033f, 0.15222f, 0.40233f), new Vector3(0.1111f, 0.2222f, 0.1111f), EyeInk);

        model = root.transform;
        ApplyLook();
        SetLayerRecursive(root.transform);
    }

    // ------------------------------------------------------------------ plumbing

    private void Room(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(roomRoot != null ? roomRoot.transform : transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.layer = StageLayer;

        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        MeshRenderer renderer = part.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = PlayerCosmetics.CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }

    private GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.layer = StageLayer;

        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        MeshRenderer renderer = part.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = PlayerCosmetics.CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        return part;
    }

    private static void SetLayerRecursive(Transform root)
    {
        root.gameObject.layer = StageLayer;
        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursive(root.GetChild(i));
        }
    }

    private static void KeepOutOfMenuCamera()
    {
        Camera menuCamera = Camera.main;
        if (menuCamera == null) return;

        menuCamera.cullingMask &= ~(1 << StageLayer);
    }
}
