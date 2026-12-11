// TechManager.cs
// ------------------------------------------------------------
// TECHNOLOGIES are PERMANENT. You discover them by doing things (bake
// enough bread, mine enough iron, fight enough battles...) or gain them
// from other kingdoms through trade pacts, royal marriages and unions.
//
// LIVE BONUSES sit on top: they're active only WHILE their condition
// holds (lots of people, full granaries, a happy kingdom...) and switch
// off when it doesn't.
//
// Other systems ask for multipliers, e.g.  TechManager.BuildSpeedMultiplier
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class TechManager : MonoBehaviour
{
    public static TechManager Instance { get; private set; }

    public class Tech
    {
        public string id, name, effect, howToFind;
        public Func<bool> condition;
    }

    public class LiveBonus
    {
        public string name, effect, condition;
        public Func<bool> isActive;
        public bool active;
    }

    public readonly List<Tech> Techs = new List<Tech>();
    public readonly List<LiveBonus> Bonuses = new List<LiveBonus>();
    public readonly HashSet<string> Known = new HashSet<string>();

    public bool Has(string id) => Known.Contains(id);
    bool Bonus(string name) { foreach (var b in Bonuses) if (b.name == name) return b.active; return false; }

    // ---------- Multipliers other systems read (safe if no TechManager) ----------
    static TechManager I => Instance;
    public static float BuildSpeedMultiplier => I == null ? 1f : (I.Has("carpentry") ? 1.25f : 1f);
    public static float StoneDiscount => I == null ? 1f : (I.Has("masonry") ? 0.85f : 1f);
    public static float SpoilageReduction => I == null ? 0f : (I.Has("preservation") ? 0.15f : 0f);
    public static float HealingMultiplier => I == null ? 1f : (I.Has("medicine") ? 1.4f : 1f);
    public static int LifespanBonus => I == null ? 0 : (I.Has("medicine") ? 3 : 0);
    public static float HappinessBonus => I == null ? 0f : (I.Bonus("Full Granaries") ? 5f : 0f) + (I.Bonus("Faithful Realm") ? 5f : 0f) + (I.Bonus("Golden Age") ? 5f : 0f);
    public static float ArmyMultiplier => I == null ? 1f : 1f + (I.Has("tactics") ? 0.1f : 0f) + (I.Has("horsemanship") ? 0.05f : 0f) + (I.Bonus("War Machine") ? 0.15f : 0f);
    public static float DefenseMultiplier => I == null ? 1f : 1f + (I.Bonus("Fortified") ? 0.2f : 0f);
    public static int DiplomacyBonus => I == null ? 0 : (I.Has("protocol") ? 1 : 0) + (I.Bonus("Beloved Ruler") ? 1 : 0);
    public static float OpinionGainMultiplier => I == null ? 1f : (I.Has("protocol") ? 1.2f : 1f);
    public static int GoldBonus => I == null ? 0 : (I.Bonus("Trade Hub") ? 5 : 0) + (I.Has("coinage") ? 3 : 0);

    // Output multiplier for a building's work (techs + live bonuses + drought).
    public static float OutputMultiplier(Building b)
    {
        float m = 1f;
        if (I != null)
        {
            var t = b.Def.type;
            var produce = b.Produces;
            if (I.Has("agriculture") && t == BuildingType.Farm) m += 0.15f;
            if (I.Has("baking") && (t == BuildingType.Bakery || t == BuildingType.Mill)) m += 0.25f;
            if (I.Has("brewing") && t == BuildingType.Brewery) m += 0.25f;
            if (I.Has("ironworking") && (t == BuildingType.Mine || t == BuildingType.Smithy || t == BuildingType.Armory)) m += 0.2f;
            if (I.Has("hunting") && t == BuildingType.HuntingLodge) m += 0.2f;
            if (I.Has("husbandry") && (t == BuildingType.Stable || t == BuildingType.Weaver)) m += 0.25f;
            if (I.Has("forestry") && produce == ResourceType.Wood) m += 0.2f;
            if (I.Bonus("Golden Age")) m += 0.05f;
        }
        if (b.Def.type == BuildingType.Farm && DisasterManager.Instance != null) m *= DisasterManager.Instance.FarmMultiplier;
        return m;
    }

    // Speed for every worker: tools help a lot, a big bustling town a little.
    public static float WorkSpeedMultiplier()
    {
        float m = 1f;
        if (ResourceBank.Instance != null && VillagerManager.Instance != null &&
            ResourceBank.Instance.Get(ResourceType.Tools) >= VillagerManager.Instance.Population / 5f && ResourceBank.Instance.Get(ResourceType.Tools) >= 1f)
            m += 0.15f;
        if (I != null && I.Bonus("Bustling Town")) m += 0.05f;
        return m;
    }

    // ---------- Setup ----------

    void Awake()
    {
        Instance = this;
        DefineTechs();
        DefineBonuses();
        GameEvents.SeasonChanged += OnSeasonChanged;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeasonChanged;

    static float Total(ResourceType t) => ResourceBank.Instance.TotalGathered(t);
    static ReignStats Stats => ReignStats.Current;

    void AddTech(string id, string name, string effect, string how, Func<bool> condition)
    {
        Techs.Add(new Tech { id = id, name = name, effect = effect, howToFind = how, condition = condition });
    }

    void DefineTechs()
    {
        AddTech("agriculture", "Agriculture", "Farms +15%", "Grow 400 vegetables, wheat or barley", () => Total(ResourceType.Food) + Total(ResourceType.Wheat) + Total(ResourceType.Barley) >= 400);
        AddTech("baking", "Baking", "Mills and bakeries +25%", "Bake 100 bread", () => Total(ResourceType.Bread) >= 100);
        AddTech("brewing", "Brewing", "Breweries +25%", "Brew 60 ale", () => Total(ResourceType.Ale) >= 60);
        AddTech("hunting", "Tracking", "Hunting lodges +20%", "Hunt 150 meat", () => Total(ResourceType.Meat) >= 150);
        AddTech("preservation", "Preservation", "15% less spoilage", "Gather 40 salt", () => Total(ResourceType.Salt) >= 40);
        AddTech("forestry", "Forestry", "Wood +20%", "Chop 600 wood", () => Total(ResourceType.Wood) >= 600);
        AddTech("masonry", "Masonry", "Buildings cost 15% less stone", "Cut 300 stone", () => Total(ResourceType.Stone) >= 300);
        AddTech("carpentry", "Carpentry", "Build 25% faster", "Finish 15 buildings", () => BuildingManager.Instance.All.Count >= 15);
        AddTech("ironworking", "Ironworking", "Mines, smithies, armories +20%", "Mine 80 iron", () => Total(ResourceType.Iron) >= 80);
        AddTech("medicine", "Herbal Medicine", "Healing +40%, people live 3 years longer", "Gather 60 herbs", () => Total(ResourceType.Herbs) >= 60);
        AddTech("husbandry", "Animal Husbandry", "Stables and weavers +25%", "Breed 10 horses", () => Total(ResourceType.Horses) >= 10);
        AddTech("horsemanship", "Horsemanship", "Army +5%", "Own 20 horses at once", () => ResourceBank.Instance.Get(ResourceType.Horses) >= 20);
        AddTech("tactics", "Tactics", "Army +10%", "Fight 3 battles", () => Stats.battles >= 3);
        AddTech("protocol", "Diplomatic Protocol", "+1 diplomacy, opinion gains +20%", "Sign 3 treaties", () => Stats.treaties >= 3);
        AddTech("coinage", "Coinage", "+3 gold every season", "Earn 500 gold", () => Total(ResourceType.Gold) >= 500);
        AddTech("writing", "Writing", "Schools teach twice as well", "Run a staffed school for a while", () => BuildingManager.Instance.StaffedLevelSum(BuildingType.School) >= 2);
    }

    void AddBonus(string name, string effect, string condition, Func<bool> isActive)
    {
        Bonuses.Add(new LiveBonus { name = name, effect = effect, condition = condition, isActive = isActive });
    }

    void DefineBonuses()
    {
        AddBonus("Bustling Town", "Work +5%", "40+ people", () => VillagerManager.Instance.Population >= 40);
        AddBonus("Full Granaries", "Happiness +5", "300+ food stored", () => ResourceBank.Instance.FoodTotal() >= 300);
        AddBonus("Fortified", "Defence +20%", "2+ watchtowers", () => BuildingManager.Instance.CountComplete(BuildingType.Watchtower) >= 2);
        AddBonus("Beloved Ruler", "+1 diplomacy", "Average happiness 70+", () => HappinessManager.Instance != null && HappinessManager.Instance.Average >= 70f);
        AddBonus("War Machine", "Army +15%", "15+ soldiers and a barracks", () => MilitaryManager.Instance.Soldiers().Count >= 15 && BuildingManager.Instance.CountComplete(BuildingType.Barracks) > 0);
        AddBonus("Trade Hub", "+5 gold per season", "A market and 3 trade pacts", () => BuildingManager.Instance.CountComplete(BuildingType.Market) > 0 &&
                 KingdomManager.Instance.CountTreaty(TreatyStatus.TradePact) + KingdomManager.Instance.CountTreaty(TreatyStatus.Alliance) >= 3);
        AddBonus("Faithful Realm", "Happiness +5", "A temple at level 3+", () => MaxLevel(BuildingType.Temple) >= 3);
        AddBonus("Golden Age", "Work +5%, happiness +5", "8 technologies and happiness 60+", () => Known.Count >= 8 && HappinessManager.Instance != null && HappinessManager.Instance.Average >= 60f);
    }

    static int MaxLevel(BuildingType t)
    {
        int best = 0;
        foreach (var b in BuildingManager.Instance.All) if (b.Def.type == t && b.IsComplete) best = Mathf.Max(best, b.Level);
        return best;
    }

    // ---------- Each season ----------

    void OnSeasonChanged(Season s, int year)
    {
        foreach (var t in Techs)
            if (!Known.Contains(t.id) && t.condition()) Discover(t.id, "by doing");

        foreach (var b in Bonuses)
        {
            bool now = b.isActive();
            if (now && !b.active) GameEvents.RaiseNotify("Kingdom bonus active: " + b.name + " (" + b.effect + ").", GameEvents.News);
            if (!now && b.active) GameEvents.RaiseNotify("Kingdom bonus lost: " + b.name + ". (" + b.condition + ")", GameEvents.Attention);
            b.active = now;
        }
    }

    public Tech Find(string id)
    {
        foreach (var t in Techs) if (t.id == id) return t;
        return null;
    }

    public void Discover(string id, string how)
    {
        if (Known.Contains(id)) return;
        var t = Find(id);
        if (t == null) return;
        Known.Add(id);
        GameEvents.RaiseNotify("New technology: " + t.name + "! (" + t.effect + ") Learned " + how + ".", GameEvents.News);
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("Discovered " + t.name + " " + how + ".");
    }

    // A tech from another kingdom (trade, marriage, union). Returns its name or null.
    public string LearnFromKingdom(string kingdomName)
    {
        var unknown = new List<Tech>();
        foreach (var t in Techs) if (!Known.Contains(t.id)) unknown.Add(t);
        if (unknown.Count == 0) return null;
        var pick = unknown[UnityEngine.Random.Range(0, unknown.Count)];
        Discover(pick.id, "from " + kingdomName);
        return pick.name;
    }
}

// Small counters about the whole game that techs and achievements read.
public class ReignStats
{
    public static ReignStats Current = new ReignStats();
    public int battles, battlesWon, treaties, marriages, unions, conquests, duelsWon, plotsFound, coups, elections, births, festivals;
}
