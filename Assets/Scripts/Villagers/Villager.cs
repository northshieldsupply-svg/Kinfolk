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

    // Soldiers and people away on a mission (spies) don't take normal jobs.
    public bool IsSoldier { get; private set; }
    public bool IsAway { get; private set; }
    public string AwayReason { get; private set; } = "";

    public bool IsAdultCommoner => IsAlive && !Data.IsRoyal && Data.age >= 14;
    public bool CanWork => IsAdultCommoner && !IsSoldier && !IsAway && !Data.isCouncillor;
    public bool IsScouting => Brain != null && Brain.IsScouting;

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

    public string JobName
    {
        get
        {
            if (IsAway) return AwayReason;
            if (IsSoldier) return "Soldier";
            if (Workplace != null) return Workplace.Def.displayName;
            if (Data.isCouncillor) return "Councillor";
            if (Data.IsRoyal)
            {
                if (VillagerManager.Instance != null && VillagerManager.Instance.King == this) return "Ruling";
                return Data.age < 14 ? "Royal child" : "Royal court";
            }
            return Data.age < 14 ? "Child" : "Unemployed";
        }
    }

    // ---------- Military ----------

    GameObject spear;

    public void SetSoldier(bool soldier)
    {
        if (soldier == IsSoldier) return;
        IsSoldier = soldier;
        if (soldier) Unassign();

        // Placeholder look: soldiers carry a spear.
        if (soldier && spear == null)
        {
            Transform body = transform.Find("Body");
            spear = Shapes.Make(PrimitiveType.Cylinder, body != null ? body : transform,
                                new Vector3(0.45f, 0.3f, 0f), new Vector3(0.08f, 1.1f, 0.08f), new Color(0.5f, 0.5f, 0.55f));
            spear.name = "Spear";
        }
        if (!soldier && spear != null) { Destroy(spear); spear = null; }
    }

    // Sends this villager off the map (e.g. a spy living in another kingdom).
    // They still count as your people and still eat, they just aren't here.
    public void SendAway(string reason)
    {
        Unassign();
        IsAway = true;
        AwayReason = reason;
        SetSelected(false);
        gameObject.SetActive(false);
    }

    public void ReturnHome(Vector3 arrivePosition)
    {
        IsAway = false;
        AwayReason = "";
        transform.position = new Vector3(arrivePosition.x, 0f, arrivePosition.z);
        gameObject.SetActive(true);
        Mover.Stop();
        Brain.OnJobChanged();
    }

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
