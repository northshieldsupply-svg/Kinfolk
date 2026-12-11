// FoodSystem.cs
// ------------------------------------------------------------
// At the END of every season:
//   1. Everyone eats (more in winter, to stay warm).
//   2. If there wasn't enough food, everyone gets hungry and loses health.
//   3. At the end of winter, villagers without a home lose health from the cold.
//   4. Fed (and warm) villagers heal a bit.
//   5. Anyone at 0 health dies.
//
// Simple numbers, but they connect: farms stop in winter, so you must store
// food in summer/autumn, and you need houses before the first winter.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class FoodSystem : MonoBehaviour
{
    public static FoodSystem Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeasonChanged;

    // How much food the village will eat at the end of the CURRENT season.
    public float FoodNeededThisSeason()
    {
        return FoodNeededFor(GameClock.Instance.CurrentSeason);
    }

    float FoodNeededFor(Season season)
    {
        float perPerson = Game.Settings.foodPerVillagerPerSeason;
        if (season == Season.Winter) perPerson *= Game.Settings.winterFoodMultiplier;
        return perPerson * VillagerManager.Instance.Population;
    }

    void OnSeasonChanged(Season newSeason, int year)
    {
        Season ended = GameClock.PreviousSeason(newSeason);
        var settings = Game.Settings;

        // 1. Eat.
        float needed = FoodNeededFor(ended);
        float eaten = ResourceBank.Instance.Take(ResourceType.Food, needed);
        bool enoughFood = eaten >= needed - 0.01f;
        // If food ran short, damage is scaled by how short it was (half short = half damage).
        float shortage = needed > 0f ? 1f - eaten / needed : 0f;

        if (!enoughFood)
            GameEvents.RaiseNotify("Not enough food! Your people are starving.", GameEvents.Urgent);

        bool endOfWinter = ended == Season.Winter;
        int homeless = VillagerManager.Instance.HomelessCount;
        if (endOfWinter && homeless > 0)
            GameEvents.RaiseNotify(homeless + " homeless villagers suffered through the cold. Build houses!", GameEvents.Attention);

        // 2-4. Health changes. Copy the list, because people may die while we loop.
        var dead = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All)
        {
            VillagerData d = v.Data;
            bool cold = endOfWinter && v.Home == null;

            if (!enoughFood)
            {
                d.health -= settings.hungerDamage * shortage;
                d.hungrySeasons++;
            }
            else
            {
                d.hungrySeasons = 0;
            }

            if (cold) d.health -= settings.coldDamage;
            if (enoughFood && !cold) d.health += settings.seasonalHealing;

            d.health = Mathf.Clamp(d.health, 0f, 100f);
            if (d.health <= 0f) dead.Add(v);
        }

        // 5. Deaths.
        foreach (var v in dead)
            VillagerManager.Instance.Kill(v, v.Data.hungrySeasons > 0 ? "starvation" : "cold");

        if (VillagerManager.Instance.Population == 0)
            GameEvents.RaiseNotify("Everyone has died. Game over.", GameEvents.Urgent);
    }
}
