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
        d.deathAge = Random.Range(55, 81); // agreed: kings die at a hidden age between 55 and 80
        // Agreed design: queens (and the king) have their own ruler stats.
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
        // Hidden lifespan. Early on people don't live long; healers add years later.
        d.deathAge = Random.Range(45, 76);
        return d;
    }

    // A baby: skills, attributes, traits and looks come from the parents.
    public static VillagerData CreateChild(VillagerData father, VillagerData mother)
    {
        var d = NewBase(Random.value < 0.5f);
        d.surname = father.surname;   // surnames pass down the male line
        d.age = 0;
        d.fatherId = father.id;
        d.motherId = mother.id;
        d.origin = "";

        for (int i = 0; i < d.skills.Length; i++)
        {
            int avg = Mathf.RoundToInt((father.skills[i].potential + mother.skills[i].potential) / 2f);
            int potential = Mathf.Clamp(avg + Random.Range(-2, 3), 1, 10);
            d.skills[i] = new SkillValue { level = 1f, potential = potential };
        }
        for (int i = 0; i < d.attributes.Length; i++)
        {
            int avg = Mathf.RoundToInt((father.attributes[i] + mother.attributes[i]) / 2f);
            d.attributes[i] = Mathf.Clamp(avg + Random.Range(-1, 2), 1, 10);
        }
        // Each trait: half the time from a parent, otherwise new.
        var fresh = PickTraits();
        for (int i = 0; i < 3; i++)
        {
            if (Random.value < 0.5f)
            {
                var parent = Random.value < 0.5f ? father : mother;
                string t = parent.traits[Random.Range(0, parent.traits.Length)];
                if (System.Array.IndexOf(d.traits, t) < 0 && !HasOpposite(d.traits, t)) { d.traits[i] = t; continue; }
            }
            d.traits[i] = fresh[i];
        }
        d.loyalty = Mathf.Clamp(Mathf.RoundToInt((father.loyalty + mother.loyalty) / 2f) + Random.Range(-1, 2), 1, 10);
        d.fertility = Mathf.Clamp(Mathf.RoundToInt((father.fertility + mother.fertility) / 2f) + Random.Range(-2, 3), 1, 10);

        // Royal children: ruler stats from king + queen.
        if (father.ruler != null && mother.ruler != null)
        {
            d.ruler = new RulerStats
            {
                leadership = MixStat(father.ruler.leadership, mother.ruler.leadership),
                diplomacy = MixStat(father.ruler.diplomacy, mother.ruler.diplomacy),
                stewardship = MixStat(father.ruler.stewardship, mother.ruler.stewardship),
                martial = MixStat(father.ruler.martial, mother.ruler.martial),
                intrigue = MixStat(father.ruler.intrigue, mother.ruler.intrigue),
                health = MixStat(father.ruler.health, mother.ruler.health),
            };
        }
        return d;
    }

    static int MixStat(int a, int b) => Mathf.Clamp(Mathf.RoundToInt((a + b) / 2f) + Random.Range(-2, 3), 1, 10);

    static bool HasOpposite(string[] traits, string t)
    {
        for (int p = 0; p < TraitPairs.GetLength(0); p++)
        {
            string other = TraitPairs[p, 0] == t ? TraitPairs[p, 1] : TraitPairs[p, 1] == t ? TraitPairs[p, 0] : null;
            if (other != null && System.Array.IndexOf(traits, other) >= 0) return true;
        }
        return false;
    }

    // Ruler stats for someone who becomes a ruler without having any (from their attributes).
    public static RulerStats StatsFromAttributes(VillagerData d)
    {
        int cha = d.GetAttribute(AttributeType.Charisma), intel = d.GetAttribute(AttributeType.Intelligence);
        int str = d.GetAttribute(AttributeType.Strength), com = d.GetAttribute(AttributeType.Composure);
        return new RulerStats
        {
            leadership = Mathf.Clamp((cha + com) / 2, 1, 10),
            diplomacy = Mathf.Clamp((cha + intel) / 2, 1, 10),
            stewardship = Mathf.Clamp(intel, 1, 10),
            martial = Mathf.Clamp((str + com) / 2, 1, 10),
            intrigue = Mathf.Clamp((intel + com) / 2, 1, 10),
            health = Mathf.Clamp(str, 1, 10),
        };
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
