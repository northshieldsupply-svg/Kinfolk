// AchievementManager.cs
// ------------------------------------------------------------
// Achievements, remembered across all your playthroughs.
// Agreed split: easy / hard / really hard / nearly impossible, plus the
// epithet board (every king's title you've ever earned).
//
// There's no online server yet, so "% of players who earned it" can't be
// shown; each achievement shows its difficulty tier instead.
// To add one: one line in Define(), with a condition checked every season.
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance { get; private set; }

    public enum Tier { Easy, Hard, ReallyHard, NearlyImpossible }

    public class Achievement
    {
        public string id, name, description;
        public Tier tier;
        public Func<bool> condition;
        public bool Unlocked => PlayerPrefs.GetInt("kf_ach_" + id, 0) == 1;
    }

    public readonly List<Achievement> All = new List<Achievement>();

    void Awake()
    {
        Instance = this;
        Define();
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.RulerChanged += OnRulerChanged;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.RulerChanged -= OnRulerChanged;
    }

    void Add(string id, string name, string desc, Tier tier, Func<bool> condition)
    {
        All.Add(new Achievement { id = id, name = name, description = desc, tier = tier, condition = condition });
    }

    static int Pop => VillagerManager.Instance.Population;
    static int Year => GameClock.Instance.Year;
    static ReignStats S => ReignStats.Current;
    static KingdomManager KM => KingdomManager.Instance;
    static BuildingManager BM => BuildingManager.Instance;
    static float Total(ResourceType t) => ResourceBank.Instance.TotalGathered(t);
    static int Reigns => HallOfRecords.Instance != null ? HallOfRecords.Instance.Reigns.Count : 1;
    static int Ruled => KM.CountWithFate(KingdomFate.United) + KM.CountWithFate(KingdomFate.Conquered) + KM.CountWithFate(KingdomFate.Vassal);

    void Define()
    {
        // ---- Easy ----
        Add("first_winter", "Through the Snow", "Survive your first winter.", Tier.Easy, () => Year >= 2);
        Add("pop25", "A Growing Village", "Reach 25 people.", Tier.Easy, () => Pop >= 25);
        Add("first_birth", "New Blood", "A baby is born in your kingdom.", Tier.Easy, () => S.births >= 1);
        Add("bread", "Daily Bread", "Bake your first bread.", Tier.Easy, () => Total(ResourceType.Bread) >= 1);
        Add("salted", "Salt of the Earth", "Make salted meat.", Tier.Easy, () => Total(ResourceType.SaltedMeat) >= 1);
        Add("ale", "Cheers!", "Brew ale and serve it at a tavern.", Tier.Easy, () => FoodSystem.Instance.AleServed);
        Add("trade", "Open for Business", "Sign a trade pact.", Tier.Easy, () => S.treaties >= 1);
        Add("upgrade", "Moving Up", "Upgrade any building.", Tier.Easy, () => MaxLevelAny() >= 2);
        Add("longhouse", "The Longhouse", "Upgrade your royal seat to a Longhouse.", Tier.Easy, () => SeatLevel() >= 2);
        Add("council", "Voice of the People", "Elect a council.", Tier.Easy, () => S.elections >= 1);
        Add("tech1", "Bright Idea", "Discover a technology.", Tier.Easy, () => TechManager.Instance.Known.Count >= 1);
        Add("spy", "Eyes Abroad", "Send a spy.", Tier.Easy, () => MilitaryManager.Instance.Spies.Count >= 1);
        Add("explorer", "Explorer", "Discover 4 kingdoms.", Tier.Easy, () => Discovered() >= 4);
        Add("gold200", "Coin Purse", "Hold 200 gold.", Tier.Easy, () => ResourceBank.Instance.Get(ResourceType.Gold) >= 200);
        Add("happy", "Content Folk", "Average happiness of 70 or more.", Tier.Easy, () => HappinessManager.Instance.Average >= 70f);
        Add("win_battle", "First Blood", "Win a battle.", Tier.Easy, () => S.battlesWon >= 1);
        Add("gem", "Shiny!", "Find a gemstone.", Tier.Easy, () => Total(ResourceType.Gems) >= 1);
        Add("horse", "Saddle Up", "Breed a horse.", Tier.Easy, () => Total(ResourceType.Horses) >= 1);

        // ---- Hard ----
        Add("pop60", "Bustling Town", "Reach 60 people.", Tier.Hard, () => Pop >= 60);
        Add("castle", "A Proper Castle", "Upgrade your royal seat to a Castle.", Tier.Hard, () => SeatLevel() >= 5);
        Add("unite1", "Hand in Hand", "Unite with a kingdom peacefully.", Tier.Hard, () => S.unions >= 1);
        Add("conquer1", "By the Sword", "Conquer a kingdom.", Tier.Hard, () => S.conquests >= 1);
        Add("duel", "Champion", "Win a champion duel.", Tier.Hard, () => S.duelsWon >= 1);
        Add("plot", "Nothing Escapes Me", "Uncover a plot against the crown.", Tier.Hard, () => S.plotsFound >= 1);
        Add("third_ruler", "Dynasty", "Have three rulers in your line.", Tier.Hard, () => Reigns >= 3);
        Add("tech8", "Age of Learning", "Know 8 technologies.", Tier.Hard, () => TechManager.Instance.Known.Count >= 8);
        Add("year50", "Half a Century", "Reach year 50.", Tier.Hard, () => Year >= 50);
        Add("allied3", "Friends Everywhere", "Have 3 alliances at once.", Tier.Hard, () => KM.CountTreaty(TreatyStatus.Alliance) >= 3);
        Add("food1000", "Overflowing Stores", "Store 1000 food.", Tier.Hard, () => ResourceBank.Instance.FoodTotal() >= 1000);
        Add("army30", "Grand Army", "Have 30 soldiers.", Tier.Hard, () => MilitaryManager.Instance.Soldiers().Count >= 30);

        // ---- Really hard ----
        Add("half_world", "Half the World", "Rule half of all kingdoms.", Tier.ReallyHard, () => Ruled * 2 >= KM.Kingdoms.Count);
        Add("pop150", "City of Kin", "Reach 150 people.", Tier.ReallyHard, () => Pop >= 150);
        Add("year200", "Two Centuries", "Reach year 200.", Tier.ReallyHard, () => Year >= 200);
        Add("all_tech", "Master of All", "Know every technology.", Tier.ReallyHard, () => TechManager.Instance.Known.Count >= TechManager.Instance.Techs.Count);
        Add("ten_rulers", "Ten Crowns", "Have ten rulers in your line.", Tier.ReallyHard, () => Reigns >= 10);

        // ---- Nearly impossible ----
        Add("unite_world", "One Crown", "Rule the whole world before the asteroid.", Tier.NearlyImpossible, () => KM.WorldUnited);
        Add("peaceful_world", "The Peaceful Path", "Rule the whole world without conquering anyone.", Tier.NearlyImpossible, () => KM.WorldUnited && S.conquests == 0);
        Add("speedrun", "The Blink of an Eye", "Rule the whole world before year 100.", Tier.NearlyImpossible, () => KM.WorldUnited && Year < 100);
    }

    static int MaxLevelAny()
    {
        int best = 1;
        foreach (var b in BM.All) best = Mathf.Max(best, b.Level);
        return best;
    }

    static int SeatLevel() => BM.RoyalSeat != null ? BM.RoyalSeat.Level : 1;

    static int Discovered()
    {
        int n = 0;
        foreach (var k in KM.Kingdoms) if (k.discovered) n++;
        return n;
    }

    void OnSeasonChanged(Season s, int year)
    {
        foreach (var a in All)
        {
            if (a.Unlocked) continue;
            bool done;
            try { done = a.condition(); } catch { done = false; }
            if (done) Unlock(a.id);
        }
    }

    public void Unlock(string id)
    {
        foreach (var a in All)
        {
            if (a.id != id || a.Unlocked) continue;
            PlayerPrefs.SetInt("kf_ach_" + id, 1);
            PlayerPrefs.Save();
            GameEvents.RaiseNotify("Achievement unlocked: " + a.name + " (" + TierName(a.tier) + ")", GameEvents.News);
            if (SoundManager.Instance != null) SoundManager.Instance.PlayChime();
        }
    }

    public int UnlockedCount()
    {
        int n = 0;
        foreach (var a in All) if (a.Unlocked) n++;
        return n;
    }

    public static string TierName(Tier t)
    {
        switch (t)
        {
            case Tier.Easy: return "easy";
            case Tier.Hard: return "hard";
            case Tier.ReallyHard: return "really hard";
            default: return "nearly impossible";
        }
    }

    // ---------- Epithet board ----------

    // When a reign ends, its epithet goes on the board forever.
    void OnRulerChanged(Villager v)
    {
        var hall = HallOfRecords.Instance;
        if (hall == null || hall.Reigns.Count < 2) return;
        var ended = hall.Reigns[hall.Reigns.Count - 2];
        RecordEpithet(ended.Epithet(out _));
    }

    public static void RecordEpithet(string epithet)
    {
        string list = PlayerPrefs.GetString("kf_epithets", "");
        if (("|" + list + "|").Contains("|" + epithet + "|")) return;
        PlayerPrefs.SetString("kf_epithets", list.Length == 0 ? epithet : list + "|" + epithet);
        PlayerPrefs.Save();
    }

    public static string[] EarnedEpithets()
    {
        string list = PlayerPrefs.GetString("kf_epithets", "");
        return list.Length == 0 ? new string[0] : list.Split('|');
    }
}
