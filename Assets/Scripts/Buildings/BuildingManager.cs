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
    int pendingId; // used by loading: the id the next placed building should get

    public Building PlaceWithId(BuildingDef def, Vector2Int origin, bool startComplete, int id)
    {
        pendingId = id;
        var b = Place(def, origin, startComplete);
        pendingId = 0;
        return b;
    }

    public Building FindById(int id)
    {
        foreach (var b in All) if (b.Id == id) return b;
        return null;
    }

    public Building Place(BuildingDef def, Vector2Int origin, bool startComplete = false)
    {
        if (!CanPlace(def, origin)) return null;

        GridMap.Instance.ClearNature(origin, def.size);

        GameObject go = new GameObject(def.displayName);
        go.transform.SetParent(transform);
        Building b = go.AddComponent<Building>();
        if (pendingId > 0) { b.Id = pendingId; pendingId = 0; Building.NextId = Mathf.Max(Building.NextId, b.Id + 1); }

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
        ResourceBank.Instance.Refund(b.Def, 0.5f);

        GameEvents.RaiseNotify(b.DisplayName + " demolished. Half the materials were returned.", GameEvents.News);
        GameEvents.RaiseBuildingDestroyed(b);
        Destroy(b.gameObject);
        VillagerManager.Instance.AssignHomes();
    }

    // Destroyed by a disaster or a riot: nothing is refunded.
    public void DestroyBuilding(Building b, string cause)
    {
        if (b == null) return;
        if (b.Def.isRoyalSeat)
        {
            // The royal seat is never destroyed, it loses a level instead.
            if (b.Level > 1) { b.SetLevel(b.Level - 1); GameEvents.RaiseNotify("The royal seat was damaged by " + cause + " and is now a " + b.DisplayName + ".", GameEvents.Urgent, b.Center); }
            return;
        }
        foreach (var w in b.Workers.ToArray()) w.Unassign();
        foreach (var r in b.Residents.ToArray()) r.SetHome(null);
        GridMap.Instance.SetArea(b.Origin, b.Def.size, null);
        All.Remove(b);
        GameEvents.RaiseNotify(b.DisplayName + " was destroyed by " + cause + "!", GameEvents.Urgent, b.Center);
        if (SelectionManager.Instance.SelectedBuilding == b) SelectionManager.Instance.ClearSelection();
        GameEvents.RaiseBuildingDestroyed(b);
        Destroy(b.gameObject);
        VillagerManager.Instance.AssignHomes();
    }

    public void TryUpgrade(Building b)
    {
        if (b == null || !b.CanUpgrade) return;
        float m = b.UpgradeCostMultiplier;
        if (!ResourceBank.Instance.CanAfford(b.Def, m))
        {
            GameEvents.RaiseNotify("Upgrading needs " + b.Def.CostText(m) + ".", GameEvents.Attention);
            return;
        }
        ResourceBank.Instance.Pay(b.Def, m);
        b.Upgrade();
    }

    public int CountComplete(BuildingType type)
    {
        int n = 0;
        foreach (var b in All) if (b.Def.type == type && b.IsComplete) n++;
        return n;
    }

    // Sum of levels of finished buildings of a type (a level 3 temple counts 3).
    public int LevelSum(BuildingType type)
    {
        int n = 0;
        foreach (var b in All) if (b.Def.type == type && b.IsComplete) n += b.Level;
        return n;
    }

    // Sum of levels of a type that actually have workers working (healers, spymasters...).
    public int StaffedLevelSum(BuildingType type)
    {
        int n = 0;
        foreach (var b in All) if (b.Def.type == type && b.IsComplete && b.Workers.Count > 0) n += b.Level;
        return n;
    }

    public Building RandomBuilding(bool includeRoads = false)
    {
        var list = new List<Building>();
        foreach (var b in All) if (!b.Def.isRoyalSeat && (includeRoads || b.Def.type != BuildingType.Road)) list.Add(b);
        return list.Count == 0 ? null : list[Random.Range(0, list.Count)];
    }

    // The closest finished storage building (where resources are dropped off).
    // Granaries only take food; storehouses and the royal seat take anything.
    public Building FindNearestStorage(Vector3 from, ResourceType? carrying = null)
    {
        Building best = null;
        float bestDist = float.MaxValue;
        foreach (var b in All)
        {
            if (!b.IsComplete || !b.Def.isStorage) continue;
            if (b.Def.type == BuildingType.Granary && carrying.HasValue && !IsFoodLike(carrying.Value)) continue;
            float d = (b.DoorPosition - from).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = b; }
        }
        return best;
    }

    static bool IsFoodLike(ResourceType t) => ResourceInfo.IsEdible(t) || t == ResourceType.Wheat || t == ResourceType.Flour || t == ResourceType.Barley;

    public int CountOfType(BuildingType type)
    {
        int n = 0;
        foreach (var b in All) if (b.Def.type == type) n++;
        return n;
    }
}
