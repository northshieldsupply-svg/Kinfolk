// BuildingManager.cs
// ------------------------------------------------------------
// Keeps the list of all buildings and handles placing / demolishing them.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    public readonly List<Building> All = new List<Building>();
    public Building RoyalSeat { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    // Can a building of this type go at this cell? (Ignores cost.)
    public bool CanPlace(BuildingDef def, Vector2Int origin)
    {
        return GridMap.Instance.IsAreaFree(origin, def.size);
    }

    // Creates the building. Doesn't check or spend resources: the caller does that.
    public Building Place(BuildingDef def, Vector2Int origin, bool startComplete = false)
    {
        if (!CanPlace(def, origin)) return null;

        GridMap.Instance.ClearNature(origin, def.size);

        GameObject go = new GameObject(def.displayName);
        go.transform.SetParent(transform);
        Building b = go.AddComponent<Building>();

        GridMap.Instance.SetArea(origin, def.size, b);
        All.Add(b);
        if (def.isRoyalSeat) RoyalSeat = b;

        b.Init(def, origin, startComplete);
        GameEvents.RaiseBuildingPlaced(b);

        // Trees may have been cut down for this building, so other
        // woodcutters / quarries re-count what's around them.
        // (Destroyed trees disappear at the end of this frame, so wait one frame.)
        Invoke(nameof(RefreshNature), 0.05f);
        return b;
    }

    void RefreshNature()
    {
        foreach (var b in All) b.UpdateNatureEfficiency();
    }

    public void Demolish(Building b)
    {
        if (b == null || b.Def.isRoyalSeat) return;

        // Send everyone who worked or lived here back to being unemployed / homeless.
        foreach (var w in b.Workers.ToArray()) w.Unassign();
        foreach (var r in b.Residents.ToArray()) r.SetHome(null);

        GridMap.Instance.SetArea(b.Origin, b.Def.size, null);
        All.Remove(b);

        // Give back half the cost.
        ResourceBank.Instance.Add(ResourceType.Wood, b.Def.costWood / 2);
        ResourceBank.Instance.Add(ResourceType.Stone, b.Def.costStone / 2);

        GameEvents.RaiseNotify(b.Def.displayName + " demolished. Half the materials were returned.", GameEvents.News);
        Destroy(b.gameObject);
        VillagerManager.Instance.AssignHomes();
    }

    // The closest finished storage building (where resources are dropped off).
    public Building FindNearestStorage(Vector3 from)
    {
        Building best = null;
        float bestDist = float.MaxValue;
        foreach (var b in All)
        {
            if (!b.IsComplete || !b.Def.isStorage) continue;
            float d = (b.DoorPosition - from).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = b; }
        }
        return best;
    }

    public int CountOfType(BuildingType type)
    {
        int n = 0;
        foreach (var b in All) if (b.Def.type == type) n++;
        return n;
    }
}
