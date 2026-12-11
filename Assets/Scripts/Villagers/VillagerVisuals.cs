// VillagerVisuals.cs
// ------------------------------------------------------------
// Placeholder look of a villager: a faceless capsule with a little "nose"
// showing which way they face. Bigger body = stronger (agreed design:
// body shape comes from attributes). Royals wear a gold crown.
//
// Swap this for real low-poly figure models later.
// ------------------------------------------------------------
using UnityEngine;

public static class VillagerVisuals
{
    public static void Create(Villager v, out GameObject selectionRing, out GameObject carryBox)
    {
        VillagerData d = v.Data;
        Transform root = v.transform;

        // Stronger villagers are a bit bigger.
        float build = 0.85f + d.GetAttribute(AttributeType.Strength) * 0.03f;
        Color clothes = d.IsRoyal ? new Color(0.45f, 0.2f, 0.6f)
                                  : Color.HSVToRGB(Random.value, Random.Range(0.3f, 0.55f), Random.Range(0.55f, 0.85f));

        // keepCollider = true: the capsule's collider is what you tap to select them.
        GameObject body = Shapes.Make(PrimitiveType.Capsule, root, new Vector3(0f, 0.85f * build, 0f),
                                      new Vector3(0.6f * build, 0.85f * build, 0.6f * build), clothes, keepCollider: true);
        body.name = "Body";

        Shapes.Make(PrimitiveType.Cube, body.transform, new Vector3(0f, 0.55f, 0.45f),
                    new Vector3(0.25f, 0.18f, 0.25f), new Color(0.95f, 0.8f, 0.65f));

        if (d.IsRoyal)
        {
            Shapes.Make(PrimitiveType.Cylinder, body.transform, new Vector3(0f, 1.05f, 0f),
                        new Vector3(0.55f, 0.08f, 0.55f), new Color(1f, 0.82f, 0.2f));
        }

        // Box carried above the head when hauling (coloured by resource).
        carryBox = Shapes.Make(PrimitiveType.Cube, root, new Vector3(0f, 2.1f * build, 0f),
                               new Vector3(0.45f, 0.35f, 0.45f), Color.white);
        carryBox.name = "Carry";

        selectionRing = Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0f, 0.02f, 0f),
                                    new Vector3(1.3f, 0.01f, 1.3f), new Color(1f, 0.85f, 0.1f));
        selectionRing.name = "SelectionRing";
    }

    public static Color ResourceColor(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood: return new Color(0.55f, 0.36f, 0.2f);
            case ResourceType.Stone: return new Color(0.65f, 0.65f, 0.68f);
            case ResourceType.Food: return new Color(0.95f, 0.8f, 0.3f);
            case ResourceType.Gold: return new Color(1f, 0.85f, 0.1f);
            default: return Color.white;
        }
    }
}
