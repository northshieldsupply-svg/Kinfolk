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

    public bool CanAfford(BuildingDef def)
    {
        return Get(ResourceType.Wood) >= def.costWood && Get(ResourceType.Stone) >= def.costStone;
    }

    public void Pay(BuildingDef def)
    {
        amounts[(int)ResourceType.Wood] -= def.costWood;
        amounts[(int)ResourceType.Stone] -= def.costStone;
    }

    public void Refund(BuildingDef def)
    {
        amounts[(int)ResourceType.Wood] += def.costWood;
        amounts[(int)ResourceType.Stone] += def.costStone;
    }
}
