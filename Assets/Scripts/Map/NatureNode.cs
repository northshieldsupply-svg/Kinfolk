// NatureNode.cs
// ------------------------------------------------------------
// Marks a tree or rock on the map. Woodcutters and Quarries count how many
// of these are close by to decide how fast they work.
//
// Later this is where "resource node" info goes (amount left, workers),
// as in the agreed tap panel design.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class NatureNode : MonoBehaviour
{
    public NatureKind kind = NatureKind.Tree;

    // A list of every tree and rock in the world, so we can count them quickly.
    public static readonly List<NatureNode> All = new List<NatureNode>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    // How many nodes of this kind are within radius of a point?
    public static int CountNear(NatureKind kind, Vector3 point, float radius)
    {
        int count = 0;
        float r2 = radius * radius;
        foreach (var node in All)
        {
            if (node.kind != kind) continue;
            Vector3 d = node.transform.position - point;
            d.y = 0f;
            if (d.sqrMagnitude <= r2) count++;
        }
        return count;
    }
}
