// FoodSystem.cs
// ------------------------------------------------------------
// At the END of every season:
//   1. SPOILAGE: some food rots (meat fastest). Granaries and salt help,
//      salted meat never spoils. Lots of rotten food raises plague risk.
//   2. EATING: everyone eats (more in winter), most perishable food first.
//      Eating several kinds of food makes people happier.
//   3. WINTER: every villager burns 1 wood as firewood, and the village
//      wears out clothing. No firewood or no clothes = cold and unhappy.
//   4. HEALING: healers use herbs to heal the sick and wounded.
//   5. Health changes, and anyone at 0 health dies.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class FoodSystem : MonoBehaviour
{
    public static FoodSystem Instance { get; private set; }

    // Results of the last season, read by the happiness system.
    public bool LastSeasonFed { get; private set; } = true;
    public float LastShortage { get; private set; }
    public int LastKindsEaten { get; private set; } = 1;
    public bool LastWinterNoFirewood { get; private set; }
    public bool LastWinterNoClothes { get; private set; }
    public float LastSpoiled { get; private set; }
    public bool AleServed { get; private set; }
    public int LuxuriesUsed { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeasonChanged;

    public float FoodNeededThisSeason() => FoodNeededFor(GameClock.Instance.CurrentSeason);

    float FoodNeededFor(Season season)
    {
        float perPerson = Game.Settings.foodPerVillagerPerSeason;
        if (season == Season.Winter) perPerson *= Game.Settings.winterFoodMultiplier;
        float total = 0f;
        foreach (var v in VillagerManager.Instance.All) total += v.Data.age < 10 ? perPerson * 0.5f : perPerson;
        return total;
    }

    // Fraction of spoilage prevented by granaries (each level 6%, level 5 granary = "cooling" bonus).
    public static float GranaryProtection()
    {
        float p = 0f;
        foreach (var b in BuildingManager.Instance.All)
        {
            if (b.Def.type != BuildingType.Granary || !b.IsComplete) continue;
            p += 0.06f * b.Level + (b.Level >= 5 ? 0.15f : 0f);
        }
        return Mathf.Min(0.85f, p + TechManager.SpoilageReduction);
    }

    void OnSeasonChanged(Season newSeason, int year)
    {
        Season ended = GameClock.PreviousSeason(newSeason);
        var settings = Game.Settings;
        var bank = ResourceBank.Instance;
        var vm = VillagerManager.Instance;

        // 1. Spoilage
        float protect = GranaryProtection();
        bool salted = bank.Get(ResourceType.Salt) >= 1f;
        float spoiled = 0f;
        foreach (ResourceType t in System.Enum.GetValues(typeof(ResourceType)))
        {
            float rate = ResourceInfo.SpoilRate(t) * (1f - protect);
            if (rate <= 0f) continue;
            if (salted && t == ResourceType.Meat) rate *= 0.5f;   // a bit of salt helps meat keep
            float lost = bank.Get(t) * rate;
            bank.Take(t, lost);
            if (ResourceInfo.IsEdible(t)) spoiled += lost;
        }
        if (salted) bank.Take(ResourceType.Salt, Mathf.Min(bank.Get(ResourceType.Salt), 1f + vm.Population / 20f));
        LastSpoiled = spoiled;
        if (spoiled > 25f) GameEvents.RaiseNotify(Mathf.RoundToInt(spoiled) + " food spoiled. Granaries and salt keep food fresh.", GameEvents.Attention);

        // 2. Eat
        float needed = FoodNeededFor(ended);
        float eaten = bank.TakeFood(needed, out int kinds);
        bool enoughFood = eaten >= needed - 0.01f;
        float shortage = needed > 0f ? 1f - eaten / needed : 0f;
        LastSeasonFed = enoughFood;
        LastShortage = shortage;
        LastKindsEaten = Mathf.Max(1, kinds);
        if (!enoughFood) GameEvents.RaiseNotify("Not enough food! Your people are starving.", GameEvents.Urgent);

        // Taverns serve ale, and people enjoy spices and silk if you have them.
        int taverns = BuildingManager.Instance.StaffedLevelSum(BuildingType.Tavern);
        AleServed = false;
        if (taverns > 0 && bank.Get(ResourceType.Ale) >= 1f)
        {
            bank.Take(ResourceType.Ale, Mathf.Min(bank.Get(ResourceType.Ale), vm.Population / 4f + 1f));
            AleServed = true;
        }
        LuxuriesUsed = 0;
        foreach (var lux in new[] { ResourceType.Spices, ResourceType.Silk })
        {
            float use = Mathf.Max(1f, vm.Population / 15f);
            if (bank.Get(lux) >= use) { bank.Take(lux, use); LuxuriesUsed++; }
        }

        // 3. Winter: firewood and clothing
        bool endOfWinter = ended == Season.Winter;
        LastWinterNoFirewood = false;
        LastWinterNoClothes = false;
        if (ended == Season.Winter)
        {
            float firewood = vm.Population * (DisasterManager.Instance != null && DisasterManager.Instance.BlizzardThisWinter ? 2f : 1f);
            float burned = bank.Take(ResourceType.Wood, firewood);
            LastWinterNoFirewood = burned < firewood - 0.01f;
            if (LastWinterNoFirewood) GameEvents.RaiseNotify("You ran out of firewood! Everyone was cold this winter.", GameEvents.Urgent);

            float clothesNeeded = vm.Population / 3f;
            float worn = bank.Take(ResourceType.Clothing, clothesNeeded);
            LastWinterNoClothes = worn < clothesNeeded - 0.01f;
            if (LastWinterNoClothes) GameEvents.RaiseNotify("Not enough warm clothing this winter. Build a Weaver.", GameEvents.Attention);
        }

        int homeless = vm.HomelessCount;
        if (endOfWinter && homeless > 0)
            GameEvents.RaiseNotify(homeless + " homeless villagers suffered through the cold. Build houses!", GameEvents.Attention);

        // 4. Healers: each worker heals using herbs.
        float healing = 0f;
        foreach (var b in BuildingManager.Instance.All)
        {
            if (b.Def.type != BuildingType.HealersHouse || !b.IsComplete) continue;
            foreach (var w in b.Workers)
            {
                if (bank.Take(ResourceType.Herbs, 2f) < 2f) break;
                healing += (5f + w.Data.GetSkill(Skill.Healing).level * 2f) * b.LevelSpeed * TechManager.HealingMultiplier;
                w.Data.AddSkillXp(Skill.Healing, 0.2f);
            }
        }
        float healPerPerson = vm.Population > 0 ? Mathf.Min(30f, healing * 4f / vm.Population) : 0f;

        // 5. Health changes
        var dead = new List<Villager>();
        foreach (var v in vm.All)
        {
            VillagerData d = v.Data;
            bool cold = endOfWinter && (v.Home == null || LastWinterNoFirewood);

            if (!enoughFood)
            {
                d.health -= settings.hungerDamage * shortage;
                d.hungrySeasons++;
            }
            else d.hungrySeasons = 0;

            if (cold) d.health -= settings.coldDamage * (v.Home == null ? 1f : 0.6f);
            if (endOfWinter && LastWinterNoClothes) d.health -= 5f;
            if (enoughFood && !cold) d.health += settings.seasonalHealing;
            d.health += healPerPerson;
            if (d.sick && healPerPerson > 5f && Random.value < 0.5f) d.sick = false;

            d.health = Mathf.Clamp(d.health, 0f, 100f);
            if (d.health <= 0f) dead.Add(v);
        }

        foreach (var v in dead)
            vm.Kill(v, v.Data.sick ? "plague" : v.Data.hungrySeasons > 0 ? "starvation" : "cold");
    }
}
