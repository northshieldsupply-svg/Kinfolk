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
    Wood,
    Stone,
    Food,
    Gold,   // made by the royal seat and trade, used for diplomacy (never for construction)
    // Later: Iron, Salt, Herbs, Horses, Spices, Silk, Gems ...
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
    ChieftainsHut,   // royal seat (later: Longhouse > ... > Castle). Also storage for now.
    House,
    Farm,
    Woodcutter,
    Quarry,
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
