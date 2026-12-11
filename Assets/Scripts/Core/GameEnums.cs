// GameEnums.cs
// ------------------------------------------------------------
// Lists of named choices used all over the game. Keeping them in one place
// makes it easy to add a new resource, skill or building later:
// add a name here, then give it data in GameSettings.cs.
//
// IMPORTANT: only ever ADD new names at the END of a list. Unity saves these
// as numbers, so reordering them would mix up saved settings.
// ------------------------------------------------------------

public enum ResourceType
{
    Wood,       // building, and firewood in winter
    Stone,
    Food,       // vegetables and berries (eaten)
    Gold,       // made by the royal seat and trade, used for diplomacy (never for construction)
    Iron,
    Salt,       // preserves meat, slows spoilage
    Herbs,      // healing, fights plague
    Horses,     // faster walking, cavalry, market wagons
    Spices,     // luxury: happiness and diplomatic gifts (bought at the market)
    Silk,       // luxury: happiness and diplomatic gifts (bought at the market)
    Gems,       // rare, found while mining
    Tools,      // make every worker faster
    Weapons,    // make soldiers stronger
    Clothing,   // keeps people warm in winter
    Wheat,      // -> Mill -> Flour -> Bakery -> Bread
    Flour,
    Bread,      // eaten (worth 1.5 food)
    Meat,       // eaten, spoils fast unless salted
    SaltedMeat, // eaten, never spoils
    Barley,     // -> Brewery -> Ale
    Ale,        // drunk in taverns: happiness
}

// Treaties with another kingdom (diplomacy-first design: treaties come before merging).
public enum TreatyStatus
{
    None,
    TradePact,
    Alliance,
}

// What happened to a rival kingdom.
public enum KingdomFate
{
    Independent,
    Vassal,      // beaten in war, pays you tribute, may rebel
    United,      // joined you peacefully
    Conquered,   // taken by war, its people joined you
    Collapsed,   // fell apart on its own, its land is free
}

public enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

// The 12 villager skills agreed in the design.
public enum Skill
{
    Farming,
    Gathering,
    Building,
    Crafting,
    Cooking,
    Healing,
    Combat,
    Trade,
    Learning,
    Intrigue,
    AnimalHandling,
    Leadership,
}

// The 4 visible villager attributes (each 1-10).
public enum AttributeType
{
    Charisma,
    Intelligence,
    Strength,
    Composure,
}

public enum BuildingType
{
    ChieftainsHut,   // royal seat: Chieftain's Hut > Longhouse > Great Hall > Keep > Castle
    House,
    Farm,
    Woodcutter,
    Quarry,
    HuntingLodge,
    GatherersHut,
    Granary,
    Storehouse,
    Mine,
    Smithy,
    Armory,
    Weaver,
    SaltWorks,
    Herbalist,
    HealersHouse,
    Mill,
    Bakery,
    Smokehouse,
    Brewery,
    Tavern,
    Temple,
    Market,
    Stable,
    Barracks,
    SpyHouse,
    School,
    Watchtower,
    Well,
    Road,
}

// Tabs in the Build menu.
public enum BuildCategory
{
    Homes,
    Food,
    Materials,
    Crafts,
    People,
    Military,
}

// Things placed on the map by nature (used by Woodcutter / Quarry).
public enum NatureKind
{
    None,
    Tree,
    Rock,
}

public enum GameSpeed
{
    Paused = 0,
    Normal = 1,
    Fast = 2,
    VeryFast = 4,
}
