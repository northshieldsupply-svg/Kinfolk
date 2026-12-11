// Building.cs
// ------------------------------------------------------------
// One building placed in the world (a house, a farm...).
//
// It knows:
//   * its recipe card (Def) from GameSettings
//   * whether it's finished or still under construction
//   * who WORKS here and who LIVES here
//   * how efficient it is (e.g. a Woodcutter with few trees nearby is slow)
//
// For now buildings finish on their own after "buildSeconds".
// Later, Builders (villagers with the Building skill) will do this.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class Building : MonoBehaviour
{
    public BuildingDef Def { get; private set; }
    public Vector2Int Origin { get; private set; }   // bottom-left cell
    public int Level { get; private set; } = 1;      // 1-5, see Upgrade()
    public int Id { get; set; }                      // unique number (used by saving)

    // Farms can grow different crops. Other buildings make what their Def says.
    public ResourceType Crop { get; set; } = ResourceType.Food;
    public ResourceType Produces => Def.type == BuildingType.Farm ? Crop : Def.produces;

    public string DisplayName => Def.NameAtLevel(Level);

    // Upgrades give more worker places, more beds and faster work.
    public int MaxWorkers => Def.maxWorkers > 0 ? Def.maxWorkers + (Level - 1) : 0;
    public int Housing => Def.housing > 0 ? Def.housing + (Def.isRoyalSeat ? 0 : 2 * (Level - 1)) : 0;
    public float LevelSpeed => 1f + 0.15f * (Level - 1);

    // Cost multiplier for upgrading to the next level.
    public float UpgradeCostMultiplier => 0.75f * Level;
    public bool CanUpgrade => IsComplete && Level < Def.maxLevel;

    public bool IsComplete { get; private set; }
    public float BuildProgress { get; private set; } // 0..1

    public readonly List<Villager> Workers = new List<Villager>();
    public readonly List<Villager> Residents = new List<Villager>();

    // 0.2 .. 1.0, how fast work goes here because of nearby trees/rocks.
    public float NatureEfficiency { get; private set; } = 1f;

    public Vector3 Center => GridMap.Instance.FootprintCenter(Origin, Def.size);

    Transform body; // the main visible block (grows while being built)

    // Called by BuildingManager right after the GameObject is created.
    public void Init(BuildingDef def, Vector2Int origin, bool startComplete)
    {
        Def = def;
        Origin = origin;
        name = def.displayName;
        if (Id == 0) Id = NextId++;
        transform.position = Center;

        // A box collider over the whole footprint, so tapping anywhere on it selects it.
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, Mathf.Max(def.height, 0.5f) / 2f, 0f);
        box.size = new Vector3(def.size, Mathf.Max(def.height, 0.5f), def.size);

        body = BuildingVisuals.Create(this);
        UpdateNatureEfficiency();

        if (startComplete || def.buildSeconds <= 0f) Complete();
        else SetBuildVisual(0f);
    }

    void Update()
    {
        if (IsComplete) return;

        BuildProgress += Time.deltaTime * TechManager.BuildSpeedMultiplier / Def.buildSeconds;
        SetBuildVisual(BuildProgress);
        if (BuildProgress >= 1f) Complete();
    }

    void Complete()
    {
        IsComplete = true;
        BuildProgress = 1f;
        SetBuildVisual(1f);
        GameEvents.RaiseBuildingCompleted(this);
    }

    // While under construction the building rises out of the ground.
    void SetBuildVisual(float progress)
    {
        if (body == null) return;
        Vector3 s = body.localScale;
        s.y = Mathf.Lerp(0.1f, 1f, progress) * BuildingVisuals.BodyHeight(this);
        body.localScale = s;
        body.localPosition = new Vector3(0f, s.y / 2f, 0f);
        BuildingVisuals.SetFinished(this, progress >= 1f);
    }

    // ---------- Work ----------

    public static int NextId = 1;

    public bool CanHaveWorkers => MaxWorkers > 0;
    public bool HasFreeWorkerSlot => Workers.Count < MaxWorkers;
    public bool IsService => Def.amountPerCycle <= 0;   // healers, taverns... work without carrying goods

    // Can workers produce right now?
    public bool CanProduce(out string reason)
    {
        if (!IsComplete) { reason = "Under construction"; return false; }
        if (Def.stopsInWinter && GameClock.Instance.IsWinter) { reason = "Fields frozen (winter)"; return false; }
        if (Def.consumeAmount > 0 && ResourceBank.Instance.Get(Def.consumes) < Def.consumeAmount)
        { reason = "Needs " + Def.consumeAmount + " " + ResourceInfo.Name(Def.consumes); return false; }
        if (Def.consumeAmount2 > 0 && ResourceBank.Instance.Get(Def.consumes2) < Def.consumeAmount2)
        { reason = "Needs " + Def.consumeAmount2 + " " + ResourceInfo.Name(Def.consumes2); return false; }
        if (Def.type == BuildingType.Tavern && ResourceBank.Instance.Get(ResourceType.Ale) < 1f)
        { reason = "No ale to serve (build a Brewery)"; return false; }
        if (Def.type == BuildingType.HealersHouse && ResourceBank.Instance.Get(ResourceType.Herbs) < 1f)
        { reason = "No herbs (build a Herbalist)"; return false; }
        reason = "";
        return true;
    }

    // Uses up the ingredients for one work cycle. Returns false if they ran out.
    public bool ConsumeInputs()
    {
        var bank = ResourceBank.Instance;
        if (Def.consumeAmount > 0 && bank.Get(Def.consumes) < Def.consumeAmount) return false;
        if (Def.consumeAmount2 > 0 && bank.Get(Def.consumes2) < Def.consumeAmount2) return false;
        if (Def.consumeAmount > 0) bank.Take(Def.consumes, Def.consumeAmount);
        if (Def.consumeAmount2 > 0) bank.Take(Def.consumes2, Def.consumeAmount2);
        return true;
    }

    // Raise the level by one (the caller pays).
    public void Upgrade()
    {
        if (!CanUpgrade) return;
        SetLevel(Level + 1);
        GameEvents.RaiseNotify(DisplayName + " upgraded to level " + Level + "!", GameEvents.News);
        if (HallOfRecords.Instance != null && Def.isRoyalSeat)
            HallOfRecords.Instance.AddChronicle("The royal seat grew into a " + DisplayName + ".");
        GameEvents.RaiseBuildingUpgraded(this);
    }

    // Used by Upgrade and by loading a saved game.
    public void SetLevel(int level)
    {
        Level = Mathf.Clamp(level, 1, Def.maxLevel);
        name = DisplayName;
        BuildingVisuals.ApplyLevel(this);
    }

    // Used by loading a saved game.
    public void RestoreProgress(bool complete, float progress)
    {
        if (complete) { if (!IsComplete) Complete(); }
        else { BuildProgress = progress; SetBuildVisual(progress); }
    }

    public void AddWorker(Villager v)
    {
        if (!Workers.Contains(v) && HasFreeWorkerSlot) Workers.Add(v);
    }

    public void RemoveWorker(Villager v) => Workers.Remove(v);

    public void UpdateNatureEfficiency()
    {
        if (Def.needsNearby == NatureKind.None) { NatureEfficiency = 1f; return; }
        int near = NatureNode.CountNear(Def.needsNearby, Center, Def.nearbyRadius);
        NatureEfficiency = Mathf.Clamp((float)near / Mathf.Max(1, Def.nearbyForFullSpeed), 0.2f, 1f);
    }

    // ---------- Housing ----------

    public bool HasRoom => IsComplete && Residents.Count < Housing;

    // ---------- Where villagers stand ----------

    // The front door: middle of the south edge, just outside.
    public Vector3 DoorPosition => Center + new Vector3(0f, 0f, -Def.size / 2f - 0.6f);

    // Where a worker stands while working. Farmers spread out in the field.
    public Vector3 GetWorkSpot()
    {
        if (Def.type == BuildingType.Farm || Def.type == BuildingType.Road)
        {
            float half = Def.size / 2f - 0.5f;
            return Center + new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
        }
        return DoorPosition + new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.3f, 0.3f));
    }

    // ---------- Text for the info panel ----------

    public string StatusText
    {
        get
        {
            if (!IsComplete) return "Under construction: " + Mathf.FloorToInt(BuildProgress * 100f) + "%";
            if (!CanHaveWorkers)
            {
                if (Housing > 0) return "Residents: " + Residents.Count + " / " + Housing;
                return "Ready";
            }
            if (!CanProduce(out string reason)) return reason;
            if (Workers.Count == 0) return "No workers. Assign some below.";
            if (NatureEfficiency < 1f)
                return "Working at " + Mathf.RoundToInt(NatureEfficiency * 100f) + "% (not enough " +
                       Def.needsNearby.ToString().ToLower() + "s nearby)";
            return "Working";
        }
    }
}
