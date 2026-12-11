// TradeManager.cs
// ------------------------------------------------------------
// Buying and selling at the MARKET (tap the market building).
// How much you can trade each season depends on the market's level
// (agreed design): level 1 = carried by hand, level 2 = pack horse
// (needs a horse), level 3+ = wagons (needs horses).
// Spices and silk can only be bought here: they make people happy
// and are prized as gifts.
// Selling gets half the buying price.
// ------------------------------------------------------------
using UnityEngine;

public class TradeManager : MonoBehaviour
{
    public static TradeManager Instance { get; private set; }

    public float usedThisSeason;

    public static readonly ResourceType[] Goods =
    {
        ResourceType.Spices, ResourceType.Silk, ResourceType.Salt, ResourceType.Iron, ResourceType.Herbs,
        ResourceType.Tools, ResourceType.Weapons, ResourceType.Clothing, ResourceType.Horses, ResourceType.Ale,
        ResourceType.Food, ResourceType.Wood, ResourceType.Stone, ResourceType.Gems,
    };

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeason;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeason;
    void OnSeason(Season s, int y) => usedThisSeason = 0f;

    public static Building BestMarket()
    {
        Building best = null;
        foreach (var b in BuildingManager.Instance.All)
            if (b.Def.type == BuildingType.Market && b.IsComplete && (best == null || b.Level > best.Level)) best = b;
        return best;
    }

    public static string TransportName(int level)
    {
        float horses = ResourceBank.Instance.Get(ResourceType.Horses);
        if (level >= 3 && horses >= 2f) return "wagons";
        if (level >= 2 && horses >= 1f) return "pack horse";
        return "carried by hand";
    }

    // Units of goods per season.
    public float Capacity()
    {
        var m = BestMarket();
        if (m == null) return 0f;
        float horses = ResourceBank.Instance.Get(ResourceType.Horses);
        float cap = 10f;
        if (m.Level >= 2 && horses >= 1f) cap = 25f;
        if (m.Level >= 3 && horses >= 2f) cap = 50f * (m.Level - 2);
        if (KingdomManager.Instance != null) cap += 5f * (KingdomManager.Instance.CountTreaty(TreatyStatus.TradePact) + KingdomManager.Instance.CountTreaty(TreatyStatus.Alliance));
        return cap;
    }

    public float Left => Mathf.Max(0f, Capacity() - usedThisSeason);

    public void Buy(ResourceType t, int units)
    {
        units = Mathf.Min(units, Mathf.FloorToInt(Left));
        int cost = units * ResourceInfo.Price(t);
        if (units <= 0) { GameEvents.RaiseNotify("The market can't carry more this season. Upgrade it (and get horses) to trade more.", GameEvents.Attention); return; }
        if (ResourceBank.Instance.Get(ResourceType.Gold) < cost) { GameEvents.RaiseNotify("Not enough gold (need " + cost + ").", GameEvents.Attention); return; }
        ResourceBank.Instance.Take(ResourceType.Gold, cost);
        ResourceBank.Instance.Add(t, units);
        usedThisSeason += units;
    }

    public void Sell(ResourceType t, int units)
    {
        units = Mathf.Min(units, Mathf.FloorToInt(Left), Mathf.FloorToInt(ResourceBank.Instance.Get(t)));
        if (units <= 0) return;
        ResourceBank.Instance.Take(t, units);
        int gain = Mathf.Max(1, units * ResourceInfo.Price(t) / 2);
        ResourceBank.Instance.Add(ResourceType.Gold, gain);
        usedThisSeason += units;
    }
}
