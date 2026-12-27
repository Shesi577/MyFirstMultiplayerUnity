using System;
using UnityEngine;

/// <summary>
/// Builds the worn chef items out of Unity primitives, so the project needs no imported props.
/// Everything is parented to the head or the body of the player model and rebuilt from scratch
/// on every apply, which keeps the look in sync with the saved prefs.
/// </summary>
public static class PlayerCosmetics
{
    /// <summary>Container name; <see cref="IsCosmetic"/> also uses it as a marker.</summary>
    public const string CosmeticRootName = "ChefCosmetics";

    private const string HeadName = "Head";
    private const string BodyName = "Body";

    private static readonly Color ToqueWhite = new Color32(242, 238, 228, 255);
    private static readonly Color CapBlue = new Color32(70, 116, 196, 255);
    private static readonly Color BeanieOrange = new Color32(214, 92, 38, 255);
    private static readonly Color DarkInk = new Color32(26, 24, 32, 255);
    private static readonly Color GlassViolet = new Color32(150, 118, 226, 255);
    private static readonly Color Chocolate = new Color32(104, 70, 46, 255);
    private static readonly Color ApronCream = new Color32(238, 234, 224, 255);
    private static readonly Color ApronNavy = new Color32(52, 66, 118, 255);
    private static readonly Color ToqueBand = new Color32(46, 53, 100, 255);
    private static readonly Color PackTeal = new Color32(72, 172, 176, 255);
    private static readonly Color BadgeGold = new Color32(255, 179, 64, 255);

    /// <summary>True for any renderer that belongs to the generated cosmetics.</summary>
    public static bool IsCosmetic(Transform transform)
    {
        while (transform != null)
        {
            if (transform.name.StartsWith(CosmeticRootName, StringComparison.Ordinal)) return true;
            transform = transform.parent;
        }

        return false;
    }

    public static void Apply(GameObject player)
    {
        if (player == null) return;

        Transform head = FindTransform(player.transform, HeadName);
        Transform body = FindTransform(player.transform, BodyName);

        Clear(player.transform);

        int hat = ChefCustomization.GetItem(ChefCustomization.Slot.Hat);
        int face = ChefCustomization.GetItem(ChefCustomization.Slot.Face);
        int bodyItem = ChefCustomization.GetItem(ChefCustomization.Slot.Body);

        if (head != null)
        {
            float headSize = LocalDiameter(head, 1f);

            if (hat > 0) BuildHat(Container(head, "Hat"), hat, headSize);
            if (face > 0) BuildFace(Container(head, "Face"), face, headSize);
        }

        if (body != null)
        {
            float bodySize = LocalDiameter(body, 1.3f);

            if (bodyItem > 0) BuildBodyItem(Container(body, "Body"), bodyItem, bodySize);
        }
    }

    // ------------------------------------------------------------------ hats

    private static void BuildHat(Transform parent, int index, float u)
    {
        switch (index)
        {
            // Chef hat: a straight band with a puffy crown, the classic toque.
            case 1:
                // Navy band so the white crown still reads on a cream coloured chef.
                Part(parent, PrimitiveType.Cylinder, "Hat_Band", new Vector3(0f, u * 0.44f, 0f), new Vector3(u * 1.02f, u * 0.13f, u * 1.02f), ToqueBand);
                Part(parent, PrimitiveType.Sphere, "Hat_Crown", new Vector3(0f, u * 0.66f, 0f), new Vector3(u * 1.26f, u * 0.86f, u * 1.26f), ToqueWhite);
                Part(parent, PrimitiveType.Sphere, "Hat_Puff", new Vector3(u * 0.22f, u * 0.78f, u * 0.1f), new Vector3(u * 0.5f, u * 0.44f, u * 0.5f), ToqueWhite);
                Part(parent, PrimitiveType.Sphere, "Hat_Puff", new Vector3(-u * 0.24f, u * 0.76f, -u * 0.08f), new Vector3(u * 0.46f, u * 0.42f, u * 0.46f), ToqueWhite);
                break;

            // Cap: rounded crown with a peak over the face.
            case 2:
                Part(parent, PrimitiveType.Sphere, "Cap_Crown", new Vector3(0f, u * 0.52f, 0f), new Vector3(u * 1.12f, u * 0.66f, u * 1.12f), CapBlue);
                Part(parent, PrimitiveType.Cube, "Cap_Peak", new Vector3(0f, u * 0.42f, u * 0.54f), new Vector3(u * 0.86f, u * 0.06f, u * 0.5f), CapBlue);
                break;

            // Beanie: snug cap with a rolled edge and a pom on top.
            case 3:
                Part(parent, PrimitiveType.Sphere, "Beanie_Crown", new Vector3(0f, u * 0.46f, 0f), new Vector3(u * 1.08f, u * 0.78f, u * 1.08f), BeanieOrange);
                Part(parent, PrimitiveType.Cylinder, "Beanie_Brim", new Vector3(0f, u * 0.3f, 0f), new Vector3(u * 1.1f, u * 0.07f, u * 1.1f), BeanieOrange);
                Part(parent, PrimitiveType.Sphere, "Beanie_Pom", new Vector3(0f, u * 0.9f, 0f), new Vector3(u * 0.24f, u * 0.24f, u * 0.24f), ApronCream);
                break;
        }
    }

    // ------------------------------------------------------------------ face
    // The model has cube eyes at x = +-0.16, y = 0.15, z = 0.40 in head units, so the gear
    // is placed right on top of them and pushed slightly past the surface of the head sphere.

    private static void BuildFace(Transform parent, int index, float u)
    {
        switch (index)
        {
            // Glasses: two frames over the eyes and a thin bridge.
            case 1:
                Part(parent, PrimitiveType.Cube, "Glasses_Lens_L", new Vector3(-u * 0.16f, u * 0.15f, u * 0.46f), new Vector3(u * 0.23f, u * 0.23f, u * 0.05f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "Glasses_Lens_R", new Vector3(u * 0.16f, u * 0.15f, u * 0.46f), new Vector3(u * 0.23f, u * 0.23f, u * 0.05f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "Glasses_Bridge", new Vector3(0f, u * 0.16f, u * 0.47f), new Vector3(u * 0.12f, u * 0.04f, u * 0.04f), GlassViolet);
                break;

            // Moustache: two tilted blocks under the eyes.
            case 2:
                Part(parent, PrimitiveType.Cube, "Moustache_L", new Vector3(-u * 0.13f, -u * 0.04f, u * 0.46f), new Vector3(u * 0.26f, u * 0.09f, u * 0.08f), Chocolate, new Vector3(0f, 0f, 14f));
                Part(parent, PrimitiveType.Cube, "Moustache_R", new Vector3(u * 0.13f, -u * 0.04f, u * 0.46f), new Vector3(u * 0.26f, u * 0.09f, u * 0.08f), Chocolate, new Vector3(0f, 0f, -14f));
                break;

            // Shades: one wide dark visor over both eyes, with temples along the head.
            case 3:
                Part(parent, PrimitiveType.Cube, "Shades_Visor", new Vector3(0f, u * 0.15f, u * 0.46f), new Vector3(u * 0.78f, u * 0.17f, u * 0.06f), DarkInk);
                Part(parent, PrimitiveType.Cube, "Shades_Temple_L", new Vector3(-u * 0.44f, u * 0.15f, u * 0.28f), new Vector3(u * 0.05f, u * 0.06f, u * 0.36f), DarkInk);
                Part(parent, PrimitiveType.Cube, "Shades_Temple_R", new Vector3(u * 0.44f, u * 0.15f, u * 0.28f), new Vector3(u * 0.05f, u * 0.06f, u * 0.36f), DarkInk);
                break;
        }
    }

    // ------------------------------------------------------------------ body
    // Same story on the body sphere: the gear sits just outside the surface at z = 0.5.

    private static void BuildBodyItem(Transform parent, int index, float u)
    {
        switch (index)
        {
            // Apron: a navy panel with a pocket, strapped across the round belly.
            case 1:
                Part(parent, PrimitiveType.Cube, "Apron_Panel", new Vector3(0f, -u * 0.06f, u * 0.5f), new Vector3(u * 0.66f, u * 0.82f, u * 0.07f), ApronNavy);
                Part(parent, PrimitiveType.Cube, "Apron_Pocket", new Vector3(0f, -u * 0.2f, u * 0.54f), new Vector3(u * 0.5f, u * 0.3f, u * 0.05f), ApronNavy);
                Part(parent, PrimitiveType.Cube, "Apron_Strap", new Vector3(0f, u * 0.38f, u * 0.36f), new Vector3(u * 0.34f, u * 0.07f, u * 0.07f), ApronCream);
                break;

            // Backpack: a box on the back with a folded flap on top.
            case 2:
                Part(parent, PrimitiveType.Cube, "Backpack_Bag", new Vector3(0f, u * 0.06f, -u * 0.46f), new Vector3(u * 0.6f, u * 0.62f, u * 0.3f), PackTeal);
                Part(parent, PrimitiveType.Cube, "Backpack_Flap", new Vector3(0f, u * 0.36f, -u * 0.46f), new Vector3(u * 0.64f, u * 0.16f, u * 0.34f), DarkInk);
                break;

            // Badge: a small round pin on the chest, like the ones PEAK hands out.
            case 3:
                Part(parent, PrimitiveType.Cylinder, "Badge_Rim", new Vector3(u * 0.2f, u * 0.14f, u * 0.485f), new Vector3(u * 0.26f, u * 0.015f, u * 0.26f), DarkInk, new Vector3(90f, 0f, 0f));
                Part(parent, PrimitiveType.Cylinder, "Badge_Plate", new Vector3(u * 0.2f, u * 0.14f, u * 0.5f), new Vector3(u * 0.22f, u * 0.02f, u * 0.22f), BadgeGold, new Vector3(90f, 0f, 0f));
                break;
        }
    }

    // ------------------------------------------------------------------ plumbing

    private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
    {
        return Part(parent, type, name, position, scale, color, Vector3.zero);
    }

    private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, Vector3 eulerAngles)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localEulerAngles = eulerAngles;
        part.transform.localScale = scale;

        // Primitives come with colliders; the chef must not bump into his own hat.
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.Destroy(collider);

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        return part;
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.name = "ChefCosmetic";

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.2f);

        return material;
    }

    private static Transform Container(Transform parent, string label)
    {
        GameObject container = new GameObject(CosmeticRootName + "_" + label);
        container.transform.SetParent(parent, false);
        return container.transform;
    }

    private static void Clear(Transform player)
    {
        Transform[] all = player.GetComponentsInChildren<Transform>(true);
        for (int i = all.Length - 1; i >= 0; i--)
        {
            Transform target = all[i];
            if (target == null) continue;
            if (!target.name.StartsWith(CosmeticRootName, StringComparison.Ordinal)) continue;
            UnityEngine.Object.Destroy(target.gameObject);
        }
    }

    private static Transform FindTransform(Transform root, string name)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (string.Equals(all[i].name, name, StringComparison.OrdinalIgnoreCase)) return all[i];
        }

        return null;
    }

    /// <summary>Diameter of the mesh in the local units of <paramref name="anchor"/>.</summary>
    private static float LocalDiameter(Transform anchor, float fallback)
    {
        MeshFilter filter = anchor.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null) return filter.sharedMesh.bounds.size.x;

        Renderer renderer = anchor.GetComponent<Renderer>();
        if (renderer != null) return renderer.localBounds.size.x;

        return fallback;
    }
}
