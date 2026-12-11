// VillagerGenerator.cs
// ------------------------------------------------------------
// Makes up new random villagers: names, skills, attributes and traits.
// Later, children will instead inherit from their parents here.
// ------------------------------------------------------------
using System;
using UnityEngine;
using Random = UnityEngine.Random;

public static class VillagerGenerator
{
    static readonly string[] MaleNames =
        { "Bjorn", "Dag", "Finn", "Hakon", "Leif", "Nils", "Per", "Ulf", "Arne", "Torvald", "Sven", "Erik", "Gunnar", "Ivar", "Rolf", "Halvard" };
    static readonly string[] FemaleNames =
        { "Astrid", "Cora", "Eira", "Greta", "Ingrid", "Kari", "Maren", "Oda", "Sigrid", "Tova", "Liv", "Helga", "Runa", "Solveig", "Ylva", "Frida" };
    static readonly string[] Surnames =
        { "Ashford", "Stonebrook", "Hallström", "Ravenholt", "Ironside", "Fjell", "Brandt", "Lindqvist", "Oakhart", "Moss" };

    // Traits come in opposite pairs; a villager never gets both of a pair.
    static readonly string[,] TraitPairs =
    {
        { "Hardworking", "Lazy" },
        { "Brave", "Cautious" },
        { "Generous", "Greedy" },
        { "Pious", "Cynical" },
        { "Cheerful", "Gloomy" },
        { "Ambitious", "Content" },
        { "Honest", "Deceitful" },
        { "Patient", "Hot-tempered" },
    };

    // A normal adult villager for the start of the game.
    public static VillagerData CreateCommoner(string familySurname = null)
    {
        var d = NewBase(Random.value < 0.5f);
        d.surname = familySurname ?? Surnames[Random.Range(0, Surnames.Length)];
        d.age = Random.Range(16, 46);

        for (int i = 0; i < d.skills.Length; i++)
        {
            int potential = Random.Range(2, 11);                        // 2..10
            float level = Mathf.Min(potential, Random.Range(1, 5));     // 1..4, never above potential
            d.skills[i] = new SkillValue { level = level, potential = potential };
        }
        for (int i = 0; i < d.attributes.Length; i++)
            d.attributes[i] = Random.Range(2, 9);                        // 2..8

        d.loyalty = Random.Range(3, 10);
        return d;
    }

    // The first king and queen have higher, balanced stats.
    public static VillagerData CreateRoyal(bool isMale, string dynastySurname)
    {
        var d = NewBase(isMale);
        d.surname = dynastySurname;
        d.age = Random.Range(24, 32);
        d.royalTitle = isMale ? "King" : "Queen";

        for (int i = 0; i < d.skills.Length; i++)
        {
            int potential = Random.Range(6, 11);
            d.skills[i] = new SkillValue { level = Mathf.Min(potential, Random.Range(3, 6)), potential = potential };
        }
        for (int i = 0; i < d.attributes.Length; i++)
            d.attributes[i] = Random.Range(6, 9);

        d.loyalty = 10;
        d.yearsKnown = 99; // you know your own family
        if (isMale)
        {
            d.ruler = new RulerStats
            {
                leadership = Random.Range(6, 8), diplomacy = Random.Range(6, 8), stewardship = Random.Range(6, 8),
                martial = Random.Range(6, 8), intrigue = Random.Range(6, 8), health = Random.Range(6, 8),
            };
        }
        return d;
    }

    public static string RandomSurname() => Surnames[Random.Range(0, Surnames.Length)];

    public static string RandomFirstName(bool isMale) =>
        isMale ? MaleNames[Random.Range(0, MaleNames.Length)] : FemaleNames[Random.Range(0, FemaleNames.Length)];

    // Someone from another kingdom who joins yours (marriage, union or conquest).
    // They keep their own family name, so the Hall of Records can show the lines merging.
    public static VillagerData CreateNewcomer(string surname, bool conquered)
    {
        var d = CreateCommoner(surname);
        d.loyalty = conquered ? Random.Range(1, 5) : Random.Range(3, 8);
        d.yearsKnown = 0;
        return d;
    }

    // A noble from another kingdom's royal house, arriving through a royal marriage.
    public static VillagerData CreateForeignNoble(string surname, string kingdomName)
    {
        var d = CreateRoyal(Random.value < 0.5f, surname);
        d.royalTitle = d.isMale ? "Lord" : "Lady";
        d.ruler = null;
        d.loyalty = Random.Range(4, 9);
        d.yearsKnown = 0;
        d.origin = kingdomName;
        return d;
    }

    static VillagerData NewBase(bool isMale)
    {
        var d = new VillagerData
        {
            id = VillagerData.NextId++,
            isMale = isMale,
            firstName = isMale ? MaleNames[Random.Range(0, MaleNames.Length)] : FemaleNames[Random.Range(0, FemaleNames.Length)],
            skills = new SkillValue[Enum.GetValues(typeof(Skill)).Length],
            attributes = new int[Enum.GetValues(typeof(AttributeType)).Length],
            fertility = Random.Range(1, 11),
            health = 100f,
        };
        d.traits = PickTraits();
        return d;
    }

    public static string[] PickTraits()
    {
        int pairCount = TraitPairs.GetLength(0);
        // Pick 3 different pairs, then one side of each.
        int a = Random.Range(0, pairCount);
        int b, c;
        do { b = Random.Range(0, pairCount); } while (b == a);
        do { c = Random.Range(0, pairCount); } while (c == a || c == b);
        return new[]
        {
            TraitPairs[a, Random.Range(0, 2)],
            TraitPairs[b, Random.Range(0, 2)],
            TraitPairs[c, Random.Range(0, 2)],
        };
    }
}
