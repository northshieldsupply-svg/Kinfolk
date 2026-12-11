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
    // The ruler (a king, or a queen who rules in her own right) and their spouse.
    public Villager King { get; private set; }
    public Villager Queen
    {
        get
        {
            if (King == null || King.Data.spouseId == 0) return null;
            return FindById(King.Data.spouseId);
        }
    }

    readonly Dictionary<int, Villager> byId = new Dictionary<int, Villager>();

    public Villager FindById(int id) => id != 0 && byId.TryGetValue(id, out var v) ? v : null;

    public void SetRuler(Villager v)
    {
        King = v;
        if (v != null) GameEvents.RaiseRulerChanged(v);
    }

    // Used by loading a saved game: set the ruler without announcing it.
    public void RestoreRuler(Villager v) => King = v;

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
        var queen = Spawn(VillagerGenerator.CreateRoyal(false, VillagerGenerator.RandomSurname()), around + new Vector3(1f, 0f, -1f));
        King.Data.spouseId = queen.Data.id;
        queen.Data.spouseId = King.Data.id;

        // Some of the starting commoners are already married couples.

        // Commoners come in a few families that share a surname.
        string family = VillagerGenerator.RandomSurname();
        for (int i = 0; i < Game.Settings.startingVillagers; i++)
        {
            if (i % 3 == 0) family = VillagerGenerator.RandomSurname();
            Vector2 o = Random.insideUnitCircle * 5f;
            Spawn(VillagerGenerator.CreateCommoner(family), around + new Vector3(o.x, 0f, o.y - 3f));
        }
        if (FamilyManager.Instance != null) FamilyManager.Instance.MatchCouples(1f);

        AssignHomes();
    }

    public Villager Spawn(VillagerData data, Vector3 position)
    {
        GameObject go = new GameObject(data.DisplayName);
        go.transform.SetParent(transform);
        go.transform.position = new Vector3(position.x, 0f, position.z);
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Villager v = go.AddComponent<Villager>();
        if (data.bornYear == 0 && GameClock.Instance != null) data.bornYear = GameClock.Instance.Year - data.age;
        VillagerData.NextId = Mathf.Max(VillagerData.NextId, data.id + 1);
        v.Init(data);
        All.Add(v);
        byId[data.id] = v;
        GameEvents.RaiseVillagerSpawned(v);
        return v;
    }

    public void Kill(Villager v, string cause)
    {
        if (v == null || !v.IsAlive) return;
        All.Remove(v);
        byId.Remove(v.Data.id);
        // Widows and widowers can marry again.
        var spouse = FindById(v.Data.spouseId);
        if (spouse != null) spouse.Data.spouseId = 0;
        bool important = v.Data.IsRoyal || v.Data.isCouncillor;
        GameEvents.RaiseNotify(v.Data.DisplayName + " has died (" + cause + ").", important ? GameEvents.Urgent : GameEvents.Attention, v.transform.position);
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
        if (b.Housing > 0) AssignHomes();
        if (!b.Def.isRoyalSeat && b.Def.type != BuildingType.Road)
            GameEvents.RaiseNotify(b.DisplayName + " is finished.", GameEvents.News, b.Center);
    }

    void OnYearChanged(int year)
    {
        foreach (var v in All)
        {
            v.Data.age++;
            v.Data.yearsKnown++;
        }
        // Old age, births and marriages: see FamilyManager.
    }
}
