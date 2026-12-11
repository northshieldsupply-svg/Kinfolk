// PoliticsManager.cs
// ------------------------------------------------------------
// THE COUNCIL (agreed design): no council at the Chieftain's Hut; the
// Longhouse (royal seat level 2) has 3 seats, then 4, 5, 6.
//   * Elections every 5 years (or when seats are empty).
//   * Villagers volunteer (ambitious, charismatic people); if a seat has
//     only one candidate you must nominate a challenger.
//   * Win chance comes from charisma and intelligence, then a weighted
//     random roll. You can sway it with a FEAST (food) or a BRIBE (gold),
//     but bribes can cause a SCANDAL (unhappiness).
//   * Councillors add to the ruler's diplomacy ("a kingdom is many people").
//
// COUPS: councillors and royals each have a hidden COUP METER. Low
// happiness, low loyalty, ambition, deceit and being passed over for the
// throne raise it. At 100 they strike. A SPY HOUSE (and the ruler's
// Intrigue) can uncover plotters before that. You can then arrest them
// or buy them off.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class PoliticsManager : MonoBehaviour
{
    public static PoliticsManager Instance { get; private set; }

    public int nextElectionYear = 0;
    public bool ElectionOpen { get; private set; }
    public readonly List<Candidate> Candidates = new List<Candidate>();

    public const int FeastFood = 40, BribeGold = 30, AppeaseGold = 40;

    public class Candidate
    {
        public Villager person;
        public float boost;        // from feasts and bribes
        public bool nominated;     // put forward by the player
    }

    static readonly int[] SeatsByLevel = { 0, 3, 4, 5, 6 };

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.YearChanged += OnYearChanged;
        GameEvents.BuildingUpgraded += OnUpgraded;
        GameEvents.VillagerDied += OnVillagerDied;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.YearChanged -= OnYearChanged;
        GameEvents.BuildingUpgraded -= OnUpgraded;
        GameEvents.VillagerDied -= OnVillagerDied;
    }

    // ---------- Council ----------

    public int Seats
    {
        get
        {
            var seat = BuildingManager.Instance.RoyalSeat;
            int lvl = seat != null ? seat.Level : 1;
            return SeatsByLevel[Mathf.Clamp(lvl - 1, 0, SeatsByLevel.Length - 1)];
        }
    }

    public List<Villager> Councillors()
    {
        var list = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All) if (v.Data.isCouncillor) list.Add(v);
        return list;
    }

    // Diplomacy the council adds to the ruler (0..3).
    public int CouncilDiplomacy()
    {
        float sum = 0f;
        foreach (var c in Councillors())
            sum += (c.Data.GetAttribute(AttributeType.Charisma) + c.Data.GetAttribute(AttributeType.Intelligence)) / 10f;
        return Mathf.Clamp(Mathf.FloorToInt(sum / 1.5f), 0, 3);
    }

    // The ruler's diplomacy including council and bonuses (used by diplomacy).
    public static int EffectiveDiplomacy()
    {
        var king = VillagerManager.Instance != null ? VillagerManager.Instance.King : null;
        int baseValue = king != null && king.Data.ruler != null ? king.Data.ruler.diplomacy : 3;
        int council = Instance != null ? Instance.CouncilDiplomacy() : 0;
        return baseValue + council + TechManager.DiplomacyBonus;
    }

    void OnUpgraded(Building b)
    {
        if (b.Def.isRoyalSeat && Seats > 0 && Councillors().Count < Seats && !ElectionOpen)
        {
            GameEvents.RaiseBigEvent("The " + b.DisplayName + " has room for a council of " + Seats + ". Hold an election in the Kingdom tab!");
            OpenElection();
        }
    }

    void OnYearChanged(int year)
    {
        if (Seats > 0 && year >= nextElectionYear && !ElectionOpen)
        {
            GameEvents.RaiseBigEvent("It's election time for the council. Open the Kingdom tab to see the candidates.");
            OpenElection();
        }
    }

    public void OpenElection()
    {
        if (Seats <= 0) return;
        ElectionOpen = true;
        Candidates.Clear();

        // Volunteers: ambitious or charismatic adults.
        var pool = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All)
        {
            if (!v.IsAdultCommoner || v.IsAway || v.Data.age < 18) continue;
            var d = v.Data;
            float drive = d.GetAttribute(AttributeType.Charisma) + (System.Array.IndexOf(d.traits, "Ambitious") >= 0 ? 4 : 0) + Random.Range(0f, 4f);
            if (drive >= 9f || d.isCouncillor) pool.Add(v);
        }
        pool.Sort((a, b) => Appeal(b).CompareTo(Appeal(a)));
        int want = Seats * 2;
        for (int i = 0; i < pool.Count && i < want; i++) Candidates.Add(new Candidate { person = pool[i] });
    }

    // How appealing a candidate is to voters.
    public static float Appeal(Villager v)
    {
        var d = v.Data;
        return d.GetAttribute(AttributeType.Charisma) * 2f + d.GetAttribute(AttributeType.Intelligence) + d.GetSkill(Skill.Leadership).level * 0.5f + d.happiness / 20f;
    }

    public float WinChance(Candidate c)
    {
        float total = 0f;
        foreach (var x in Candidates) total += Appeal(x.person) * (1f + x.boost);
        return total <= 0f ? 0f : Mathf.Clamp01(Appeal(c.person) * (1f + c.boost) / total * Seats);
    }

    public bool NeedsChallenger => ElectionOpen && Candidates.Count <= Seats;

    public void Nominate(Villager v)
    {
        if (!ElectionOpen || v == null) return;
        foreach (var c in Candidates) if (c.person == v) return;
        Candidates.Add(new Candidate { person = v, nominated = true });
    }

    public void Feast(Candidate c)
    {
        if (ResourceBank.Instance.FoodTotal() < FeastFood) { GameEvents.RaiseNotify("A campaign feast needs " + FeastFood + " food.", GameEvents.Attention); return; }
        ResourceBank.Instance.TakeFood(FeastFood, out _);
        c.boost += 0.3f;
        GameEvents.RaiseNotify("You held a feast for " + c.person.Data.FullName + "'s campaign.", GameEvents.News);
    }

    public void Bribe(Candidate c)
    {
        if (ResourceBank.Instance.Get(ResourceType.Gold) < BribeGold) { GameEvents.RaiseNotify("A bribe needs " + BribeGold + " gold.", GameEvents.Attention); return; }
        ResourceBank.Instance.Take(ResourceType.Gold, BribeGold);
        c.boost += 0.5f;
        if (Random.value < 0.25f)
        {
            HappinessManager.Instance.AddModifier("bribery scandal", -10f, 4);
            GameEvents.RaiseBigEvent("SCANDAL! Your bribe for " + c.person.Data.FullName + " was discovered. The people are angry.");
            if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("A bribery scandal shook the council elections.");
        }
        else GameEvents.RaiseNotify("Gold changed hands quietly for " + c.person.Data.FullName + ".", GameEvents.News);
    }

    // Count the votes: fill the seats with a weighted random draw.
    public void HoldElection()
    {
        if (!ElectionOpen) return;
        if (NeedsChallenger) { GameEvents.RaiseNotify("Not enough candidates. Nominate a challenger first.", GameEvents.Attention); return; }

        foreach (var v in Councillors()) v.Data.isCouncillor = false;
        var remaining = new List<Candidate>(Candidates);
        var winners = new List<string>();
        for (int seat = 0; seat < Seats && remaining.Count > 0; seat++)
        {
            float total = 0f;
            foreach (var c in remaining) total += Appeal(c.person) * (1f + c.boost);
            float roll = Random.value * total;
            Candidate pick = remaining[remaining.Count - 1];
            foreach (var c in remaining) { roll -= Appeal(c.person) * (1f + c.boost); if (roll <= 0f) { pick = c; break; } }
            remaining.Remove(pick);
            if (pick.person == null || !pick.person.IsAlive) continue;
            pick.person.Unassign();
            pick.person.Data.isCouncillor = true;
            winners.Add(pick.person.Data.FullName);
            if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddLifeEvent(pick.person, "was elected to the council.");
        }
        ElectionOpen = false;
        Candidates.Clear();
        nextElectionYear = GameClock.Instance.Year + 5;
        ReignStats.Current.elections++;
        string list = string.Join(", ", winners);
        GameEvents.RaiseNotify("The council is elected: " + list + ".", GameEvents.News);
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("Council elected: " + list + ".");
    }

    public void DismissCouncillor(Villager v)
    {
        if (v == null) return;
        v.Data.isCouncillor = false;
        v.Data.coupMeter = Mathf.Min(100f, v.Data.coupMeter + 25f);
        v.Data.loyalty = Mathf.Max(1, v.Data.loyalty - 2);
        GameEvents.RaiseNotify(v.Data.FullName + " was dismissed from the council, and won't forget it.", GameEvents.Attention);
    }

    // ---------- Coups ----------

    // People who could plot: councillors and adult royals (not the ruler).
    public List<Villager> PossiblePlotters()
    {
        var list = new List<Villager>();
        var king = VillagerManager.Instance.King;
        foreach (var v in VillagerManager.Instance.All)
        {
            if (v == king || v.Data.age < 16) continue;
            if (v.Data.isCouncillor || v.Data.IsRoyal) list.Add(v);
        }
        return list;
    }

    public List<Villager> KnownPlotters()
    {
        var list = new List<Villager>();
        foreach (var v in PossiblePlotters()) if (v.Data.plotDiscovered) list.Add(v);
        return list;
    }

    void OnSeasonChanged(Season s, int year)
    {
        var king = VillagerManager.Instance.King;
        if (king == null) return;
        int kingIntrigue = king.Data.ruler != null ? king.Data.ruler.intrigue : 3;

        // Spymasters at the Spy House hunt for plots.
        float detect = kingIntrigue * 0.02f;
        foreach (var b in BuildingManager.Instance.All)
        {
            if (b.Def.type != BuildingType.SpyHouse || !b.IsComplete) continue;
            foreach (var w in b.Workers)
            {
                detect += (0.05f + w.Data.GetSkill(Skill.Intrigue).level * 0.03f) * b.LevelSpeed;
                w.Data.AddSkillXp(Skill.Intrigue, 0.2f);
            }
        }

        foreach (var v in PossiblePlotters())
        {
            var d = v.Data;
            float rise = 0f;
            if (d.happiness < 40f) rise += (40f - d.happiness) * 0.15f;
            rise += (5 - d.loyalty) * 0.8f;
            if (System.Array.IndexOf(d.traits, "Ambitious") >= 0) rise += 2f;
            if (System.Array.IndexOf(d.traits, "Deceitful") >= 0) rise += 2f;
            if (System.Array.IndexOf(d.traits, "Honest") >= 0) rise -= 2f;
            if (System.Array.IndexOf(d.traits, "Content") >= 0) rise -= 1.5f;
            if (d.wasPassedOver) rise += 5f;
            if (d.happiness > 70f) rise -= 3f;
            d.coupMeter = Mathf.Clamp(d.coupMeter + rise, 0f, 100f);

            if (!d.plotDiscovered && d.coupMeter >= 40f && Random.value < detect)
            {
                d.plotDiscovered = true;
                ReignStats.Current.plotsFound++;
                PopupUI.Show("A plot is uncovered!",
                    "Your spies report that " + d.DisplayName + " " + d.surname + " is plotting against the crown " +
                    "(plot about " + Mathf.RoundToInt(d.coupMeter / 10f) * 10 + "% ready).\n\nArrest them now, pay them off, or keep watching (the Kingdom tab shows known plotters).",
                    new PopupUI.Choice("Arrest them", () => Arrest(v)),
                    new PopupUI.Choice("Pay them off (" + AppeaseGold + " gold)", () => Appease(v)),
                    new PopupUI.Choice("Keep watching", null));
            }

            if (d.coupMeter >= 100f) { Coup(v); break; }
        }
    }

    public void Arrest(Villager v)
    {
        if (v == null || !v.IsAlive) return;
        v.Data.isCouncillor = false;
        // Arresting a royal upsets people more.
        HappinessManager.Instance.AddModifier("arrests at court", v.Data.IsRoyal ? -8f : -4f, 3);
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle(v.Data.DisplayName + " " + v.Data.surname + " was arrested for treason.");
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddLifeEvent(v, "was arrested for plotting a coup.");
        VillagerManager.Instance.Kill(v, "executed for treason");
    }

    public void Appease(Villager v)
    {
        if (v == null || !v.IsAlive) return;
        if (ResourceBank.Instance.Get(ResourceType.Gold) < AppeaseGold) { GameEvents.RaiseNotify("Not enough gold (need " + AppeaseGold + ").", GameEvents.Attention); return; }
        ResourceBank.Instance.Take(ResourceType.Gold, AppeaseGold);
        v.Data.coupMeter = Mathf.Max(0f, v.Data.coupMeter - 45f);
        v.Data.loyalty = Mathf.Min(10, v.Data.loyalty + 2);
        GameEvents.RaiseNotify(v.Data.DisplayName + " accepted your gold, and grumbles less... for now.", GameEvents.News);
    }

    void Coup(Villager plotter)
    {
        var king = VillagerManager.Instance.King;
        var pd = plotter.Data;
        int kingIntrigue = king.Data.ruler != null ? king.Data.ruler.intrigue : 3;
        float soldiers = MilitaryManager.Instance.Soldiers().Count;
        float chance = 0.45f + pd.GetSkill(Skill.Intrigue).level * 0.04f - kingIntrigue * 0.04f - soldiers * 0.01f;
        chance = Mathf.Clamp(chance, 0.1f, 0.8f);
        ReignStats.Current.coups++;

        if (Random.value > chance)
        {
            pd.coupMeter = 0f;
            GameEvents.RaiseBigEvent("A COUP by " + pd.DisplayName + " failed! The traitor was caught.");
            if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle(pd.DisplayName + " " + pd.surname + " tried to seize the throne and failed.");
            VillagerManager.Instance.Kill(plotter, "executed for treason");
            return;
        }

        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("COUP! " + pd.DisplayName + " " + pd.surname + " overthrew " + king.Data.DisplayName + ".");
        HappinessManager.Instance.AddModifier("bloody coup", -12f, 6);

        if (pd.IsRoyal)
        {
            // A royal usurper: your bloodline continues through them.
            var eldest = plotter;
            GameEvents.RaiseBigEvent("COUP! " + pd.DisplayName + " has seized the throne and killed " + king.Data.DisplayName + "!");
            var deadData = king.Data;
            VillagerManager.Instance.SetRuler(null); // so succession doesn't run for this death
            VillagerManager.Instance.Kill(king, "murdered in a coup");
            SuccessionManager.Instance.Crown(plotter, eldest, deadData);
        }
        else
        {
            // A commoner can't hold the throne: the ruler dies, the plotter is killed in the chaos, and the heir is chosen.
            GameEvents.RaiseBigEvent("COUP! " + pd.FullName + " murdered " + king.Data.DisplayName + ", but was cut down by the guards.");
            VillagerManager.Instance.Kill(plotter, "killed during the coup");
            VillagerManager.Instance.Kill(king, "murdered in a coup");
        }
    }

    void OnVillagerDied(Villager v, string cause)
    {
        Candidates.RemoveAll(c => c.person == v);
    }

    // ---------- Saving ----------
    public void Restore(int nextElection) => nextElectionYear = nextElection;
}
