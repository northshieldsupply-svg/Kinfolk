// VillagerData.cs
// ------------------------------------------------------------
// Everything we know ABOUT a villager: name, age, skills, attributes,
// traits, health. Plain data, no movement or visuals.
//
// Keeping this separate from the walking capsule means later we can store
// thousands of villagers as data only (people inside buildings, distant
// kingdoms, the Hall of Records) and only give a body to the ones on screen.
// ------------------------------------------------------------
using UnityEngine;

[System.Serializable]
public class SkillValue
{
    [Tooltip("Current level, 1-10. Grows by doing the job.")]
    public float level = 1f;
    [Tooltip("The highest this villager can ever reach (visible to the player).")]
    public int potential = 5;

    public int LevelInt => Mathf.FloorToInt(level);
}

[System.Serializable]
public class VillagerData
{
    public static int NextId = 1;

    public int id;
    public string firstName = "Villager";
    public string surname = "";
    public bool isMale = true;
    public int age = 20;

    [Tooltip("King, Queen, or empty for commoners.")]
    public string royalTitle = "";
    public bool IsRoyal => !string.IsNullOrEmpty(royalTitle);

    [Header("Health 0-100. At 0 the villager dies.")]
    public float health = 100f;
    public int hungrySeasons = 0;

    [Header("Skills and attributes")]
    public SkillValue[] skills;  // one per Skill (index with (int)Skill.Farming etc.)
    public int[] attributes;     // one per Attribute, each 1-10

    [Header("Hidden-ish values")]
    [Tooltip("1-10. Shown to the player as a range that narrows the longer you know them.")]
    public int loyalty = 5;
    [Tooltip("Mostly hidden. Used later for families.")]
    public int fertility = 5;
    public int yearsKnown = 0;

    public string[] traits = new string[3];

    [Tooltip("The kingdom this person came from. Empty = born in your kingdom.")]
    public string origin = "";

    // Only filled in for the king (and later heirs). The six agreed ruler stats.
    public RulerStats ruler;

    // ---------- Helpers ----------

    public string FullName => string.IsNullOrEmpty(surname) ? firstName : firstName + " " + surname;
    public string DisplayName => IsRoyal ? royalTitle + " " + firstName : FullName;

    public SkillValue GetSkill(Skill s) => skills[(int)s];
    public int GetAttribute(AttributeType a) => attributes[(int)a];

    // Gain experience in a skill, never going above the potential.
    public void AddSkillXp(Skill s, float xp)
    {
        SkillValue v = skills[(int)s];
        v.level = Mathf.Min(v.level + xp, v.potential);
    }

    // How good a fit this villager is for a job (higher = better).
    // Mostly current skill, a bit of potential (room to grow) and the job's attribute.
    public float JobFit(BuildingDef def)
    {
        SkillValue s = GetSkill(def.jobSkill);
        return s.level * 2f + s.potential * 0.5f + GetAttribute(def.jobAttribute) * 0.5f;
    }

    // Loyalty is shown as a range, e.g. "3 - 9", that narrows each year you know them.
    public string LoyaltyRangeText
    {
        get
        {
            int spread = Mathf.Max(0, 4 - yearsKnown);
            int lo = Mathf.Clamp(loyalty - spread, 1, 10);
            int hi = Mathf.Clamp(loyalty + spread, 1, 10);
            return lo == hi ? lo.ToString() : lo + " - " + hi;
        }
    }
}

// The six ruler stats agreed in the design (1-10 each).
[System.Serializable]
public class RulerStats
{
    public int leadership = 6;
    public int diplomacy = 6;
    public int stewardship = 6;
    public int martial = 6;
    public int intrigue = 6;
    public int health = 6;
}
