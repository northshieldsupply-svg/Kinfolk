// HappinessManager.cs
// ------------------------------------------------------------
// Every villager has happiness 0-100; the kingdom's is the average.
// Recalculated at the end of every season from simple, visible reasons:
//   food (and variety), a home, warmth, taverns with ale, the temple,
//   healers, luxuries, grief, war, how the king behaves (traits!),
//   being newly conquered, unrest after a disputed succession, scandals...
//
// Thresholds (agreed): 70+ happy (work faster), 40-70 content,
// under 40 unhappy (work slower, loyalty drops), under 15 = riots.
// ------------------------------------------------------------
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class HappinessManager : MonoBehaviour
{
    public static HappinessManager Instance { get; private set; }

    // Kingdom-wide moods that last a few seasons (e.g. "Disputed succession -15").
    [System.Serializable]
    public class Modifier
    {
        public string name;
        public float value;
        public int seasonsLeft;
    }
    public readonly List<Modifier> Modifiers = new List<Modifier>();

    // What the ruler did recently. Villagers react based on their traits.
    public int recentWars, recentGifts, recentTreaties, recentConquests;

    public float Average { get; private set; } = 60f;

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.YearChanged += OnYearChanged;
        GameEvents.VillagerDied += OnVillagerDied;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.YearChanged -= OnYearChanged;
        GameEvents.VillagerDied -= OnVillagerDied;
    }

    public void AddModifier(string name, float value, int seasons)
    {
        foreach (var m in Modifiers)
            if (m.name == name) { m.value = value; m.seasonsLeft = Mathf.Max(m.seasonsLeft, seasons); return; }
        Modifiers.Add(new Modifier { name = name, value = value, seasonsLeft = seasons });
    }

    // Work speed from happiness.
    public static float WorkMultiplier(VillagerData d)
    {
        if (d.happiness >= 70f) return 1.1f;
        if (d.happiness < 15f) return 0.6f;
        if (d.happiness < 40f) return 0.85f;
        return 1f;
    }

    public static string Face(float h) => h >= 70f ? ":)" : h >= 40f ? ":|" : h >= 15f ? ":(" : ">:(";
    public static Color FaceColor(float h) => h >= 70f ? new Color(0.5f, 1f, 0.5f) : h >= 40f ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.4f, 0.35f);

    void OnVillagerDied(Villager v, string cause)
    {
        // Family members grieve.
        var vm = VillagerManager.Instance;
        var d = v.Data;
        var close = new List<int> { d.spouseId, d.fatherId, d.motherId };
        close.AddRange(d.childrenIds);
        foreach (int id in close)
        {
            var f = vm.FindById(id);
            if (f != null) f.Data.grief = Mathf.Max(f.Data.grief, id == d.spouseId || d.childrenIds.Contains(id) ? 25f : 18f);
        }
    }

    void OnYearChanged(int year)
    {
        // The people slowly forget what the king did.
        recentWars = recentWars / 2;
        recentGifts = recentGifts / 2;
        recentTreaties = recentTreaties / 2;
        recentConquests = recentConquests / 2;
    }

    void OnSeasonChanged(Season s, int year)
    {
        var vm = VillagerManager.Instance;
        var food = FoodSystem.Instance;
        var bm = BuildingManager.Instance;
        bool atWar = KingdomManager.Instance != null && KingdomManager.Instance.AtWarWithAnyone();
        int temple = Mathf.Min(10, bm.StaffedLevelSum(BuildingType.Temple) * 2);
        bool healer = bm.StaffedLevelSum(BuildingType.HealersHouse) > 0;

        float kingdomMods = 0f;
        foreach (var m in Modifiers) kingdomMods += m.value;
        kingdomMods += TechManager.HappinessBonus;

        float total = 0f;
        int unhappyRioters = 0, adults = 0;
        var sb = new StringBuilder();

        foreach (var v in vm.All)
        {
            var d = v.Data;
            sb.Length = 0;
            float target = 50f;

            void Add(string reason, float value)
            {
                if (Mathf.Abs(value) < 0.5f) return;
                target += value;
                sb.Append(value > 0 ? "+" : "").Append(Mathf.RoundToInt(value)).Append(" ").Append(reason).Append("\n");
            }

            if (food.LastSeasonFed) Add("well fed", 8f); else Add("hungry", -25f * Mathf.Max(0.3f, food.LastShortage));
            if (food.LastKindsEaten > 1) Add("varied food", 3f * (food.LastKindsEaten - 1));
            if (!d.IsRoyal) { if (v.Home != null) Add("has a home", 5f); else Add("homeless", -15f); }
            if (food.LastWinterNoFirewood) Add("cold winter (no firewood)", -10f);
            if (food.LastWinterNoClothes) Add("no warm clothes", -6f);
            if (food.AleServed) Add("ale at the tavern", 8f);
            if (temple > 0) Add("temple", d.traits != null && System.Array.IndexOf(d.traits, "Cynical") >= 0 ? 0f : HasTrait(d, "Pious") ? temple * 2f : temple);
            if (healer) Add("healers nearby", 3f);
            if (food.LuxuriesUsed > 0) Add("spices and silk", 5f * food.LuxuriesUsed);
            if (d.grief > 0f) Add("grieving", -d.grief);
            if (d.sick) Add("sick", -12f);
            if (HasTrait(d, "Cheerful")) Add("cheerful nature", 5f);
            if (HasTrait(d, "Gloomy")) Add("gloomy nature", -5f);

            // War and the king's deeds, seen through each person's traits.
            if (atWar)
            {
                if (HasTrait(d, "Brave")) Add("proud to be at war (Brave)", 4f);
                else if (HasTrait(d, "Cautious")) Add("afraid of the war (Cautious)", -8f);
                else Add("worried about the war", -3f);
            }
            if (recentGifts > 0)
            {
                if (HasTrait(d, "Generous")) Add("likes the king's generosity", Mathf.Min(6f, recentGifts * 2f));
                if (HasTrait(d, "Greedy")) Add("hates the king giving gold away", -Mathf.Min(6f, recentGifts * 2f));
            }
            if (recentConquests > 0)
            {
                if (HasTrait(d, "Ambitious")) Add("glory of conquest (Ambitious)", 5f);
                if (HasTrait(d, "Honest") || HasTrait(d, "Patient")) Add("dislikes the conquests", -4f);
            }
            if (recentTreaties > 0 && HasTrait(d, "Patient")) Add("likes peaceful treaties", 3f);
            if (recentWars > 0 && HasTrait(d, "Hot-tempered")) Add("enjoys the king's fighting spirit", 3f);
            if (v.IsSoldier) Add(HasTrait(d, "Brave") ? "a soldier's pride" : "hard soldier's life", HasTrait(d, "Brave") ? 2f : -3f);
            if (!string.IsNullOrEmpty(d.origin) && d.loyalty < 5 && !d.IsRoyal) Add("misses " + d.origin, -8f);
            if (d.wasPassedOver) Add("passed over for the throne", -20f);
            foreach (var m in Modifiers) Add(m.name, m.value);
            if (TechManager.HappinessBonus > 0f) Add("kingdom bonuses", TechManager.HappinessBonus);

            target = Mathf.Clamp(target, 0f, 100f);
            d.happiness = Mathf.Clamp(d.happiness + (target - d.happiness) * 0.5f, 0f, 100f);
            d.happinessReasons = sb.ToString().TrimEnd();
            d.grief = Mathf.Max(0f, d.grief - 6f);

            // Loyalty follows happiness, slowly.
            if (d.happiness < 30f && Random.value < 0.25f) d.loyalty = Mathf.Max(1, d.loyalty - 1);
            if (d.happiness > 75f && Random.value < 0.15f) d.loyalty = Mathf.Min(10, d.loyalty + 1);

            total += d.happiness;
            if (d.age >= 14) { adults++; if (d.happiness < 15f) unhappyRioters++; }
        }
        Average = vm.Population > 0 ? total / vm.Population : 0f;

        // Kingdom moods wear off.
        for (int i = Modifiers.Count - 1; i >= 0; i--)
            if (--Modifiers[i].seasonsLeft <= 0) Modifiers.RemoveAt(i);

        // Riots: a quarter of adults are miserable.
        if (adults >= 4 && unhappyRioters >= adults / 4f) Riot(unhappyRioters);
        else if (Average < 40f) GameEvents.RaiseNotify("Your people are unhappy (" + Mathf.RoundToInt(Average) + "). Check the People tab for reasons.", GameEvents.Attention);
    }

    static bool HasTrait(VillagerData d, string t) => d.traits != null && System.Array.IndexOf(d.traits, t) >= 0;

    void Riot(int rioters)
    {
        var bank = ResourceBank.Instance;
        float food = bank.TakeFood(bank.FoodTotal() * 0.15f, out _);
        float gold = bank.Take(ResourceType.Gold, bank.Get(ResourceType.Gold) * 0.2f);
        var target = BuildingManager.Instance.RandomBuilding();
        GameEvents.RaiseBigEvent(rioters + " angry villagers are RIOTING! They took " + Mathf.RoundToInt(food) + " food and " + Mathf.RoundToInt(gold) + " gold.",
                                 target != null ? target.Center : (Vector3?)null);
        if (target != null) BuildingManager.Instance.DestroyBuilding(target, "rioters");
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("Riots broke out. " + rioters + " villagers took to the streets.");
        // Letting off steam calms them a little.
        foreach (var v in VillagerManager.Instance.All) if (v.Data.happiness < 15f) v.Data.happiness += 10f;
        if (HallOfRecords.Instance != null && HallOfRecords.Instance.CurrentReign != null) HallOfRecords.Instance.CurrentReign.riots++;
    }

    // Kingdom tab button: a royal feast.
    public const int FeastFood = 80, FeastGold = 20;
    public void HoldFeast()
    {
        var bank = ResourceBank.Instance;
        if (bank.FoodTotal() < FeastFood || bank.Get(ResourceType.Gold) < FeastGold)
        {
            GameEvents.RaiseNotify("A feast needs " + FeastFood + " food and " + FeastGold + " gold.", GameEvents.Attention);
            return;
        }
        bank.TakeFood(FeastFood, out _);
        bank.Take(ResourceType.Gold, FeastGold);
        AddModifier("royal feast", 12f, 2);
        foreach (var v in VillagerManager.Instance.All) v.Data.happiness = Mathf.Min(100f, v.Data.happiness + 6f);
        GameEvents.RaiseNotify("The king holds a great feast! Everyone is happier for a while.", GameEvents.News);
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("A great royal feast was held.");
    }
}
