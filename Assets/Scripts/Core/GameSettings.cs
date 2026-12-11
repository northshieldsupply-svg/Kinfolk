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
    public int mapSize = 160;
    public int treeCount = 520;
    public int rockCount = 170;

    [Header("Start of the game")]
    public int startWood = 150;
    public int startStone = 40;
    public int startFood = 200;
    public int startGold = 60;

    [Header("Kingdoms and diplomacy")]
    public int rivalKingdoms = 14;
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

    // If an older settings file is missing some of the newer buildings,
    // add them with their default numbers so the game still works.
    public void EnsureAllBuildings()
    {
        foreach (var def in DefaultBuildings())
        {
            bool found = false;
            foreach (var existing in buildings) if (existing.type == def.type) { found = true; break; }
            if (!found) buildings.Add(def);
        }
    }

    // The starting numbers for every building. Only used when a new
    // settings file is created (or when none exists).
    static List<BuildingDef> DefaultBuildings()
    {
        var c = BuildCategory.Homes;
        return new List<BuildingDef>
        {
            // ---------------- HOMES ----------------
            new BuildingDef
            {
                type = BuildingType.ChieftainsHut, displayName = "Chieftain's Hut", category = c,
                description = "The royal seat. Home of the royal family, storehouse, Hall of Records and (from the Longhouse) the council.",
                size = 3, color = new Color(0.55f, 0.35f, 0.2f), height = 2.2f,
                costWood = 120, costStone = 80, costIron = 0, buildSeconds = 0f, buildable = false,
                isStorage = true, housing = 2, isRoyalSeat = true,
                levelNames = new[] { "Chieftain's Hut", "Longhouse", "Great Hall", "Keep", "Castle" },
            },
            new BuildingDef
            {
                type = BuildingType.House, displayName = "House", category = c,
                description = "Home for 5 villagers (+2 per level). The homeless suffer in winter.",
                size = 2, color = new Color(0.75f, 0.6f, 0.4f), height = 1.4f,
                costWood = 30, buildSeconds = 15f, housing = 5,
            },
            new BuildingDef
            {
                type = BuildingType.Road, displayName = "Road", category = c,
                description = "People walk 50% faster on roads. Keep tapping to lay more.",
                size = 1, color = new Color(0.55f, 0.5f, 0.42f), height = 0.04f,
                costStone = 2, buildSeconds = 1f, maxLevel = 1,
            },
            new BuildingDef
            {
                type = BuildingType.Well, displayName = "Well", category = c,
                description = "Fires are less likely and easier to put out. Clean water slows plague.",
                size = 1, color = new Color(0.5f, 0.5f, 0.6f), height = 0.8f,
                costWood = 10, costStone = 20, buildSeconds = 10f,
            },

            // ---------------- FOOD ----------------
            new BuildingDef
            {
                type = BuildingType.Farm, displayName = "Farm", category = BuildCategory.Food,
                description = "Grows vegetables, wheat or barley (tap it to choose). Frozen in winter.",
                size = 4, color = new Color(0.85f, 0.75f, 0.35f), height = 0.15f,
                costWood = 40, costStone = 10, buildSeconds = 20f,
                maxWorkers = 4, jobSkill = Skill.Farming, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Food, amountPerCycle = 3, workSeconds = 20f, stopsInWinter = true,
            },
            new BuildingDef
            {
                type = BuildingType.GatherersHut, displayName = "Gatherer's Hut", category = BuildCategory.Food,
                description = "Picks berries and roots in the woods. Needs trees nearby. Slow in winter.",
                size = 2, color = new Color(0.5f, 0.4f, 0.3f), height = 1.1f,
                costWood = 20, buildSeconds = 10f,
                maxWorkers = 2, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Intelligence,
                produces = ResourceType.Food, amountPerCycle = 2, workSeconds = 16f,
                needsNearby = NatureKind.Tree, nearbyRadius = 10f, nearbyForFullSpeed = 8,
            },
            new BuildingDef
            {
                type = BuildingType.HuntingLodge, displayName = "Hunting Lodge", category = BuildCategory.Food,
                description = "Hunts game for meat. Needs forest nearby. Meat spoils fast: salt it!",
                size = 2, color = new Color(0.4f, 0.28f, 0.18f), height = 1.2f,
                costWood = 30, buildSeconds = 12f,
                maxWorkers = 2, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Meat, amountPerCycle = 3, workSeconds = 18f,
                needsNearby = NatureKind.Tree, nearbyRadius = 12f, nearbyForFullSpeed = 10,
            },
            new BuildingDef
            {
                type = BuildingType.Mill, displayName = "Mill", category = BuildCategory.Food,
                description = "Grinds wheat into flour.",
                size = 2, color = new Color(0.85f, 0.82f, 0.7f), height = 2.4f,
                costWood = 40, costStone = 20, buildSeconds = 18f,
                maxWorkers = 2, jobSkill = Skill.Crafting, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Flour, amountPerCycle = 3, workSeconds = 12f,
                consumes = ResourceType.Wheat, consumeAmount = 3,
            },
            new BuildingDef
            {
                type = BuildingType.Bakery, displayName = "Bakery", category = BuildCategory.Food,
                description = "Bakes flour into bread. Bread is more filling and keeps better.",
                size = 2, color = new Color(0.8f, 0.6f, 0.4f), height = 1.4f,
                costWood = 30, costStone = 20, buildSeconds = 15f,
                maxWorkers = 2, jobSkill = Skill.Cooking, jobAttribute = AttributeType.Intelligence,
                produces = ResourceType.Bread, amountPerCycle = 3, workSeconds = 12f,
                consumes = ResourceType.Flour, consumeAmount = 2,
            },
            new BuildingDef
            {
                type = BuildingType.Smokehouse, displayName = "Smokehouse", category = BuildCategory.Food,
                description = "Salts meat so it never spoils (meat + salt = salted meat).",
                size = 2, color = new Color(0.45f, 0.3f, 0.25f), height = 1.3f,
                costWood = 30, costStone = 15, buildSeconds = 14f,
                maxWorkers = 2, jobSkill = Skill.Cooking, jobAttribute = AttributeType.Composure,
                produces = ResourceType.SaltedMeat, amountPerCycle = 3, workSeconds = 12f,
                consumes = ResourceType.Meat, consumeAmount = 3, consumes2 = ResourceType.Salt, consumeAmount2 = 1,
            },
            new BuildingDef
            {
                type = BuildingType.Brewery, displayName = "Brewery", category = BuildCategory.Food,
                description = "Brews barley into ale for the taverns.",
                size = 2, color = new Color(0.6f, 0.45f, 0.25f), height = 1.5f,
                costWood = 35, costStone = 15, buildSeconds = 15f,
                maxWorkers = 2, jobSkill = Skill.Cooking, jobAttribute = AttributeType.Composure,
                produces = ResourceType.Ale, amountPerCycle = 3, workSeconds = 14f,
                consumes = ResourceType.Barley, consumeAmount = 3,
            },
            new BuildingDef
            {
                type = BuildingType.Granary, displayName = "Granary", category = BuildCategory.Food,
                description = "Food storage. Each level cuts spoilage (level 5 keeps food cool).",
                size = 2, color = new Color(0.7f, 0.6f, 0.45f), height = 1.8f,
                costWood = 40, costStone = 20, buildSeconds = 16f, isStorage = true,
            },

            // ---------------- MATERIALS ----------------
            new BuildingDef
            {
                type = BuildingType.Woodcutter, displayName = "Woodcutter", category = BuildCategory.Materials,
                description = "Chops wood. Works faster with many trees nearby.",
                size = 2, color = new Color(0.45f, 0.3f, 0.2f), height = 1.3f,
                costWood = 25, buildSeconds = 12f,
                maxWorkers = 3, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Wood, amountPerCycle = 4, workSeconds = 15f,
                needsNearby = NatureKind.Tree, nearbyRadius = 10f, nearbyForFullSpeed = 6,
            },
            new BuildingDef
            {
                type = BuildingType.Quarry, displayName = "Quarry", category = BuildCategory.Materials,
                description = "Cuts stone. Needs rocks nearby.",
                size = 2, color = new Color(0.55f, 0.55f, 0.58f), height = 1.0f,
                costWood = 35, buildSeconds = 15f,
                maxWorkers = 3, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Stone, amountPerCycle = 3, workSeconds = 18f,
                needsNearby = NatureKind.Rock, nearbyRadius = 10f, nearbyForFullSpeed = 4,
            },
            new BuildingDef
            {
                type = BuildingType.Mine, displayName = "Mine", category = BuildCategory.Materials,
                description = "Digs iron from rocky ground. Sometimes finds gems.",
                size = 2, color = new Color(0.35f, 0.35f, 0.38f), height = 1.2f,
                costWood = 50, costStone = 30, buildSeconds = 20f,
                maxWorkers = 3, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Iron, amountPerCycle = 2, workSeconds = 20f,
                needsNearby = NatureKind.Rock, nearbyRadius = 10f, nearbyForFullSpeed = 4,
            },
            new BuildingDef
            {
                type = BuildingType.SaltWorks, displayName = "Salt Works", category = BuildCategory.Materials,
                description = "Gathers salt from rock. Salt stops meat spoiling and slows other spoilage.",
                size = 2, color = new Color(0.85f, 0.85f, 0.85f), height = 0.9f,
                costWood = 30, costStone = 20, buildSeconds = 14f,
                maxWorkers = 2, jobSkill = Skill.Gathering, jobAttribute = AttributeType.Composure,
                produces = ResourceType.Salt, amountPerCycle = 2, workSeconds = 16f,
                needsNearby = NatureKind.Rock, nearbyRadius = 10f, nearbyForFullSpeed = 3,
            },
            new BuildingDef
            {
                type = BuildingType.Herbalist, displayName = "Herbalist", category = BuildCategory.Materials,
                description = "Collects healing herbs in the woods.",
                size = 2, color = new Color(0.35f, 0.55f, 0.35f), height = 1.1f,
                costWood = 25, buildSeconds = 10f,
                maxWorkers = 2, jobSkill = Skill.Healing, jobAttribute = AttributeType.Intelligence,
                produces = ResourceType.Herbs, amountPerCycle = 2, workSeconds = 16f,
                needsNearby = NatureKind.Tree, nearbyRadius = 10f, nearbyForFullSpeed = 6,
            },
            new BuildingDef
            {
                type = BuildingType.Storehouse, displayName = "Storehouse", category = BuildCategory.Materials,
                description = "Another place to drop off goods, so workers far from the hut walk less.",
                size = 2, color = new Color(0.6f, 0.45f, 0.3f), height = 1.6f,
                costWood = 40, costStone = 10, buildSeconds = 14f, isStorage = true,
            },

            // ---------------- CRAFTS ----------------
            new BuildingDef
            {
                type = BuildingType.Smithy, displayName = "Smithy", category = BuildCategory.Crafts,
                description = "Makes tools from iron and wood. Tools make every worker faster.",
                size = 2, color = new Color(0.3f, 0.28f, 0.28f), height = 1.4f,
                costWood = 40, costStone = 30, buildSeconds = 18f,
                maxWorkers = 2, jobSkill = Skill.Crafting, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Tools, amountPerCycle = 2, workSeconds = 18f,
                consumes = ResourceType.Iron, consumeAmount = 1, consumes2 = ResourceType.Wood, consumeAmount2 = 1,
            },
            new BuildingDef
            {
                type = BuildingType.Armory, displayName = "Armory", category = BuildCategory.Crafts,
                description = "Forges weapons and armour. Armed soldiers fight much better.",
                size = 2, color = new Color(0.35f, 0.3f, 0.35f), height = 1.5f,
                costWood = 40, costStone = 40, costIron = 10, buildSeconds = 20f,
                maxWorkers = 2, jobSkill = Skill.Crafting, jobAttribute = AttributeType.Strength,
                produces = ResourceType.Weapons, amountPerCycle = 1, workSeconds = 20f,
                consumes = ResourceType.Iron, consumeAmount = 2,
            },
            new BuildingDef
            {
                type = BuildingType.Weaver, displayName = "Weaver", category = BuildCategory.Crafts,
                description = "Keeps sheep and weaves warm clothes. Clothes keep people warm and happy in winter.",
                size = 2, color = new Color(0.7f, 0.65f, 0.75f), height = 1.2f,
                costWood = 35, buildSeconds = 14f,
                maxWorkers = 2, jobSkill = Skill.Crafting, jobAttribute = AttributeType.Composure,
                produces = ResourceType.Clothing, amountPerCycle = 2, workSeconds = 18f,
                consumes = ResourceType.Food, consumeAmount = 1,
            },
            new BuildingDef
            {
                type = BuildingType.Stable, displayName = "Stable", category = BuildCategory.Crafts,
                description = "Breeds horses (eats food). Horses speed up walking, strengthen the army and upgrade the market.",
                size = 3, color = new Color(0.55f, 0.4f, 0.25f), height = 1.3f,
                costWood = 50, costStone = 10, buildSeconds = 18f,
                maxWorkers = 2, jobSkill = Skill.AnimalHandling, jobAttribute = AttributeType.Composure,
                produces = ResourceType.Horses, amountPerCycle = 1, workSeconds = 40f,
                consumes = ResourceType.Food, consumeAmount = 3,
            },
            new BuildingDef
            {
                type = BuildingType.Market, displayName = "Market", category = BuildCategory.Crafts,
                description = "Traders earn gold, and you can buy and sell goods. Level 1 carry, level 2 pack horse, level 3+ wagons (more trade per season).",
                size = 3, color = new Color(0.8f, 0.5f, 0.3f), height = 1.2f,
                costWood = 60, costStone = 20, buildSeconds = 20f,
                maxWorkers = 2, jobSkill = Skill.Trade, jobAttribute = AttributeType.Charisma,
                produces = ResourceType.Gold, amountPerCycle = 2, workSeconds = 25f,
            },

            // ---------------- PEOPLE ----------------
            new BuildingDef
            {
                type = BuildingType.HealersHouse, displayName = "Healer's House", category = BuildCategory.People,
                description = "Healers use herbs to heal the sick every season, fight plague and help people live longer.",
                size = 2, color = new Color(0.85f, 0.85f, 0.75f), height = 1.4f,
                costWood = 40, costStone = 20, buildSeconds = 16f,
                maxWorkers = 2, jobSkill = Skill.Healing, jobAttribute = AttributeType.Intelligence,
            },
            new BuildingDef
            {
                type = BuildingType.Tavern, displayName = "Tavern", category = BuildCategory.People,
                description = "Serves ale. A big boost to happiness while the ale lasts.",
                size = 2, color = new Color(0.65f, 0.4f, 0.25f), height = 1.6f,
                costWood = 45, costStone = 10, buildSeconds = 16f,
                maxWorkers = 1, jobSkill = Skill.Trade, jobAttribute = AttributeType.Charisma,
            },
            new BuildingDef
            {
                type = BuildingType.Temple, displayName = "Temple", category = BuildCategory.People,
                description = "A place of worship. Happiness, especially for the Pious. Relics will be kept here.",
                size = 3, color = new Color(0.85f, 0.8f, 0.65f), height = 2.6f,
                costWood = 40, costStone = 60, buildSeconds = 25f,
                maxWorkers = 1, jobSkill = Skill.Learning, jobAttribute = AttributeType.Charisma,
            },
            new BuildingDef
            {
                type = BuildingType.School, displayName = "School", category = BuildCategory.People,
                description = "Teachers raise children's potential. Higher levels teach more.",
                size = 2, color = new Color(0.7f, 0.55f, 0.45f), height = 1.6f,
                costWood = 45, costStone = 25, buildSeconds = 18f,
                maxWorkers = 1, jobSkill = Skill.Learning, jobAttribute = AttributeType.Intelligence,
            },

            // ---------------- MILITARY ----------------
            new BuildingDef
            {
                type = BuildingType.Barracks, displayName = "Barracks", category = BuildCategory.Military,
                description = "Soldiers train twice as fast and the army fights better (+5% per level).",
                size = 3, color = new Color(0.5f, 0.3f, 0.3f), height = 1.6f,
                costWood = 60, costStone = 40, buildSeconds = 22f,
            },
            new BuildingDef
            {
                type = BuildingType.SpyHouse, displayName = "Spy House", category = BuildCategory.Military,
                description = "Spymasters uncover plots at home and make spies abroad safer and better.",
                size = 2, color = new Color(0.25f, 0.22f, 0.3f), height = 1.5f,
                costWood = 40, costStone = 30, buildSeconds = 18f,
                maxWorkers = 2, jobSkill = Skill.Intrigue, jobAttribute = AttributeType.Intelligence,
            },
            new BuildingDef
            {
                type = BuildingType.Watchtower, displayName = "Watchtower", category = BuildCategory.Military,
                description = "Defends the village (+10% defence each, more per level) and sees far through the fog.",
                size = 1, color = new Color(0.45f, 0.38f, 0.3f), height = 4f,
                costWood = 30, costStone = 30, buildSeconds = 15f,
            },
        };
    }
}
