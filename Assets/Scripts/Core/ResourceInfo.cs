// ResourceInfo.cs
// ------------------------------------------------------------
// Facts about each resource: its display name, whether people eat it
// (and how filling it is), and how fast it spoils each season.
// ------------------------------------------------------------
using UnityEngine;

public static class ResourceInfo
{
    // Resources shown in the main top bar. Everything else is in the dropdown.
    public static readonly ResourceType[] TopBar =
        { ResourceType.Wood, ResourceType.Stone, ResourceType.Iron, ResourceType.Gold };

    // Everything people can eat, most perishable first (that's the order it gets eaten).
    public static readonly ResourceType[] Edible =
        { ResourceType.Meat, ResourceType.Food, ResourceType.Bread, ResourceType.SaltedMeat };

    public static string Name(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Food: return "Vegetables";
            case ResourceType.SaltedMeat: return "Salted meat";
            default: return t.ToString();
        }
    }

    // How much "food" one unit is worth when eaten. 0 = not edible.
    public static float FoodValue(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Food: return 1f;
            case ResourceType.Bread: return 1.5f;
            case ResourceType.Meat: return 1.2f;
            case ResourceType.SaltedMeat: return 1.2f;
            default: return 0f;
        }
    }

    public static bool IsEdible(ResourceType t) => FoodValue(t) > 0f;

    // Fraction lost every season before granaries and salt help.
    public static float SpoilRate(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Meat: return 0.2f;
            case ResourceType.Food: return 0.1f;
            case ResourceType.Bread: return 0.08f;
            case ResourceType.Wheat: return 0.03f;
            case ResourceType.Barley: return 0.03f;
            case ResourceType.Flour: return 0.03f;
            default: return 0f;
        }
    }

    // Market prices in gold (buy price; selling gets half).
    public static int Price(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Spices: return 12;
            case ResourceType.Silk: return 15;
            case ResourceType.Gems: return 25;
            case ResourceType.Horses: return 10;
            case ResourceType.Weapons: return 6;
            case ResourceType.Tools: return 5;
            case ResourceType.Iron: return 3;
            case ResourceType.Salt: return 2;
            case ResourceType.Clothing: return 4;
            case ResourceType.Herbs: return 2;
            case ResourceType.Ale: return 2;
            case ResourceType.Gold: return 1;
            default: return 1;
        }
    }

    public static Color Color(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Wood: return new Color(0.55f, 0.36f, 0.2f);
            case ResourceType.Stone: return new Color(0.65f, 0.65f, 0.68f);
            case ResourceType.Food: return new Color(0.45f, 0.75f, 0.3f);
            case ResourceType.Gold: return new Color(1f, 0.85f, 0.1f);
            case ResourceType.Iron: return new Color(0.4f, 0.42f, 0.48f);
            case ResourceType.Salt: return new Color(0.95f, 0.95f, 0.95f);
            case ResourceType.Herbs: return new Color(0.3f, 0.6f, 0.35f);
            case ResourceType.Wheat: return new Color(0.9f, 0.8f, 0.4f);
            case ResourceType.Flour: return new Color(0.97f, 0.95f, 0.85f);
            case ResourceType.Bread: return new Color(0.8f, 0.55f, 0.3f);
            case ResourceType.Meat: return new Color(0.75f, 0.25f, 0.25f);
            case ResourceType.SaltedMeat: return new Color(0.6f, 0.3f, 0.25f);
            case ResourceType.Barley: return new Color(0.8f, 0.7f, 0.35f);
            case ResourceType.Ale: return new Color(0.75f, 0.5f, 0.15f);
            case ResourceType.Gems: return new Color(0.4f, 0.8f, 0.95f);
            default: return UnityEngine.Color.white;
        }
    }
}
