// GameSettings.cs
// ------------------------------------------------------------
// ONE place for all the game's tunable numbers ("data-driven").
//
// This is a ScriptableObject: a settings file that lives in your Assets
// folder. To make one: right-click in the Project window >
//   Create > Kinfolk > Game Settings
// then drag it onto the "Settings" slot of the KinfolkBootstrap object.
//
// If you don't make one, the game just uses the default numbers written
// below, so it always works out of the box.
//
// Tip: change numbers in the Inspector while the game is stopped.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Kinfolk/Game Settings")]
public class GameSettings : ScriptableObject
{
    [Header("Time (confirmed: 2.5 real minutes per season, 10 per year)")]
    [Tooltip("Real seconds per season at 1x speed. 150 = 2.5 minutes.")]
    public float secondsPerSeason = 150f;
    public int startYear = 1;

    [Header("Map")]
    public int mapSize = 80;
    public int treeCount = 140;
    public int rockCount = 45;

    [Header("Start of the game")]
    public int startWood = 150;
    public int startStone = 40;
    public int startFood = 200;
    public int startGold = 60;

    [Header("Kingdoms and diplomacy")]
    public int rivalKingdoms = 10;
    [Tooltip("Gold the royal seat makes every season.")]
    public int goldPerSeason = 8;
    public int goldPerTradePact = 3;
    public int goldPerVassal = 5;
    [Tooltip("Commoners at the start (the king and queen come on top of this).")]
    public int startingVillagers = 15;

    [Header("Food and winter")]
    [Tooltip("Food each villager eats at the end of every season.")]
    public float foodPerVillagerPerSeason = 4f;
    [Tooltip("In winter people eat more to stay warm.")]
    public float winterFoodMultiplier = 1.5f;

    [Header("Health (0-100), checked at the end of each season")]
    public float hungerDamage = 35f;     // lost if there wasn't enough food
    public float coldDamage = 25f;       // lost by homeless villagers at the end of winter
    public float seasonalHealing = 20f;  // regained if fed (and warm in winter)

    [Header("Villagers")]
    public float walkSpeed = 2.5f;
    [Tooltip("Work speed bonus per skill level. Level 1 = 100%, level 10 = 100% + 9 x this.")]
    public float workSpeedPerSkillLevel = 0.08f;
    [Tooltip("Skill experience gained per finished work cycle. 1.0 = one level.")]
    public float skillXpPerCycle = 0.2f;

    [Header("Buildings (edit costs, workers, output here)")]
    public List<BuildingDef> buildings = DefaultBuildings();

    // Find the recipe card for a building type.
    public BuildingDef GetDef(BuildingType type)
    {
        foreach (var def in buildings)
            if (def.type == type) return def;
        Debug.LogError("No BuildingDef for " + type + " in GameSettings!");
        return null;
    }

    // The starting numbers for every building. Only used when a new
    // settings file is created (or when none exists).
    static List<BuildingDef> DefaultBuildings()
    {
        return new List<BuildingDef>
        {
            new BuildingDef
            {
                type = BuildingType.ChieftainsHut, displayName = "Chieftain's Hut",
                description = "The royal seat. Home of the king and queen, and the village storehouse.",
                size = 3, color = new Color(0.55f, 0.35f, 0.2f), height = 2.2f,
                costWood = 0, buildSeconds = 0f, buildable = false,
                isStorage = true, housing = 2, isRoyalSeat = true,
            },
            new BuildingDef
            {
                type = BuildingType.House, displayName = "House",
                description = "Home for 5 villagers. The homeless suffer in winter.",
                size = 2, color = new Color(0.75f, 0.6f, 0.4f), height = 1.4f,
                costWood = 30, costStone = 0, buildSeconds = 15f,
                housing = 5,
            },
            new BuildingDef
            {
                type = BuildingType.Farm, displayName = "Farm",
                description = "Grows food. The fields freeze in winter, so store food in autumn.",
                size = 4, color = new Color(0.85f, 0.75f, 0.35f), height = 0.15f,
                costWood = 40, costStone = 10, buildSeconds = 20f,
                maxWorkers = 4, jobSkill = Skill.Farming, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Food, amountPerCycle = 3, workSeconds = 20f,
                stopsInWinter = true,
            },
            new BuildingDef
            {
                type = BuildingType.Woodcutter, displayName = "Woodcutter",
                description = "Chops wood. Works faster with many trees nearby.",
                size = 2, color = new Color(0.45f, 0.3f, 0.2f), height = 1.3f,
                costWood = 25, costStone = 0, buildSeconds = 12f,
                maxWorkers = 3, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Wood, amountPerCycle = 4, workSeconds = 15f,
                needsNearby = NatureKind.Tree, nearbyRadius = 10f, nearbyForFullSpeed = 6,
            },
            new BuildingDef
            {
                type = BuildingType.Quarry, displayName = "Quarry",
                description = "Cuts stone. Needs rocks nearby.",
                size = 2, color = new Color(0.55f, 0.55f, 0.58f), height = 1.0f,
                costWood = 35, costStone = 0, buildSeconds = 15f,
                maxWorkers = 3, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Stone, amountPerCycle = 3, workSeconds = 18f,
                needsNearby = NatureKind.Rock, nearbyRadius = 10f, nearbyForFullSpeed = 4,
            },
        };
    }
}
