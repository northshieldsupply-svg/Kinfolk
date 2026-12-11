// Shapes.cs
// ------------------------------------------------------------
// Helper for making placeholder art out of Unity's built-in shapes
// (cubes, spheres, cylinders...). Every placeholder in the game uses this,
// so when real low-poly models arrive we only swap things in one place.
// ------------------------------------------------------------
using UnityEngine;

public static class Shapes
{
    // Makes a coloured shape as a child of "parent".
    // keepCollider = false removes the collider so it doesn't block taps.
    public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
                                  Color color, bool keepCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        // .material makes a copy of the default material just for this object,
        // which works with both URP and the Built-in render pipeline.
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }
}
