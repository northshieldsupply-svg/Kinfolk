// Villager.cs
// ------------------------------------------------------------
// One villager walking around the world.
//
// The pieces of a villager:
//   Villager.cs        (this) who they are, where they live, where they work
//   VillagerData.cs    their name, skills, traits, health (pure data)
//   VillagerMover.cs   walking from A to B
//   VillagerBrain.cs   deciding what to do next (wander, work, carry)
//   VillagerVisuals.cs what they look like (placeholder shapes)
//
// Player control is INDIRECT (agreed design): you assign villagers to a
// building's Workers list, and they get on with it by themselves.
// ------------------------------------------------------------
using UnityEngine;

public class Villager : MonoBehaviour
{
    [Tooltip("Everything about this villager. Open it in the Inspector while playing to see their stats.")]
    public VillagerData Data;

    public Building Home { get; private set; }
    public Building Workplace { get; private set; }

    public VillagerMover Mover { get; private set; }
    public VillagerBrain Brain { get; private set; }

    public bool IsAlive { get; private set; } = true;

    GameObject selectionRing;
    GameObject carryBox;

    // Called by VillagerManager right after creating the GameObject.
    public void Init(VillagerData data)
    {
        Data = data;
        name = data.DisplayName;

        VillagerVisuals.Create(this, out selectionRing, out carryBox);
        SetSelected(false);
        ShowCarrying(false, ResourceType.Wood);

        Mover = gameObject.AddComponent<VillagerMover>();
        Mover.speed = Game.Settings.walkSpeed * Random.Range(0.85f, 1.15f);
        Brain = gameObject.AddComponent<VillagerBrain>();
    }

    // ---------- Jobs ----------

    public bool CanWork => IsAlive && !Data.IsRoyal && Data.age >= 14;

    public void AssignTo(Building building)
    {
        if (!CanWork || building == null || !building.HasFreeWorkerSlot) return;
        Unassign();
        Workplace = building;
        building.AddWorker(this);
        Brain.OnJobChanged();
    }

    public void Unassign()
    {
        if (Workplace != null) Workplace.RemoveWorker(this);
        Workplace = null;
        if (Brain != null) Brain.OnJobChanged();
    }

    public string JobName => Workplace != null ? Workplace.Def.displayName : (Data.IsRoyal ? "Ruling" : "Unemployed");

    // ---------- Home ----------

    public void SetHome(Building house)
    {
        if (Home != null) Home.Residents.Remove(this);
        Home = house;
        if (house != null && !house.Residents.Contains(this)) house.Residents.Add(this);
    }

    // ---------- Looks ----------

    public void SetSelected(bool selected)
    {
        if (selectionRing != null) selectionRing.SetActive(selected);
    }

    public void ShowCarrying(bool carrying, ResourceType type)
    {
        if (carryBox == null) return;
        carryBox.SetActive(carrying);
        if (carrying) carryBox.GetComponent<Renderer>().material.color = VillagerVisuals.ResourceColor(type);
    }

    // ---------- Death ----------

    // Called by VillagerManager. Frees the job and home, then removes the body.
    public void Die()
    {
        IsAlive = false;
        Unassign();
        SetHome(null);
        Destroy(gameObject);
    }
}
