// BuildingVisuals.cs
// ------------------------------------------------------------
// Builds the placeholder look of each building from simple shapes.
// When real low-poly models exist, this is the only file to change:
// spawn the model prefab here instead of cubes.
//
// Upgrades make buildings a bit taller, add a little gold marker per
// level, and the royal seat grows towers as it becomes a Keep and Castle.
// ------------------------------------------------------------
using UnityEngine;

public static class BuildingVisuals
{
    // Our clan colour (one of the 10 clan colours).
    public static Color ClanColor = new Color(0.2f, 0.4f, 0.85f);

    public static float BodyHeight(Building b) => b.Def.height * (1f + 0.12f * (b.Level - 1));

    static bool HasRoof(BuildingType t) =>
        t != BuildingType.Farm && t != BuildingType.Road && t != BuildingType.Well && t != BuildingType.Watchtower;

    // Creates the shapes under the building and returns the main "Body".
    public static Transform Create(Building b)
    {
        BuildingDef def = b.Def;
        float s = def.size;
        Transform root = b.transform;

        float bodySize = def.type == BuildingType.Farm || def.type == BuildingType.Road ? s - 0.05f
                       : def.type == BuildingType.Watchtower || def.type == BuildingType.Well ? s * 0.6f : s * 0.8f;
        GameObject body = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height / 2f, 0f),
                                      new Vector3(bodySize, def.height, bodySize), def.color);
        body.name = "Body";

        // Roof: a cube turned 45 degrees and squashed, sitting on top.
        // Hidden until the building is finished (see Building.SetBuildVisual).
        if (HasRoof(def.type))
        {
            GameObject roof = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height + s * 0.15f, 0f),
                                          new Vector3(s * 0.6f, s * 0.6f, s * 0.82f), RoofColor(def.type));
            roof.name = "Roof";
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.SetActive(false);
        }

        switch (def.type)
        {
            case BuildingType.Farm:
                for (int i = 0; i < 4; i++)
                {
                    float z = -s / 2f + 0.5f + i * (s - 1f) / 3f;
                    var row = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.25f, z),
                                          new Vector3(s * 0.85f, 0.2f, 0.3f), new Color(0.45f, 0.65f, 0.25f));
                    row.name = "Crops";
                }
                break;
            case BuildingType.Woodcutter:
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(s * 0.3f, 0.2f, -s * 0.45f),
                            new Vector3(0.35f, 0.4f, 0.35f), new Color(0.55f, 0.38f, 0.22f))
                      .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                break;
            case BuildingType.Quarry:
            case BuildingType.Mine:
            case BuildingType.SaltWorks:
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(-s * 0.3f, 0.2f, -s * 0.45f),
                            new Vector3(0.5f, 0.4f, 0.5f), def.type == BuildingType.SaltWorks ? Color.white : new Color(0.7f, 0.7f, 0.72f));
                break;
            case BuildingType.Mill:
                // Sails
                var sail = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height * 0.8f, -s * 0.42f),
                                       new Vector3(2.2f, 0.25f, 0.05f), new Color(0.9f, 0.9f, 0.85f));
                sail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var sail2 = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height * 0.8f, -s * 0.42f),
                                        new Vector3(2.2f, 0.25f, 0.05f), new Color(0.9f, 0.9f, 0.85f));
                sail2.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                break;
            case BuildingType.Smithy:
            case BuildingType.Bakery:
            case BuildingType.Smokehouse:
            case BuildingType.Brewery:
                // Chimney
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(s * 0.25f, def.height + 0.8f, s * 0.2f),
                            new Vector3(0.3f, 1.2f, 0.3f), new Color(0.35f, 0.3f, 0.3f));
                break;
            case BuildingType.Well:
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.5f, 0.7f), new Color(0.6f, 0.6f, 0.65f));
                break;
            case BuildingType.Watchtower:
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height + 0.3f, 0f), new Vector3(1f, 0.4f, 1f), new Color(0.4f, 0.3f, 0.2f));
                break;
            case BuildingType.Temple:
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0f, def.height + 1.4f, 0f), new Vector3(0.6f, 1.2f, 0.6f), new Color(0.9f, 0.85f, 0.7f));
                break;
            case BuildingType.Market:
                for (int i = -1; i <= 1; i++)
                    Shapes.Make(PrimitiveType.Cube, root, new Vector3(i * 0.9f, 1.4f, -s * 0.45f), new Vector3(0.8f, 0.08f, 0.8f),
                                i == 0 ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.95f, 0.9f, 0.7f));
                break;
            case BuildingType.ChieftainsHut:
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(s * 0.45f, 2f, s * 0.45f),
                            new Vector3(0.08f, 2f, 0.08f), new Color(0.3f, 0.2f, 0.1f));
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(s * 0.45f + 0.4f, 3.5f, s * 0.45f),
                            new Vector3(0.8f, 0.5f, 0.05f), ClanColor);
                break;
        }

        return body.transform;
    }

    static Color RoofColor(BuildingType t)
    {
        switch (t)
        {
            case BuildingType.Temple: return new Color(0.7f, 0.6f, 0.4f);
            case BuildingType.Barracks: case BuildingType.SpyHouse: return new Color(0.3f, 0.2f, 0.2f);
            case BuildingType.Granary: return new Color(0.75f, 0.65f, 0.35f);
            default: return new Color(0.4f, 0.22f, 0.15f);
        }
    }

    // Shows the roof once the building is done.
    public static void SetFinished(Building b, bool finished)
    {
        Transform roof = b.transform.Find("Roof");
        if (roof != null) roof.gameObject.SetActive(finished);
    }

    // Called when the level changes.
    public static void ApplyLevel(Building b)
    {
        Transform root = b.transform;
        float h = BodyHeight(b);
        Transform body = root.Find("Body");
        if (body != null && b.IsComplete)
        {
            body.localScale = new Vector3(body.localScale.x, h, body.localScale.z);
            body.localPosition = new Vector3(0f, h / 2f, 0f);
        }
        Transform roof = root.Find("Roof");
        if (roof != null) roof.localPosition = new Vector3(0f, h + b.Def.size * 0.15f, 0f);

        // Gold level markers (one small block per level above 1).
        Transform old = root.Find("LevelMarks");
        if (old != null) Object.Destroy(old.gameObject);
        if (b.Level > 1)
        {
            var marks = new GameObject("LevelMarks").transform;
            marks.SetParent(root, false);
            for (int i = 0; i < b.Level - 1; i++)
                Shapes.Make(PrimitiveType.Cube, marks, new Vector3(-b.Def.size * 0.4f + i * 0.3f, 0.15f, -b.Def.size * 0.48f),
                            new Vector3(0.2f, 0.2f, 0.2f), new Color(1f, 0.82f, 0.2f));

            // The royal seat grows towers: Keep (level 4) and Castle (level 5).
            if (b.Def.isRoyalSeat && b.Level >= 4)
            {
                float s = b.Def.size * 0.5f;
                int towers = b.Level >= 5 ? 4 : 2;
                for (int i = 0; i < towers; i++)
                {
                    float x = (i % 2 == 0 ? -s : s);
                    float z = (i < 2 ? -s : s);
                    Shapes.Make(PrimitiveType.Cylinder, marks, new Vector3(x, h * 0.75f, z), new Vector3(0.7f, h * 0.75f, 0.7f), new Color(0.6f, 0.6f, 0.62f));
                }
            }
        }
    }
}
