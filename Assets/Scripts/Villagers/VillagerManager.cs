// VillagerManager.cs
// ------------------------------------------------------------
// Keeps the list of everyone alive, creates new villagers, finds homes
// for the homeless, ages everyone each year, and handles deaths.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class VillagerManager : MonoBehaviour
{
    public static VillagerManager Instance { get; private set; }

    public readonly List<Villager> All = new List<Villager>();
    public Villager King { get; private set; }
    public Villager Queen { get; private set; }

    public int Population => All.Count;

    void Awake()
    {
        Instance = this;
        GameEvents.YearChanged += OnYearChanged;
        GameEvents.BuildingCompleted += OnBuildingCompleted;
    }

    void OnDestroy()
    {
        GameEvents.YearChanged -= OnYearChanged;
        GameEvents.BuildingCompleted -= OnBuildingCompleted;
    }

    // Start of the game (agreed design): king + queen + 15 villagers.
    public void SpawnStartingPeople(Vector3 around)
    {
        string dynasty = VillagerGenerator.RandomSurname();
        King = Spawn(VillagerGenerator.CreateRoyal(true, dynasty), around + new Vector3(-1f, 0f, -1f));
        Queen = Spawn(VillagerGenerator.CreateRoyal(false, dynasty), around + new Vector3(1f, 0f, -1f));

        // Commoners come in a few families that share a surname.
        string family = VillagerGenerator.RandomSurname();
        for (int i = 0; i < Game.Settings.startingVillagers; i++)
        {
            if (i % 3 == 0) family = VillagerGenerator.RandomSurname();
            Vector2 o = Random.insideUnitCircle * 5f;
            Spawn(VillagerGenerator.CreateCommoner(family), around + new Vector3(o.x, 0f, o.y - 3f));
        }

        AssignHomes();
    }

    public Villager Spawn(VillagerData data, Vector3 position)
    {
        GameObject go = new GameObject(data.DisplayName);
        go.transform.SetParent(transform);
        go.transform.position = new Vector3(position.x, 0f, position.z);
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Villager v = go.AddComponent<Villager>();
        v.Init(data);
        All.Add(v);
        GameEvents.RaiseVillagerSpawned(v);
        return v;
    }

    public void Kill(Villager v, string cause)
    {
        if (v == null || !v.IsAlive) return;
        All.Remove(v);
        GameEvents.RaiseNotify(v.Data.DisplayName + " has died (" + cause + ").", GameEvents.Urgent);
        GameEvents.RaiseVillagerDied(v, cause); // the Hall of Records will listen to this later
        v.Die();
        AssignHomes();
    }

    // ---------- Housing ----------

    // Gives every homeless villager a bed, if there's room anywhere.
    // Royals always live in the royal seat.
    public void AssignHomes()
    {
        var buildings = BuildingManager.Instance.All;
        foreach (var v in All)
        {
            if (v.Home != null) continue;

            if (v.Data.IsRoyal && BuildingManager.Instance.RoyalSeat != null)
            {
                v.SetHome(BuildingManager.Instance.RoyalSeat);
                continue;
            }

            foreach (var b in buildings)
            {
                if (b.Def.isRoyalSeat) continue; // keep the hut for the royal family
                if (b.HasRoom) { v.SetHome(b); break; }
            }
        }
    }

    public int HomelessCount
    {
        get
        {
            int n = 0;
            foreach (var v in All) if (v.Home == null) n++;
            return n;
        }
    }

    // Villagers who could work but have no job.
    public List<Villager> GetIdleWorkers()
    {
        var list = new List<Villager>();
        foreach (var v in All) if (v.CanWork && v.Workplace == null) list.Add(v);
        return list;
    }

    // ---------- Events ----------

    void OnBuildingCompleted(Building b)
    {
        if (b.Def.housing > 0) AssignHomes();
        if (!b.Def.isRoyalSeat)
            GameEvents.RaiseNotify(b.Def.displayName + " is finished.", GameEvents.News);
    }

    void OnYearChanged(int year)
    {
        foreach (var v in All)
        {
            v.Data.age++;
            v.Data.yearsKnown++;
        }
        // Old age, births and marriages come later (families milestone).
    }
}
