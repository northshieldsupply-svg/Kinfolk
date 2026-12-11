// GameEvents.cs
// ------------------------------------------------------------
// A "notice board" where game systems announce things that happened.
//
// Any script can LISTEN:   GameEvents.SeasonChanged += MyFunction;
// and any script can ANNOUNCE: GameEvents.RaiseSeasonChanged(...)
//
// This is how future systems plug in without changing existing code.
// For example the Hall of Records will just listen to VillagerDied and
// VillagerBorn, the alert panel listens to Notify, and so on.
// ------------------------------------------------------------
using System;
using UnityEngine;

public static class GameEvents
{
    // Time
    public static event Action<Season, int> SeasonChanged;   // (new season, year)
    public static event Action<int> YearChanged;              // (new year)

    // Buildings
    public static event Action<Building> BuildingPlaced;
    public static event Action<Building> BuildingCompleted;

    // Villagers
    public static event Action<Villager> VillagerSpawned;
    public static event Action<Villager, string> VillagerDied; // (who, cause)

    // Messages for the player (shown in the alert list on the left)
    public static event Action<string, Color> Notify;

    public static void RaiseSeasonChanged(Season s, int year) => SeasonChanged?.Invoke(s, year);
    public static void RaiseYearChanged(int year) => YearChanged?.Invoke(year);
    public static void RaiseBuildingPlaced(Building b) => BuildingPlaced?.Invoke(b);
    public static void RaiseBuildingCompleted(Building b) => BuildingCompleted?.Invoke(b);
    public static void RaiseVillagerSpawned(Villager v) => VillagerSpawned?.Invoke(v);
    public static void RaiseVillagerDied(Villager v, string cause) => VillagerDied?.Invoke(v, cause);

    // Colours follow the agreed alert style: red = urgent, yellow = attention, blue = news.
    public static readonly Color Urgent = new Color(0.9f, 0.25f, 0.2f);
    public static readonly Color Attention = new Color(0.95f, 0.8f, 0.2f);
    public static readonly Color News = new Color(0.35f, 0.65f, 0.95f);

    public static void RaiseNotify(string message, Color color)
    {
        Debug.Log("[Kinfolk] " + message);
        Notify?.Invoke(message, color);
    }

    // Static events survive between Play sessions in the Editor when
    // "Enter Play Mode Options" are on, so clear them at startup.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll()
    {
        SeasonChanged = null; YearChanged = null;
        BuildingPlaced = null; BuildingCompleted = null;
        VillagerSpawned = null; VillagerDied = null;
        Notify = null;
    }
}
