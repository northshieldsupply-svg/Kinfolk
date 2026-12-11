// ResourceBank.cs
// ------------------------------------------------------------
// How much wood, stone and food the village has in storage.
//
// Resources only arrive here when a villager actually CARRIES them to a
// storage building (the Chieftain's Hut for now). Building something
// spends from here straight away.
// ------------------------------------------------------------
using System;
using UnityEngine;

public class ResourceBank : MonoBehaviour
{
    public static ResourceBank Instance { get; private set; }

    // One number per ResourceType (Wood, Stone, Food...).
    float[] amounts;
    // What we had when the current season started, for the trend arrows.
    float[] atSeasonStart;
    // Everything ever added (for the Hall of Records: "gold/food gathered in this reign").
    float[] totalGathered;

    void Awake()
    {
        Instance = this;
        int count = Enum.GetValues(typeof(ResourceType)).Length;
        amounts = new float[count];
        atSeasonStart = new float[count];
        totalGathered = new float[count];

        amounts[(int)ResourceType.Wood] = Game.Settings.startWood;
        amounts[(int)ResourceType.Stone] = Game.Settings.startStone;
        amounts[(int)ResourceType.Food] = Game.Settings.startFood;
        amounts[(int)ResourceType.Gold] = Game.Settings.startGold;
        Array.Copy(amounts, atSeasonStart, count);

        GameEvents.SeasonChanged += OnSeasonChanged;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeasonChanged;

    void OnSeasonChanged(Season s, int year)
    {
        // Runs AFTER the food system has eaten (FoodSystem subscribes first),
        // so the next season's trend starts from the post-meal amount.
        Array.Copy(amounts, atSeasonStart, amounts.Length);
    }

    public float Get(ResourceType type) => amounts[(int)type];

    // Whole number for showing in the UI.
    public int GetDisplay(ResourceType type) => Mathf.FloorToInt(amounts[(int)type]);

    // How much this resource went up (+) or down (-) since the season began.
    public float ChangeThisSeason(ResourceType type) => amounts[(int)type] - atSeasonStart[(int)type];

    public void Add(ResourceType type, float amount)
    {
        amounts[(int)type] += amount;
        if (amount > 0f) totalGathered[(int)type] += amount;
    }

    public float TotalGathered(ResourceType type) => totalGathered[(int)type];

    // Takes up to "amount". Returns how much was actually taken
    // (less than asked if we ran short).
    public float Take(ResourceType type, float amount)
    {
        float taken = Mathf.Min(amount, amounts[(int)type]);
        amounts[(int)type] -= taken;
        return taken;
    }

    // "multiplier" is used for upgrades (cost x level) and refunds (half).
    public bool CanAfford(BuildingDef def, float multiplier = 1f)
    {
        float discount = TechManager.StoneDiscount;
        return Get(ResourceType.Wood) >= Mathf.Round(def.costWood * multiplier)
            && Get(ResourceType.Stone) >= Mathf.Round(def.costStone * multiplier * discount)
            && Get(ResourceType.Iron) >= Mathf.Round(def.costIron * multiplier);
    }

    public void Pay(BuildingDef def, float multiplier = 1f)
    {
        float discount = TechManager.StoneDiscount;
        amounts[(int)ResourceType.Wood] -= Mathf.Round(def.costWood * multiplier);
        amounts[(int)ResourceType.Stone] -= Mathf.Round(def.costStone * multiplier * discount);
        amounts[(int)ResourceType.Iron] -= Mathf.Round(def.costIron * multiplier);
    }

    public void Refund(BuildingDef def, float multiplier = 1f)
    {
        amounts[(int)ResourceType.Wood] += Mathf.Round(def.costWood * multiplier);
        amounts[(int)ResourceType.Stone] += Mathf.Round(def.costStone * multiplier);
        amounts[(int)ResourceType.Iron] += Mathf.Round(def.costIron * multiplier);
    }

    // ---------- Food (several kinds are edible) ----------

    // All edible food, counted in "food value" (bread is worth 1.5, meat 1.2...).
    public float FoodTotal()
    {
        float total = 0f;
        foreach (var t in ResourceInfo.Edible) total += Get(t) * ResourceInfo.FoodValue(t);
        return total;
    }

    // Eats up to "value" worth of food, most perishable first.
    // Returns how much was eaten, and which kinds (for the food-variety happiness bonus).
    public float TakeFood(float value, out int kindsEaten)
    {
        kindsEaten = 0;
        float eaten = 0f;
        foreach (var t in ResourceInfo.Edible)
        {
            if (eaten >= value - 0.001f) break;
            float worth = ResourceInfo.FoodValue(t);
            float units = Mathf.Min(Get(t), (value - eaten) / worth);
            if (units <= 0.001f) continue;
            Take(t, units);
            eaten += units * worth;
            kindsEaten++;
        }
        return eaten;
    }

    // ---------- Saving ----------
    public float[] SaveAmounts() => (float[])amounts.Clone();
    public float[] SaveTotals() => (float[])totalGathered.Clone();
    public void Restore(float[] savedAmounts, float[] savedTotals)
    {
        if (savedAmounts != null) for (int i = 0; i < savedAmounts.Length && i < amounts.Length; i++) amounts[i] = savedAmounts[i];
        if (savedTotals != null) for (int i = 0; i < savedTotals.Length && i < totalGathered.Length; i++) totalGathered[i] = savedTotals[i];
        Array.Copy(amounts, atSeasonStart, amounts.Length);
    }

    // Change of food (all kinds) this season, for the top bar arrow.
    public float FoodChangeThisSeason()
    {
        float change = 0f;
        foreach (var t in ResourceInfo.Edible) change += ChangeThisSeason(t) * ResourceInfo.FoodValue(t);
        return change;
    }
}
