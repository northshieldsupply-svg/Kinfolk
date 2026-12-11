// BuildingVisuals.cs
// ------------------------------------------------------------
// Builds the placeholder look of each building from simple shapes.
// When real low-poly models exist, this is the only file to change:
// spawn the model prefab here instead of cubes.
// ------------------------------------------------------------
using UnityEngine;

public static class BuildingVisuals
{
    // Our clan colour (later: one of 10 clan colours chosen at the start).
    public static Color ClanColor = new Color(0.2f, 0.4f, 0.85f);

    public static float BodyHeight(BuildingDef def) => def.height;

    // Creates the shapes under the building and returns the main "Body".
    public static Transform Create(Building b)
    {
        BuildingDef def = b.Def;
        float s = def.size;
        Transform root = b.transform;

        // Body: slightly smaller than the footprint so there's a gap between buildings.
        float bodySize = def.type == BuildingType.Farm ? s - 0.1f : s * 0.8f;
        GameObject body = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height / 2f, 0f),
                                      new Vector3(bodySize, def.height, bodySize), def.color);
        body.name = "Body";

        // Roof: a cube turned 45 degrees and squashed, sitting on top.
        // Hidden until the building is finished (see Building.SetBuildVisual).
        if (def.type != BuildingType.Farm)
        {
            GameObject roof = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, def.height + s * 0.15f, 0f),
                                          new Vector3(s * 0.6f, s * 0.6f, s * 0.82f), new Color(0.4f, 0.22f, 0.15f));
            roof.name = "Roof";
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.SetActive(false);
        }

        // Extra details per building type.
        switch (def.type)
        {
            case BuildingType.Farm:
                // Rows of crops.
                for (int i = 0; i < 4; i++)
                {
                    float z = -s / 2f + 0.5f + i * (s - 1f) / 3f;
                    var row = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, 0.25f, z),
                                          new Vector3(s * 0.85f, 0.2f, 0.3f), new Color(0.45f, 0.65f, 0.25f));
                    row.name = "Crops";
                }
                break;

            case BuildingType.Woodcutter:
                // A pile of logs by the door.
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(s * 0.3f, 0.2f, -s * 0.45f),
                            new Vector3(0.35f, 0.4f, 0.35f), new Color(0.55f, 0.38f, 0.22f))
                      .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                break;

            case BuildingType.Quarry:
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(-s * 0.3f, 0.2f, -s * 0.45f),
                            new Vector3(0.5f, 0.4f, 0.5f), new Color(0.7f, 0.7f, 0.72f));
                break;

            case BuildingType.ChieftainsHut:
                // A flag in our clan colour.
                Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(s * 0.45f, 2f, s * 0.45f),
                            new Vector3(0.08f, 2f, 0.08f), new Color(0.3f, 0.2f, 0.1f));
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(s * 0.45f + 0.4f, 3.5f, s * 0.45f),
                            new Vector3(0.8f, 0.5f, 0.05f), ClanColor);
                break;
        }

        return body.transform;
    }

    // Shows the roof once the building is done.
    public static void SetFinished(Building b, bool finished)
    {
        Transform roof = b.transform.Find("Roof");
        if (roof != null) roof.gameObject.SetActive(finished);
    }
}
