// HallOfRecords.cs
// ------------------------------------------------------------
// The Hall of Records (lives in the royal seat, open from the start).
//
// It keeps:
//   - a LIFE RECORD for everyone who ever lived in your kingdom
//     (full detail for notable people, a short entry for commoners)
//   - a REIGN RECORD for every king: battles, treaties, unions, gold and
//     food gathered... which decides his epithet ("the Conqueror")
//   - the CHRONICLE: a dated list of the big moments
//   - FAMILY NAMES: how many people carry each surname
//
// Other systems just call  HallOfRecords.Instance.AddChronicle("...")
// or bump the current reign's counters.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class LifeRecord
{
    public int villagerId;
    public string firstName;
    public string surname;
    public string title;          // King, Queen, Lord... or empty
    public bool isMale;
    public string origin;         // kingdom they came from, empty = born here
    public int bornYear;
    public int diedYear = -1;
    public string causeOfDeath = "";
    public string lastJob = "";
    public string bestSkill = "";
    public string[] traits;
    public int fatherId, motherId;
    public List<string> events = new List<string>();

    public bool IsAlive => diedYear < 0;
    public bool IsNotable => !string.IsNullOrEmpty(title) || events.Count > 0;
    public string FullName => (string.IsNullOrEmpty(title) ? "" : title + " ") + firstName + " " + surname;
    public int AgeAt(int year) => year - bornYear;
}

[System.Serializable]
public class ReignRecord
{
    public string kingName;
    public int startYear;
    public int endYear = -1;

    public int soldiersDrafted, battlesWon, battlesLost;
    public int kingdomsUnited, kingdomsConquered, vassalsMade;
    public int treatiesSigned, marriagesArranged, giftsGiven;
    public int buildingsCompleted, peopleLost, riots, disasters;
    public float foodAtStart, goldAtStart, foodGathered, goldGathered;

    // ---- Epithets (rules-based, no AI) ----
    // Each epithet gets a score from the reign record and the highest wins.
    // Two strong epithets together unlock a rarer, higher title.
    public string Epithet(out string runnerUp)
    {
        var scores = new Dictionary<string, float>
        {
            { "the Conqueror", kingdomsConquered * 30f + vassalsMade * 20f },
            { "the Peacemaker", kingdomsUnited * 30f + treatiesSigned * 8f + marriagesArranged * 10f },
            { "the Warlike", (battlesWon + battlesLost) * 9f },
            { "the Generous", giftsGiven * 6f },
            { "the Builder", buildingsCompleted * 3f },
            { "the Bountiful", foodGathered / 60f },
            { "the Rich", goldGathered / 40f },
            { "the Unlucky", battlesLost * 12f + peopleLost * 2f + disasters * 6f },
            { "the Cruel", riots * 15f },
        };

        string best = "the Unremarkable", second = "";
        float bestScore = 10f, secondScore = 10f; // must beat 10 to earn a title at all
        foreach (var kv in scores)
        {
            if (kv.Value > bestScore)
            {
                second = best == "the Unremarkable" ? "" : best; secondScore = bestScore;
                best = kv.Key; bestScore = kv.Value;
            }
            else if (kv.Value > secondScore) { second = kv.Key; secondScore = kv.Value; }
        }

        // Rare combination titles
        if (scores["the Conqueror"] >= 30f && scores["the Peacemaker"] >= 30f) { runnerUp = best; return "the Unifier"; }
        if (scores["the Builder"] >= 30f && scores["the Bountiful"] >= 30f) { runnerUp = best; return "the Golden"; }

        runnerUp = second;
        return best;
    }
}

public class HallOfRecords : MonoBehaviour
{
    public static HallOfRecords Instance { get; private set; }

    public readonly List<LifeRecord> People = new List<LifeRecord>();
    public readonly List<ReignRecord> Reigns = new List<ReignRecord>();
    public readonly List<string> Chronicle = new List<string>();   // newest first

    readonly Dictionary<int, LifeRecord> byId = new Dictionary<int, LifeRecord>();

    public ReignRecord CurrentReign => Reigns.Count > 0 ? Reigns[Reigns.Count - 1] : null;

    void Awake()
    {
        Instance = this;
        GameEvents.VillagerSpawned += OnSpawned;
        GameEvents.VillagerDied += OnDied;
        GameEvents.BuildingCompleted += OnBuildingCompleted;
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.RulerChanged += OnRulerChanged;
    }

    void OnDestroy()
    {
        GameEvents.VillagerSpawned -= OnSpawned;
        GameEvents.VillagerDied -= OnDied;
        GameEvents.BuildingCompleted -= OnBuildingCompleted;
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.RulerChanged -= OnRulerChanged;
    }

    // A new ruler: close the old reign and open a new one.
    void OnRulerChanged(Villager ruler)
    {
        if (CurrentReign != null && CurrentReign.endYear < 0) CurrentReign.endYear = Year;
        var d = ruler.Data;
        Reigns.Add(new ReignRecord
        {
            kingName = d.royalTitle + " " + d.firstName + " " + d.surname,
            startYear = Year,
            foodAtStart = ResourceBank.Instance.TotalGathered(ResourceType.Food),
            goldAtStart = ResourceBank.Instance.TotalGathered(ResourceType.Gold),
        });
        AddChronicle(d.royalTitle + " " + d.firstName + " " + d.surname + " was crowned.");
        AddLifeEvent(ruler, "was crowned " + (d.isMale ? "King" : "Queen") + ".");
    }

    // ---------- Saving ----------
    public void Restore(List<LifeRecord> people, List<ReignRecord> reigns, List<string> chronicle)
    {
        People.Clear(); Reigns.Clear(); Chronicle.Clear(); byId.Clear();
        if (people != null) foreach (var r in people) { if (r.events == null) r.events = new List<string>(); People.Add(r); byId[r.villagerId] = r; }
        if (reigns != null) Reigns.AddRange(reigns);
        if (chronicle != null) Chronicle.AddRange(chronicle);
    }

    public bool Loading;   // while loading, spawned villagers keep their old records

    int Year => GameClock.Instance != null ? GameClock.Instance.Year : 1;
    string Date => GameClock.Instance != null ? GameClock.Instance.DateText : "Year 1";

    public void AddChronicle(string text)
    {
        Chronicle.Insert(0, Date + ":  " + text);
    }

    public LifeRecord GetRecord(Villager v) => v != null && byId.TryGetValue(v.Data.id, out var r) ? r : null;
    public LifeRecord GetRecordById(int id) => id != 0 && byId.TryGetValue(id, out var r) ? r : null;

    // Adds a line to someone's life story (makes them "notable").
    public void AddLifeEvent(Villager v, string text)
    {
        var r = GetRecord(v);
        if (r != null) r.events.Add("Year " + Year + ": " + text);
    }

    // ---------- Listening to the game ----------

    void OnSpawned(Villager v)
    {
        if (Loading) return;
        VillagerData d = v.Data;
        var r = new LifeRecord
        {
            villagerId = d.id,
            firstName = d.firstName,
            surname = d.surname,
            title = d.royalTitle,
            isMale = d.isMale,
            origin = d.origin,
            bornYear = Year - d.age,
            traits = (string[])d.traits.Clone(),
            fatherId = d.fatherId,
            motherId = d.motherId,
        };
        People.Add(r);
        byId[d.id] = r;

        // The first king starts the first reign.
        if (d.ruler != null && d.royalTitle == "King")
        {
            Reigns.Add(new ReignRecord
            {
                kingName = "King " + d.firstName + " " + d.surname,
                startYear = Year,
                foodAtStart = ResourceBank.Instance.TotalGathered(ResourceType.Food),
                goldAtStart = ResourceBank.Instance.TotalGathered(ResourceType.Gold),
            });
            AddChronicle("King " + d.firstName + " and the " + d.surname + " family founded the kingdom.");
        }
        else if (!string.IsNullOrEmpty(d.origin) && Year > 1)
        {
            r.events.Add("Year " + Year + ": came from " + d.origin + ".");
        }
    }

    void OnDied(Villager v, string cause)
    {
        var r = GetRecord(v);
        if (r == null) return;
        r.diedYear = Year;
        r.causeOfDeath = cause;
        r.lastJob = v.JobName;
        r.bestSkill = BestSkillName(v.Data);
        if (CurrentReign != null) CurrentReign.peopleLost++;
        if (v.Data.IsRoyal) AddChronicle(v.Data.DisplayName + " " + v.Data.surname + " died (" + cause + ").");
    }

    void OnBuildingCompleted(Building b)
    {
        if (CurrentReign != null && !b.Def.isRoyalSeat) CurrentReign.buildingsCompleted++;
    }

    void OnSeasonChanged(Season s, int year)
    {
        // Keep the reign's gathered totals up to date.
        var reign = CurrentReign;
        if (reign == null) return;
        reign.foodGathered = ResourceBank.Instance.TotalGathered(ResourceType.Food) - reign.foodAtStart;
        reign.goldGathered = ResourceBank.Instance.TotalGathered(ResourceType.Gold) - reign.goldAtStart;

        // Keep living people's last job fresh for their story.
        foreach (var v in VillagerManager.Instance.All)
        {
            var r = GetRecord(v);
            if (r != null) { r.lastJob = v.JobName; r.bestSkill = BestSkillName(v.Data); }
        }
    }

    // ---------- Helpers for the Records tab ----------

    public static string BestSkillName(VillagerData d)
    {
        Skill best = Skill.Farming;
        float bestLevel = -1f;
        foreach (Skill s in System.Enum.GetValues(typeof(Skill)))
        {
            float l = d.GetSkill(s).level;
            if (l > bestLevel) { bestLevel = l; best = s; }
        }
        return best.ToString();
    }

    // A short generated life story.
    public string LifeStory(LifeRecord r)
    {
        string he = r.isMale ? "He" : "She";
        string his = r.isMale ? "his" : "her";
        var sb = new System.Text.StringBuilder();
        sb.Append(r.FullName).Append(" was born around year ").Append(r.bornYear);
        if (!string.IsNullOrEmpty(r.origin)) sb.Append(" in ").Append(r.origin);
        sb.Append(". ");
        if (r.traits != null && r.traits.Length > 0)
            sb.Append(he).Append(" was known as ").Append(string.Join(", ", r.traits).ToLower()).Append(". ");
        if (!string.IsNullOrEmpty(r.lastJob))
            sb.Append(r.IsAlive ? he + " works as: " : he + " last worked as: ").Append(r.lastJob).Append(". ");
        if (!string.IsNullOrEmpty(r.bestSkill))
            sb.Append(his.Substring(0, 1).ToUpper() + his.Substring(1)).Append(" best skill was ").Append(r.bestSkill).Append(". ");
        if (!r.IsAlive)
            sb.Append(he).Append(" died in year ").Append(r.diedYear).Append(" at about ").Append(r.AgeAt(r.diedYear))
              .Append(", of ").Append(r.causeOfDeath).Append(".");
        return sb.ToString();
    }

    // Surname -> (alive, dead). Shows which family lines are growing or dying out.
    public SortedDictionary<string, Vector2Int> SurnameCounts()
    {
        var result = new SortedDictionary<string, Vector2Int>();
        foreach (var r in People)
        {
            result.TryGetValue(r.surname, out Vector2Int c);
            if (r.IsAlive) c.x++; else c.y++;
            result[r.surname] = c;
        }
        return result;
    }
}
