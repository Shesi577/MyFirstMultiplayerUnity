using UnityEngine;

/// <summary>
/// Renders the chef on a hidden stage far below the menu and hands the texture to the
/// customisation panel, so the player watches the look change while picking badges.
/// The model is built from the same primitives and proportions as the player prefab
/// (body sphere at y 0.65, head sphere at y 1.513, cube eyes on the head), which means
/// <see cref="ChefCustomization.ApplyTo"/> dresses it exactly like the real chef.
/// </summary>
public sealed class ChefPreviewStage : MonoBehaviour
{
    // A free layer keeps the stage out of the menu camera and the menu lights out of the stage.
    private const int StageLayer = 30;
    private const float StageY = -1000f;

    private RenderTexture texture;
    private Camera stageCamera;
    private Transform model;
    private float yaw;

    public RenderTexture Texture => texture;

    public static ChefPreviewStage Create(int width, int height, float orthographicSize)
    {
        GameObject holder = new GameObject("ChefPreviewStage");
        holder.transform.position = new Vector3(0f, StageY, 0f);

        ChefPreviewStage stage = holder.AddComponent<ChefPreviewStage>();
        stage.Build(width, height, orthographicSize);
        return stage;
    }

    /// <summary>Dresses the model with the saved colours and items.</summary>
    public void ApplyLook()
    {
        if (model != null) ChefCustomization.ApplyTo(model.gameObject);
    }

    /// <summary>Turns the chef, driven by dragging the preview with the mouse.</summary>
    public void Rotate(float degrees)
    {
        yaw = Mathf.Repeat(yaw + degrees, 360f);
        if (model != null) model.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    public void SetActive(bool active)
    {
        if (stageCamera != null) stageCamera.enabled = active;
    }

    private void Build(int width, int height, float orthographicSize)
    {
        KeepOutOfMenuCamera();

        texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "ChefPreviewTexture",
            antiAliasing = 4,
            filterMode = FilterMode.Bilinear,
        };
        texture.Create();

        stageCamera = new GameObject("ChefPreviewCamera").AddComponent<Camera>();
        stageCamera.transform.SetParent(transform, false);
        stageCamera.transform.localPosition = new Vector3(0f, 1.25f, 3.4f);
        stageCamera.transform.LookAt(transform.position + new Vector3(0f, 1.2f, 0f));

        stageCamera.orthographic = true;
        stageCamera.orthographicSize = orthographicSize;
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color32(16, 19, 44, 255);
        stageCamera.cullingMask = 1 << StageLayer;
        stageCamera.nearClipPlane = 0.1f;
        stageCamera.farClipPlane = 12f;
        stageCamera.allowHDR = false;
        stageCamera.allowMSAA = false;
        stageCamera.targetTexture = texture;
        stageCamera.enabled = false;

        BuildLights();
        BuildModel();
    }

    private void BuildLights()
    {
        CreateLight("ChefPreviewKey", new Vector3(1.7f, 2.6f, 2.3f), 5f, new Color(1f, 0.96f, 0.9f));
        CreateLight("ChefPreviewFill", new Vector3(-1.9f, 1.5f, 1.7f), 2.5f, new Color(0.72f, 0.8f, 1f));
        CreateLight("ChefPreviewRim", new Vector3(0f, 2.2f, -2.4f), 3f, new Color(1f, 0.86f, 0.7f));
    }

    private void CreateLight(string name, Vector3 position, float intensity, Color color)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetParent(transform, false);
        holder.transform.localPosition = position;
        holder.layer = StageLayer;

        Light light = holder.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 9f;
        light.intensity = intensity;
        light.color = color;
        light.cullingMask = 1 << StageLayer;
        light.shadows = LightShadows.None;
    }

    private void BuildModel()
    {
        GameObject root = new GameObject("ChefPreview");
        root.transform.SetParent(transform, false);
        root.layer = StageLayer;

        Color skin = new Color32(240, 236, 226, 255);
        Color eye = new Color32(32, 30, 38, 255);

        CreatePart(PrimitiveType.Sphere, "Body", root.transform, new Vector3(0f, 0.65f, 0f), Vector3.one * 1.3f, skin);
        GameObject head = CreatePart(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 1.513f, 0f), Vector3.one * 0.9f, skin);

        // The eyes are children of the head in the prefab, so they are mirrored here.
        CreatePart(PrimitiveType.Cube, "Eye_L", head.transform, new Vector3(-0.16033f, 0.15222f, 0.40233f), new Vector3(0.1111f, 0.2222f, 0.1111f), eye);
        CreatePart(PrimitiveType.Cube, "Eye_R", head.transform, new Vector3(0.16033f, 0.15222f, 0.40233f), new Vector3(0.1111f, 0.2222f, 0.1111f), eye);

        model = root.transform;
        ApplyLook();
        SetLayerRecursive(root.transform);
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

    private void OnDestroy()
    {
        if (stageCamera != null) stageCamera.targetTexture = null;

        if (texture != null)
        {
            texture.Release();
            Destroy(texture);
        }
    }
}
