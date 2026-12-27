using System;
using System.Collections.Generic;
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
    private static readonly Color ToquePleat = new Color32(226, 222, 212, 255);
    private static readonly Color CapDark = new Color32(46, 84, 156, 255);
    private static readonly Color BeanieDark = new Color32(168, 66, 26, 255);
    private static readonly Color LensGlass = new Color32(36, 44, 70, 255);
    private static readonly Color ApronTrim = new Color32(88, 108, 172, 255);
    private static readonly Color StrapInk = new Color32(38, 44, 52, 255);
    private static readonly Color BucketSand = new Color32(222, 196, 140, 255);
    private static readonly Color BucketBand = new Color32(150, 124, 88, 255);
    private static readonly Color Rust = new Color32(196, 72, 60, 255);
    private static readonly Color RustDark = new Color32(156, 52, 44, 255);
    private static readonly Color CrownDark = new Color32(198, 136, 42, 255);
    private static readonly Color HatInk = new Color32(32, 30, 44, 255);
    private static readonly Color BeardDark = new Color32(78, 52, 34, 255);
    private static readonly Color PatchBlack = new Color32(24, 22, 30, 255);
    private static readonly Color LensAmber = new Color32(240, 168, 72, 255);
    private static readonly Color CapeCrimson = new Color32(176, 48, 58, 255);
    private static readonly Color CapeDark = new Color32(128, 32, 42, 255);

    // Last outfit that was built, so picking a colour does not rebuild every part.
    private static GameObject appliedPlayer;
    private static int appliedHat = -1;
    private static int appliedFace = -1;
    private static int appliedBody = -1;

    // One material per colour, shared by the chef, the room and every prop.
    private static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();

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

        int hat = ChefCustomization.GetItem(ChefCustomization.Slot.Hat);
        int face = ChefCustomization.GetItem(ChefCustomization.Slot.Face);
        int bodyItem = ChefCustomization.GetItem(ChefCustomization.Slot.Body);

        // Same chef, same outfit: nothing to tear down, which is the common case while the player
        // only cycles through colours.
        if (appliedPlayer == player
            && appliedHat == hat
            && appliedFace == face
            && appliedBody == bodyItem
            && (hat + face + bodyItem == 0 || HasCosmetics(player.transform)))
        {
            return;
        }

        Transform head = FindTransform(player.transform, HeadName);
        Transform body = FindTransform(player.transform, BodyName);

        Clear(player.transform);

        appliedPlayer = player;
        appliedHat = hat;
        appliedFace = face;
        appliedBody = bodyItem;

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
    // All sizes are multiples of the head diameter u, so the gear scales with the model.
    // The head sphere has a radius of u * 0.5 and its surface sits at y = u * 0.5 on top.

    private static void BuildHat(Transform parent, int index, float u)
    {
        switch (index)
        {
            // Chef hat: navy band, piping, a crown and a ring of folded puffs on top.
            case 1:
                Part(parent, PrimitiveType.Cylinder, "Hat_Band", new Vector3(0f, u * 0.43f, 0f), new Vector3(u * 1.03f, u * 0.07f, u * 1.03f), ToqueBand);
                Part(parent, PrimitiveType.Cylinder, "Hat_Piping", new Vector3(0f, u * 0.5f, 0f), new Vector3(u * 1.05f, u * 0.012f, u * 1.05f), ToqueWhite);
                Part(parent, PrimitiveType.Sphere, "Hat_Crown", new Vector3(0f, u * 0.62f, 0f), new Vector3(u * 1.1f, u * 0.55f, u * 1.1f), ToqueWhite);

                // A ring of overlapping puffs reads as the folds of the cloth from every side.
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f;
                    float rad = angle * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(rad) * u * 0.4f, u * 0.68f, Mathf.Cos(rad) * u * 0.4f);
                    Color shade = i % 2 == 0 ? ToqueWhite : ToquePleat;
                    Part(parent, PrimitiveType.Sphere, "Hat_Fold", offset, new Vector3(u * 0.5f, u * 0.44f, u * 0.5f), shade);
                }

                Part(parent, PrimitiveType.Sphere, "Hat_Puff", new Vector3(0f, u * 0.86f, 0f), new Vector3(u * 0.62f, u * 0.4f, u * 0.62f), ToqueWhite);
                break;

            // Cap: dome with a seam, a peak over the face, a button on the crown and a strap.
            case 2:
                Part(parent, PrimitiveType.Sphere, "Cap_Dome", new Vector3(0f, u * 0.52f, 0f), new Vector3(u * 1.12f, u * 0.68f, u * 1.12f), CapBlue);
                Part(parent, PrimitiveType.Cube, "Cap_Seam", new Vector3(0f, u * 0.62f, 0f), new Vector3(u * 0.06f, u * 0.24f, u * 1.1f), CapDark);
                Part(parent, PrimitiveType.Cube, "Cap_Peak", new Vector3(0f, u * 0.4f, u * 0.52f), new Vector3(u * 0.9f, u * 0.06f, u * 0.52f), CapDark);
                Part(parent, PrimitiveType.Sphere, "Cap_Button", new Vector3(0f, u * 0.86f, 0f), new Vector3(u * 0.12f, u * 0.09f, u * 0.12f), CapDark);
                Part(parent, PrimitiveType.Cube, "Cap_Buckle", new Vector3(0f, u * 0.46f, -u * 0.54f), new Vector3(u * 0.3f, u * 0.06f, u * 0.05f), ToqueWhite);
                break;

            // Beanie: snug crown, rolled brim, two knit stripes and a pom on a short cord.
            case 3:
                Part(parent, PrimitiveType.Sphere, "Beanie_Crown", new Vector3(0f, u * 0.46f, 0f), new Vector3(u * 1.08f, u * 0.8f, u * 1.08f), BeanieOrange);
                Part(parent, PrimitiveType.Cylinder, "Beanie_Brim", new Vector3(0f, u * 0.29f, 0f), new Vector3(u * 1.12f, u * 0.08f, u * 1.12f), BeanieDark);
                Part(parent, PrimitiveType.Cylinder, "Beanie_Stripe", new Vector3(0f, u * 0.52f, 0f), new Vector3(u * 1.07f, u * 0.016f, u * 1.07f), BeanieDark);
                Part(parent, PrimitiveType.Cylinder, "Beanie_Stripe", new Vector3(0f, u * 0.66f, 0f), new Vector3(u * 0.98f, u * 0.014f, u * 0.98f), BeanieDark);
                Part(parent, PrimitiveType.Cylinder, "Beanie_Cord", new Vector3(0f, u * 0.84f, 0f), new Vector3(u * 0.1f, u * 0.05f, u * 0.1f), BeanieDark);
                Part(parent, PrimitiveType.Sphere, "Beanie_Pom", new Vector3(0f, u * 0.94f, 0f), new Vector3(u * 0.26f, u * 0.24f, u * 0.26f), ApronCream);
                break;

            // Bucket hat: soft crown, wide floppy brim, a band and the little chin strap.
            case 4:
                Part(parent, PrimitiveType.Cylinder, "Bucket_Crown", new Vector3(0f, u * 0.58f, 0f), new Vector3(u * 0.92f, u * 0.12f, u * 0.92f), BucketSand);
                Part(parent, PrimitiveType.Sphere, "Bucket_Top", new Vector3(0f, u * 0.7f, 0f), new Vector3(u * 0.88f, u * 0.16f, u * 0.88f), BucketSand);
                Part(parent, PrimitiveType.Cylinder, "Bucket_Brim", new Vector3(0f, u * 0.45f, 0f), new Vector3(u * 1.34f, u * 0.022f, u * 1.34f), BucketSand);
                Part(parent, PrimitiveType.Cylinder, "Bucket_BrimEdge", new Vector3(0f, u * 0.43f, 0f), new Vector3(u * 1.36f, u * 0.008f, u * 1.36f), BucketBand);
                Part(parent, PrimitiveType.Cylinder, "Bucket_Band", new Vector3(0f, u * 0.5f, 0f), new Vector3(u * 0.95f, u * 0.03f, u * 0.95f), BucketBand);
                Part(parent, PrimitiveType.Cube, "Bucket_Strap", new Vector3(0f, u * 0.46f, u * 0.62f), new Vector3(u * 0.1f, u * 0.024f, u * 0.14f), StrapInk);
                break;

            // Bandana: wrapped cloth with a knot and two tails at the back, plus a few dots.
            case 5:
                Part(parent, PrimitiveType.Cylinder, "Bandana_Wrap", new Vector3(0f, u * 0.3f, 0f), new Vector3(u * 1.05f, u * 0.06f, u * 1.05f), Rust);
                Part(parent, PrimitiveType.Cylinder, "Bandana_Hem", new Vector3(0f, u * 0.22f, 0f), new Vector3(u * 1.03f, u * 0.014f, u * 1.03f), RustDark);
                Part(parent, PrimitiveType.Sphere, "Bandana_Knot", new Vector3(0f, u * 0.28f, -u * 0.52f), new Vector3(u * 0.18f, u * 0.16f, u * 0.16f), RustDark);
                Part(parent, PrimitiveType.Cube, "Bandana_Tail_L", new Vector3(-u * 0.1f, u * 0.13f, -u * 0.56f), new Vector3(u * 0.11f, u * 0.24f, u * 0.05f), Rust, new Vector3(0f, 0f, 20f));
                Part(parent, PrimitiveType.Cube, "Bandana_Tail_R", new Vector3(u * 0.13f, u * 0.1f, -u * 0.55f), new Vector3(u * 0.11f, u * 0.28f, u * 0.05f), Rust, new Vector3(0f, 0f, -16f));
                Part(parent, PrimitiveType.Cube, "Bandana_Dot", new Vector3(u * 0.3f, u * 0.31f, u * 0.47f), new Vector3(u * 0.08f, u * 0.05f, u * 0.03f), ApronCream);
                Part(parent, PrimitiveType.Cube, "Bandana_Dot", new Vector3(-u * 0.26f, u * 0.29f, u * 0.49f), new Vector3(u * 0.06f, u * 0.04f, u * 0.03f), ApronCream);
                break;

            // Crown: gold ring, five spikes with bead tips and a gem in the middle.
            case 6:
                Part(parent, PrimitiveType.Cylinder, "Crown_Ring", new Vector3(0f, u * 0.52f, 0f), new Vector3(u * 0.76f, u * 0.07f, u * 0.76f), BadgeGold);
                Part(parent, PrimitiveType.Cylinder, "Crown_Rim", new Vector3(0f, u * 0.45f, 0f), new Vector3(u * 0.79f, u * 0.02f, u * 0.79f), CrownDark);
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * 72f;
                    float rad = angle * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Sin(rad) * u * 0.3f, u * 0.66f, Mathf.Cos(rad) * u * 0.3f);
                    Part(parent, PrimitiveType.Cube, "Crown_Spike", offset, new Vector3(u * 0.09f, u * 0.2f, u * 0.09f), BadgeGold, new Vector3(0f, angle, 0f));
                    Vector3 tip = new Vector3(Mathf.Sin(rad) * u * 0.3f, u * 0.76f, Mathf.Cos(rad) * u * 0.3f);
                    Part(parent, PrimitiveType.Sphere, "Crown_Bead", tip, new Vector3(u * 0.1f, u * 0.09f, u * 0.1f), CrownDark);
                }
                Part(parent, PrimitiveType.Sphere, "Crown_Gem", new Vector3(0f, u * 0.5f, u * 0.36f), new Vector3(u * 0.12f, u * 0.1f, u * 0.06f), BeanieOrange);
                break;

            // Top hat: wide brim, tall crown, violet band and a small buckle.
            case 7:
                Part(parent, PrimitiveType.Cylinder, "TopHat_Brim", new Vector3(0f, u * 0.44f, 0f), new Vector3(u * 1.3f, u * 0.018f, u * 1.3f), HatInk);
                Part(parent, PrimitiveType.Cylinder, "TopHat_Crown", new Vector3(0f, u * 0.73f, 0f), new Vector3(u * 0.78f, u * 0.15f, u * 0.78f), HatInk);
                Part(parent, PrimitiveType.Sphere, "TopHat_Top", new Vector3(0f, u * 0.88f, 0f), new Vector3(u * 0.78f, u * 0.06f, u * 0.78f), HatInk);
                Part(parent, PrimitiveType.Cylinder, "TopHat_Band", new Vector3(0f, u * 0.58f, 0f), new Vector3(u * 0.8f, u * 0.035f, u * 0.8f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "TopHat_Buckle", new Vector3(0f, u * 0.58f, u * 0.39f), new Vector3(u * 0.12f, u * 0.08f, u * 0.03f), BadgeGold);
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
            // Glasses: violet frames with darker lenses, a bridge and arms along the head.
            case 1:
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * u * 0.16f;
                    Part(parent, PrimitiveType.Cube, "Glasses_Frame", new Vector3(x, u * 0.15f, u * 0.455f), new Vector3(u * 0.26f, u * 0.26f, u * 0.05f), GlassViolet);
                    Part(parent, PrimitiveType.Cube, "Glasses_Lens", new Vector3(x, u * 0.15f, u * 0.47f), new Vector3(u * 0.19f, u * 0.19f, u * 0.03f), LensGlass);
                    Part(parent, PrimitiveType.Cube, "Glasses_Arm", new Vector3(side * u * 0.44f, u * 0.16f, u * 0.26f), new Vector3(u * 0.05f, u * 0.05f, u * 0.38f), GlassViolet);
                }
                Part(parent, PrimitiveType.Cube, "Glasses_Bridge", new Vector3(0f, u * 0.16f, u * 0.47f), new Vector3(u * 0.14f, u * 0.035f, u * 0.035f), GlassViolet);
                break;

            // Moustache: a centre block with two tilted tips under the eyes.
            case 2:
                Part(parent, PrimitiveType.Cube, "Moustache_Centre", new Vector3(0f, -u * 0.03f, u * 0.46f), new Vector3(u * 0.14f, u * 0.1f, u * 0.09f), Chocolate);
                Part(parent, PrimitiveType.Cube, "Moustache_L", new Vector3(-u * 0.17f, -u * 0.05f, u * 0.455f), new Vector3(u * 0.24f, u * 0.08f, u * 0.08f), Chocolate, new Vector3(0f, 0f, 18f));
                Part(parent, PrimitiveType.Cube, "Moustache_R", new Vector3(u * 0.17f, -u * 0.05f, u * 0.455f), new Vector3(u * 0.24f, u * 0.08f, u * 0.08f), Chocolate, new Vector3(0f, 0f, -18f));
                Part(parent, PrimitiveType.Cube, "Moustache_Edge", new Vector3(0f, -u * 0.08f, u * 0.47f), new Vector3(u * 0.42f, u * 0.02f, u * 0.06f), DarkInk);
                break;

            // Shades: dark frame bar, two glossy lenses and arms.
            case 3:
                Part(parent, PrimitiveType.Cube, "Shades_Bar", new Vector3(0f, u * 0.24f, u * 0.45f), new Vector3(u * 0.84f, u * 0.05f, u * 0.06f), DarkInk);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * u * 0.2f;
                    Part(parent, PrimitiveType.Cube, "Shades_Frame", new Vector3(x, u * 0.15f, u * 0.45f), new Vector3(u * 0.36f, u * 0.2f, u * 0.05f), DarkInk);
                    Part(parent, PrimitiveType.Cube, "Shades_Lens", new Vector3(x, u * 0.15f, u * 0.47f), new Vector3(u * 0.3f, u * 0.15f, u * 0.03f), LensGlass);
                    Part(parent, PrimitiveType.Cube, "Shades_Arm", new Vector3(side * u * 0.45f, u * 0.17f, u * 0.26f), new Vector3(u * 0.05f, u * 0.05f, u * 0.36f), DarkInk);
                }
                break;

            // Beard: chin mass, a second layer under it, moustache wings and a lip gap.
            case 4:
                Part(parent, PrimitiveType.Sphere, "Beard_Mass", new Vector3(0f, -u * 0.12f, u * 0.26f), new Vector3(u * 0.72f, u * 0.5f, u * 0.62f), Chocolate);
                Part(parent, PrimitiveType.Sphere, "Beard_Chin", new Vector3(0f, -u * 0.32f, u * 0.2f), new Vector3(u * 0.42f, u * 0.26f, u * 0.34f), BeardDark);
                Part(parent, PrimitiveType.Sphere, "Beard_Cheek_L", new Vector3(-u * 0.3f, -u * 0.02f, u * 0.3f), new Vector3(u * 0.26f, u * 0.3f, u * 0.26f), Chocolate);
                Part(parent, PrimitiveType.Sphere, "Beard_Cheek_R", new Vector3(u * 0.3f, -u * 0.02f, u * 0.3f), new Vector3(u * 0.26f, u * 0.3f, u * 0.26f), Chocolate);
                Part(parent, PrimitiveType.Cube, "Beard_Moustache_L", new Vector3(-u * 0.15f, -u * 0.01f, u * 0.47f), new Vector3(u * 0.24f, u * 0.07f, u * 0.07f), BeardDark, new Vector3(0f, 0f, 14f));
                Part(parent, PrimitiveType.Cube, "Beard_Moustache_R", new Vector3(u * 0.15f, -u * 0.01f, u * 0.47f), new Vector3(u * 0.24f, u * 0.07f, u * 0.07f), BeardDark, new Vector3(0f, 0f, -14f));
                break;

            // Monocle: gold ring on one eye with a lens and a chain running down to the body.
            case 5:
                Part(parent, PrimitiveType.Cylinder, "Monocle_Rim", new Vector3(u * 0.18f, u * 0.15f, u * 0.46f), new Vector3(u * 0.34f, u * 0.012f, u * 0.34f), BadgeGold, new Vector3(90f, 0f, 0f));
                Part(parent, PrimitiveType.Cylinder, "Monocle_Lens", new Vector3(u * 0.18f, u * 0.15f, u * 0.48f), new Vector3(u * 0.27f, u * 0.01f, u * 0.27f), LensGlass, new Vector3(90f, 0f, 0f));
                Part(parent, PrimitiveType.Cube, "Monocle_Knob", new Vector3(u * 0.45f, u * 0.07f, u * 0.42f), new Vector3(u * 0.05f, u * 0.05f, u * 0.05f), BadgeGold);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 link = new Vector3(u * (0.44f + i * 0.03f), u * (0.01f - i * 0.1f), u * (0.4f - i * 0.05f));
                    Part(parent, PrimitiveType.Cube, "Monocle_Chain", link, new Vector3(u * 0.03f, u * 0.05f, u * 0.03f), BadgeGold);
                }
                break;

            // Eye patch: a strap around the head, a black pad and a stitched cross on it.
            case 6:
                Part(parent, PrimitiveType.Cylinder, "Patch_Strap", new Vector3(0f, u * 0.19f, 0f), new Vector3(u * 1.04f, u * 0.028f, u * 1.04f), StrapInk);
                Part(parent, PrimitiveType.Cube, "Patch_Pad", new Vector3(-u * 0.17f, u * 0.16f, u * 0.45f), new Vector3(u * 0.32f, u * 0.28f, u * 0.07f), PatchBlack);
                Part(parent, PrimitiveType.Cube, "Patch_Stitch_A", new Vector3(-u * 0.17f, u * 0.16f, u * 0.49f), new Vector3(u * 0.13f, u * 0.02f, u * 0.02f), ApronCream, new Vector3(0f, 0f, 40f));
                Part(parent, PrimitiveType.Cube, "Patch_Stitch_B", new Vector3(-u * 0.17f, u * 0.16f, u * 0.49f), new Vector3(u * 0.13f, u * 0.02f, u * 0.02f), ApronCream, new Vector3(0f, 0f, -40f));
                break;

            // Goggles: thick teal strap, two dark cups with amber lenses and a brass buckle.
            case 7:
                Part(parent, PrimitiveType.Cylinder, "Goggles_Strap", new Vector3(0f, u * 0.2f, 0f), new Vector3(u * 1.07f, u * 0.055f, u * 1.07f), PackTeal);
                Part(parent, PrimitiveType.Cube, "Goggles_Bridge", new Vector3(0f, u * 0.15f, u * 0.47f), new Vector3(u * 0.12f, u * 0.06f, u * 0.07f), StrapInk);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * u * 0.19f;
                    Part(parent, PrimitiveType.Cylinder, "Goggles_Cup", new Vector3(x, u * 0.15f, u * 0.45f), new Vector3(u * 0.36f, u * 0.06f, u * 0.36f), StrapInk, new Vector3(90f, 0f, 0f));
                    Part(parent, PrimitiveType.Cylinder, "Goggles_Lens", new Vector3(x, u * 0.15f, u * 0.5f), new Vector3(u * 0.29f, u * 0.014f, u * 0.29f), LensAmber, new Vector3(90f, 0f, 0f));
                }
                Part(parent, PrimitiveType.Cube, "Goggles_Buckle", new Vector3(u * 0.52f, u * 0.2f, u * 0.1f), new Vector3(u * 0.07f, u * 0.09f, u * 0.06f), BadgeGold);
                break;
        }
    }

    // ------------------------------------------------------------------ body
    // Same story on the body sphere: the gear sits just outside the surface at z = 0.5.

    private static void BuildBodyItem(Transform parent, int index, float u)
    {
        switch (index)
        {
            // Apron: bib, panel, pocket, neck loop, waist ties and a towel.
            case 1:
                Part(parent, PrimitiveType.Cube, "Apron_Panel", new Vector3(0f, -u * 0.08f, u * 0.5f), new Vector3(u * 0.66f, u * 0.78f, u * 0.06f), ApronNavy);
                Part(parent, PrimitiveType.Cube, "Apron_Bib", new Vector3(0f, u * 0.3f, u * 0.46f), new Vector3(u * 0.4f, u * 0.28f, u * 0.06f), ApronNavy);
                Part(parent, PrimitiveType.Cube, "Apron_Loop", new Vector3(0f, u * 0.45f, u * 0.26f), new Vector3(u * 0.3f, u * 0.05f, u * 0.05f), ApronCream);
                Part(parent, PrimitiveType.Cube, "Apron_Tie_L", new Vector3(-u * 0.36f, u * 0.06f, u * 0.34f), new Vector3(u * 0.16f, u * 0.05f, u * 0.06f), ApronCream, new Vector3(0f, 24f, 0f));
                Part(parent, PrimitiveType.Cube, "Apron_Tie_R", new Vector3(u * 0.36f, u * 0.06f, u * 0.34f), new Vector3(u * 0.16f, u * 0.05f, u * 0.06f), ApronCream, new Vector3(0f, -24f, 0f));
                Part(parent, PrimitiveType.Cube, "Apron_Pocket", new Vector3(0f, -u * 0.16f, u * 0.545f), new Vector3(u * 0.4f, u * 0.24f, u * 0.03f), ApronTrim);
                Part(parent, PrimitiveType.Cube, "Apron_Towel", new Vector3(u * 0.3f, u * 0.1f, u * 0.52f), new Vector3(u * 0.14f, u * 0.28f, u * 0.04f), ApronCream);
                break;

            // Backpack: bag, lid, buckle, two shoulder straps and a bottle in the side pocket.
            case 2:
                Part(parent, PrimitiveType.Cube, "Backpack_Bag", new Vector3(0f, u * 0.06f, -u * 0.46f), new Vector3(u * 0.6f, u * 0.6f, u * 0.3f), PackTeal);
                Part(parent, PrimitiveType.Cube, "Backpack_Lid", new Vector3(0f, u * 0.33f, -u * 0.46f), new Vector3(u * 0.64f, u * 0.16f, u * 0.34f), StrapInk);
                Part(parent, PrimitiveType.Cube, "Backpack_Buckle", new Vector3(0f, u * 0.2f, -u * 0.63f), new Vector3(u * 0.1f, u * 0.08f, u * 0.04f), BadgeGold);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * u * 0.26f;
                    Part(parent, PrimitiveType.Cube, "Backpack_Strap", new Vector3(x, u * 0.2f, u * 0.36f), new Vector3(u * 0.09f, u * 0.46f, u * 0.09f), StrapInk, new Vector3(0f, 0f, side * 6f));
                }
                Part(parent, PrimitiveType.Cylinder, "Backpack_Bottle", new Vector3(u * 0.36f, -u * 0.04f, -u * 0.34f), new Vector3(u * 0.14f, u * 0.14f, u * 0.14f), BeanieOrange);
                Part(parent, PrimitiveType.Cylinder, "Backpack_BottleCap", new Vector3(u * 0.36f, u * 0.12f, -u * 0.34f), new Vector3(u * 0.08f, u * 0.02f, u * 0.08f), ToqueWhite);
                break;

            // Badge: dark rim, gold plate, cream emblem and a short ribbon underneath.
            case 3:
                Part(parent, PrimitiveType.Cylinder, "Badge_Rim", new Vector3(u * 0.2f, u * 0.14f, u * 0.483f), new Vector3(u * 0.28f, u * 0.012f, u * 0.28f), StrapInk, new Vector3(90f, 0f, 0f));
                Part(parent, PrimitiveType.Cylinder, "Badge_Plate", new Vector3(u * 0.2f, u * 0.14f, u * 0.495f), new Vector3(u * 0.24f, u * 0.012f, u * 0.24f), BadgeGold, new Vector3(90f, 0f, 0f));
                Part(parent, PrimitiveType.Cube, "Badge_Emblem", new Vector3(u * 0.2f, u * 0.14f, u * 0.505f), new Vector3(u * 0.1f, u * 0.1f, u * 0.02f), ApronCream, new Vector3(0f, 0f, 45f));
                Part(parent, PrimitiveType.Cube, "Badge_Ribbon", new Vector3(u * 0.2f, u * 0.02f, u * 0.475f), new Vector3(u * 0.16f, u * 0.12f, u * 0.02f), BeanieOrange);
                break;

            // Scarf: two wraps around the neck, a long hanging tail, a short one and fringe.
            case 4:
                Part(parent, PrimitiveType.Cylinder, "Scarf_Wrap", new Vector3(0f, u * 0.44f, 0f), new Vector3(u * 0.56f, u * 0.07f, u * 0.56f), Rust);
                Part(parent, PrimitiveType.Cylinder, "Scarf_WrapLow", new Vector3(0f, u * 0.37f, 0f), new Vector3(u * 0.74f, u * 0.05f, u * 0.74f), RustDark);
                Part(parent, PrimitiveType.Cube, "Scarf_TailLong", new Vector3(-u * 0.13f, u * 0.1f, u * 0.48f), new Vector3(u * 0.17f, u * 0.38f, u * 0.08f), Rust, new Vector3(0f, 0f, 6f));
                Part(parent, PrimitiveType.Cube, "Scarf_TailShort", new Vector3(u * 0.1f, u * 0.14f, u * 0.47f), new Vector3(u * 0.15f, u * 0.24f, u * 0.07f), RustDark, new Vector3(0f, 0f, -8f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 fringe = new Vector3(-u * (0.19f - i * 0.06f), -u * 0.12f, u * 0.48f);
                    Part(parent, PrimitiveType.Cube, "Scarf_Fringe", fringe, new Vector3(u * 0.03f, u * 0.07f, u * 0.05f), RustDark);
                }
                break;

            // Suspenders: front and back straps, brass buckles and two buttons at the waist.
            case 5:
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * u * 0.22f;
                    Part(parent, PrimitiveType.Cube, "Suspender_Front", new Vector3(x, u * 0.02f, u * 0.5f), new Vector3(u * 0.1f, u * 0.8f, u * 0.05f), ApronNavy);
                    Part(parent, PrimitiveType.Cube, "Suspender_Back", new Vector3(x, u * 0.02f, -u * 0.45f), new Vector3(u * 0.1f, u * 0.8f, u * 0.05f), ApronNavy);
                    Part(parent, PrimitiveType.Cube, "Suspender_Top", new Vector3(x, u * 0.42f, 0f), new Vector3(u * 0.1f, u * 0.05f, u * 0.9f), ApronNavy);
                    Part(parent, PrimitiveType.Cube, "Suspender_Buckle", new Vector3(x, u * 0.08f, u * 0.53f), new Vector3(u * 0.12f, u * 0.09f, u * 0.03f), BadgeGold);
                    Part(parent, PrimitiveType.Sphere, "Suspender_Button", new Vector3(x, -u * 0.34f, u * 0.5f), new Vector3(u * 0.07f, u * 0.07f, u * 0.04f), BadgeGold);
                }
                break;

            // Tie: collar band, knot, a wide blade and a folded tip at the bottom.
            case 6:
                Part(parent, PrimitiveType.Cylinder, "Tie_Collar", new Vector3(0f, u * 0.42f, 0f), new Vector3(u * 0.5f, u * 0.03f, u * 0.5f), ApronCream);
                Part(parent, PrimitiveType.Cube, "Tie_Knot", new Vector3(0f, u * 0.32f, u * 0.49f), new Vector3(u * 0.16f, u * 0.15f, u * 0.08f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "Tie_BladeTop", new Vector3(0f, u * 0.11f, u * 0.51f), new Vector3(u * 0.2f, u * 0.3f, u * 0.05f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "Tie_BladeLow", new Vector3(0f, -u * 0.12f, u * 0.49f), new Vector3(u * 0.26f, u * 0.22f, u * 0.05f), GlassViolet);
                Part(parent, PrimitiveType.Cube, "Tie_Tip", new Vector3(0f, -u * 0.28f, u * 0.47f), new Vector3(u * 0.19f, u * 0.14f, u * 0.05f), GlassViolet, new Vector3(0f, 0f, 45f));
                Part(parent, PrimitiveType.Cube, "Tie_Stripe", new Vector3(0f, u * 0.04f, u * 0.545f), new Vector3(u * 0.21f, u * 0.03f, u * 0.02f), ApronCream);
                break;

            // Cape: shoulder collar, back panel, gold clasp and two hanging ties.
            case 7:
                Part(parent, PrimitiveType.Cylinder, "Cape_Collar", new Vector3(0f, u * 0.42f, 0f), new Vector3(u * 0.62f, u * 0.06f, u * 0.62f), CapeDark);
                Part(parent, PrimitiveType.Cube, "Cape_Back", new Vector3(0f, -u * 0.05f, -u * 0.47f), new Vector3(u * 0.94f, u * 0.95f, u * 0.06f), CapeCrimson);
                Part(parent, PrimitiveType.Cube, "Cape_BackLow", new Vector3(0f, -u * 0.46f, -u * 0.45f), new Vector3(u * 0.8f, u * 0.2f, u * 0.06f), CapeDark);
                Part(parent, PrimitiveType.Sphere, "Cape_Clasp", new Vector3(0f, u * 0.4f, u * 0.46f), new Vector3(u * 0.16f, u * 0.12f, u * 0.08f), BadgeGold);
                Part(parent, PrimitiveType.Cube, "Cape_Tie_L", new Vector3(-u * 0.16f, u * 0.3f, u * 0.48f), new Vector3(u * 0.07f, u * 0.16f, u * 0.04f), BadgeGold, new Vector3(0f, 0f, 12f));
                Part(parent, PrimitiveType.Cube, "Cape_Tie_R", new Vector3(u * 0.16f, u * 0.3f, u * 0.48f), new Vector3(u * 0.07f, u * 0.16f, u * 0.04f), BadgeGold, new Vector3(0f, 0f, -12f));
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
        part.layer = parent.gameObject.layer;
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

    public static Material CreateMaterial(Color color)
    {
        int key = ColorKey(color);
        if (Materials.TryGetValue(key, out Material cached) && cached != null) return cached;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.name = "ChefCosmetic";
        // The room reuses a handful of colours on dozens of parts; instancing batches them.
        material.enableInstancing = true;

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.2f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.2f);

        Materials[key] = material;
        return material;
    }

    /// <summary>Pack the colour into one int; an exact match is all the cache needs.</summary>
    private static int ColorKey(Color color)
    {
        int r = Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255f);
        int g = Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255f);
        int b = Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255f);
        return (r << 16) | (g << 8) | b;
    }

    private static bool HasCosmetics(Transform player)
    {
        Transform[] all = player.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (all[i].name.StartsWith(CosmeticRootName, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    private static Transform Container(Transform parent, string label)
    {
        GameObject container = new GameObject(CosmeticRootName + "_" + label);
        container.transform.SetParent(parent, false);
        // Same layer as the anchor, so a preview camera can pick the gear up as well.
        container.layer = parent.gameObject.layer;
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
