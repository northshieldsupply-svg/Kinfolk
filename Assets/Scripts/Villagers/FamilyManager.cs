// FamilyManager.cs
// ------------------------------------------------------------
// Generations of villagers:
//   * MARRIAGE: single adults (16+) pair up over time. Wives keep their
//     birth name; children take the father's surname (male line).
//   * BIRTHS: married couples have babies (fertility of both matters, and
//     a crowded home makes it less likely). Babies inherit skills
//     potential, attributes, traits and loyalty from their parents.
//   * GROWING UP: children can work from 14. Schools raise their potential.
//   * OLD AGE: everyone has a hidden death age. Healers add a few years.
//
// Royal babies are Princes and Princesses with ruler stats from the king
// and queen. A commoner who marries a royal joins the royal family.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class FamilyManager : MonoBehaviour
{
    public static FamilyManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.YearChanged += OnYearChanged;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.YearChanged -= OnYearChanged;
    }

    VillagerManager VM => VillagerManager.Instance;

    // Extra years of life from healers (staffed Healer's House levels, max +12).
    public static int HealerYears()
    {
        if (BuildingManager.Instance == null) return 0;
        return Mathf.Min(12, BuildingManager.Instance.StaffedLevelSum(BuildingType.HealersHouse) * 3) + TechManager.LifespanBonus;
    }

    // ---------- Marriage ----------

    // Pairs up single adults. "chance" = chance per possible couple (1 = everyone who can).
    public void MatchCouples(float chance)
    {
        var singleMen = new List<Villager>();
        var singleWomen = new List<Villager>();
        foreach (var v in VM.All)
        {
            var d = v.Data;
            if (d.IsMarried || d.age < 16 || v.IsAway) continue;
            if (v == VM.King) continue; // the ruler's marriage is handled below
            (d.isMale ? singleMen : singleWomen).Add(v);
        }

        // The ruler, if single, marries first (royal match preferred).
        var ruler = VM.King;
        if (ruler != null && !ruler.Data.IsMarried && ruler.Data.age >= 16)
        {
            var pool = ruler.Data.isMale ? singleWomen : singleMen;
            Villager best = null;
            float bestScore = float.MinValue;
            foreach (var c in pool)
            {
                if (AreClose(ruler.Data, c.Data)) continue;
                float score = (c.Data.IsRoyal ? 20f : 0f) + c.Data.GetAttribute(AttributeType.Charisma) + c.Data.GetAttribute(AttributeType.Intelligence) - Mathf.Abs(c.Data.age - ruler.Data.age) * 0.5f;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            if (best != null && Random.value < Mathf.Max(chance, 0.5f))
            {
                Marry(ruler, best);
                pool.Remove(best);
            }
        }

        foreach (var man in singleMen.ToArray())
        {
            if (Random.value > chance) continue;
            Villager match = null;
            foreach (var woman in singleWomen)
            {
                if (AreClose(man.Data, woman.Data)) continue;
                if (Mathf.Abs(man.Data.age - woman.Data.age) > 12) continue;
                match = woman;
                break;
            }
            if (match == null) continue;
            singleWomen.Remove(match);
            Marry(man, match);
        }
    }

    // Siblings, parents and children don't marry.
    static bool AreClose(VillagerData a, VillagerData b)
    {
        if (a.id == b.fatherId || a.id == b.motherId || b.id == a.fatherId || b.id == a.motherId) return true;
        if (a.fatherId != 0 && a.fatherId == b.fatherId) return true;
        if (a.motherId != 0 && a.motherId == b.motherId) return true;
        return false;
    }

    public void Marry(Villager a, Villager b)
    {
        a.Data.spouseId = b.Data.id;
        b.Data.spouseId = a.Data.id;

        // Marrying into the royal family makes you royal.
        if (a.Data.IsRoyal != b.Data.IsRoyal)
        {
            Villager commoner = a.Data.IsRoyal ? b : a;
            Villager royal = a.Data.IsRoyal ? a : b;
            commoner.Unassign();
            commoner.SetSoldier(false);
            commoner.Data.isCouncillor = false;
            if (royal == VM.King) commoner.Data.royalTitle = commoner.Data.isMale ? "Prince Consort" : "Queen";
            else commoner.Data.royalTitle = commoner.Data.isMale ? "Prince" : "Princess";
            if (commoner.Data.ruler == null) commoner.Data.ruler = VillagerGenerator.StatsFromAttributes(commoner.Data);
            commoner.SetHome(null);
            VM.AssignHomes();
        }
        else if (b == VM.King || a == VM.King)
        {
            Villager spouse = a == VM.King ? b : a;
            spouse.Data.royalTitle = spouse.Data.isMale ? "Prince Consort" : "Queen";
        }

        // Couples move in together if there's room.
        if (!a.Data.IsRoyal && a.Home != null && b.Home != a.Home && a.Home.HasRoom) b.SetHome(a.Home);

        bool royalWedding = a.Data.IsRoyal || b.Data.IsRoyal;
        string text = a.Data.DisplayName + " married " + b.Data.DisplayName + ".";
        GameEvents.RaiseNotify(text, royalWedding ? GameEvents.Attention : GameEvents.News, a.transform.position);
        if (HallOfRecords.Instance != null)
        {
            HallOfRecords.Instance.AddLifeEvent(a, "married " + b.Data.FullName + ".");
            HallOfRecords.Instance.AddLifeEvent(b, "married " + a.Data.FullName + ".");
            if (royalWedding) HallOfRecords.Instance.AddChronicle("Royal wedding: " + text);
        }
    }

    // ---------- Births ----------

    void TryBirths()
    {
        foreach (var mother in VM.All.ToArray())
        {
            var d = mother.Data;
            if (d.isMale || !d.IsMarried || d.age < 16 || d.age > 42 || mother.IsAway) continue;
            var father = VM.FindById(d.spouseId);
            if (father == null || father.IsAway) continue;

            float chance = (d.fertility + father.Data.fertility) / 20f * 0.22f;
            if (d.childrenIds.Count >= 5) chance *= 0.3f;
            if (mother.Home != null && !d.IsRoyal && mother.Home.Residents.Count >= mother.Home.Housing) chance *= 0.4f;
            if (HappinessManager.Instance != null && d.happiness < 30f) chance *= 0.5f;
            if (Random.value > chance) continue;

            var child = VillagerGenerator.CreateChild(father.Data, d);
            if (d.IsRoyal && father.Data.IsRoyal) child.royalTitle = child.isMale ? "Prince" : "Princess";
            child.deathAge = Random.Range(45, 76);
            if (child.IsRoyal) child.deathAge = Random.Range(55, 81);
            child.loyalty = Mathf.Max(child.loyalty, child.IsRoyal ? 7 : 1);
            child.yearsKnown = child.IsRoyal ? 99 : 0;

            Villager baby = VM.Spawn(child, mother.transform.position + new Vector3(0.5f, 0f, 0f));
            d.childrenIds.Add(baby.Data.id);
            father.Data.childrenIds.Add(baby.Data.id);
            if (mother.Home != null) baby.SetHome(mother.Home); else VM.AssignHomes();

            string who = child.IsRoyal ? "A royal " + (child.isMale ? "son" : "daughter") : "A baby " + (child.isMale ? "boy" : "girl");
            GameEvents.RaiseNotify(who + ", " + child.firstName + ", was born to " + father.Data.firstName + " and " + d.firstName + ".",
                                   child.IsRoyal ? GameEvents.Attention : GameEvents.News, mother.transform.position);
            if (child.IsRoyal && HallOfRecords.Instance != null)
                HallOfRecords.Instance.AddChronicle(child.royalTitle + " " + child.firstName + " was born.");
            ReignStats.Current.births++;
            GameEvents.RaiseVillagerBorn(baby);
        }
    }

    // ---------- Events ----------

    void OnSeasonChanged(Season s, int year)
    {
        MatchCouples(0.2f);
        if (s != Season.Winter) TryBirths();
    }

    void OnYearChanged(int year)
    {
        int bonus = HealerYears();
        int schoolLevels = BuildingManager.Instance.StaffedLevelSum(BuildingType.School);
        var dying = new List<Villager>();

        foreach (var v in VM.All)
        {
            var d = v.Data;

            // Coming of age
            if (d.age == 14 && !d.IsRoyal)
                GameEvents.RaiseNotify(d.FullName + " has come of age and can work now.", GameEvents.News, v.transform.position);

            // School: children's potential grows (each staffed school level gives a chance).
            if (d.age >= 5 && d.age < 16 && schoolLevels > 0)
            {
                for (int i = 0; i < schoolLevels; i++)
                {
                    if (Random.value > 0.35f) continue;
                    var sk = d.skills[Random.Range(0, d.skills.Length)];
                    sk.potential = Mathf.Min(10, sk.potential + 1);
                }
            }

            // Kids slowly pick up skills just by growing up.
            if (d.age >= 8 && d.age < 14)
                d.AddSkillXp((Skill)Random.Range(0, d.skills.Length), 0.3f);

            if (d.age >= d.deathAge + bonus) dying.Add(v);
        }

        foreach (var v in dying) VM.Kill(v, "old age");
    }
}
