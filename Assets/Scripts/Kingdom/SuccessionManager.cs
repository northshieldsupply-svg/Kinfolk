// SuccessionManager.cs
// ------------------------------------------------------------
// When the ruler dies, the castle bell tolls, the game pauses, and you
// choose the heir (agreed design):
//   * the king's children first (eldest first), then other royals
//   * picking the ELDEST gives a small stat boost
//   * skipping the eldest causes unrest, and the passed-over child
//     becomes resentful (their coup meter jumps!)
//   * if nobody of royal blood is left, the bloodline ends: game over
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class SuccessionManager : MonoBehaviour
{
    public static SuccessionManager Instance { get; private set; }

    public bool Pending { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.VillagerDied += OnVillagerDied;
    }

    void OnDestroy() => GameEvents.VillagerDied -= OnVillagerDied;

    void OnVillagerDied(Villager v, string cause)
    {
        if (v != VillagerManager.Instance.King) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsOver) return;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayBell();
        StartSuccession(v, cause);
    }

    public static List<Villager> Candidates(VillagerData dead)
    {
        var vm = VillagerManager.Instance;
        var list = new List<Villager>();
        foreach (int id in dead.childrenIds)
        {
            var c = vm.FindById(id);
            if (c != null && c.IsAlive) list.Add(c);
        }
        list.Sort((a, b) => b.Data.age.CompareTo(a.Data.age)); // eldest first

        if (list.Count == 0)
        {
            // Other royals: siblings and their children, the widowed queen, nobles at court.
            foreach (var v in vm.All)
                if (v.Data.IsRoyal && v.IsAlive && v.Data.age >= 10) list.Add(v);
            // Same family name first, then oldest.
            list.Sort((a, b) => Score(b, dead).CompareTo(Score(a, dead)));
        }
        return list;
    }

    static int Score(Villager v, VillagerData dead) => (v.Data.surname == dead.surname ? 1000 : 0) + v.Data.age;

    void StartSuccession(Villager dead, string cause)
    {
        var d = dead.Data;
        var candidates = Candidates(d);
        if (candidates.Count == 0)
        {
            GameOverManager.Instance.GameOver("The bloodline has ended",
                d.DisplayName + " died (" + cause + ") with no one of royal blood left to take the throne.");
            return;
        }

        Pending = true;
        var choices = new List<PopupUI.Choice>();
        for (int i = 0; i < candidates.Count && i < 6; i++)
        {
            var c = candidates[i];
            bool eldest = i == 0;
            string stats = c.Data.ruler != null
                ? "  L" + c.Data.ruler.leadership + " D" + c.Data.ruler.diplomacy + " S" + c.Data.ruler.stewardship + " M" + c.Data.ruler.martial + " I" + c.Data.ruler.intrigue
                : "";
            string label = c.Data.firstName + ", " + c.Data.age + (eldest ? " (eldest)" : "") + stats;
            Villager heir = c;
            Villager first = candidates[0];
            choices.Add(new PopupUI.Choice(label, () => Crown(heir, first, d)));
        }

        string body = "The castle bell tolls. " + d.DisplayName + " " + d.surname + " has died (" + cause + ") at age " + d.age + ".\n\n" +
                      "Choose who takes the throne. The eldest gets a small boost to every ruler stat. " +
                      "Choosing a younger heir angers the people, and the eldest may plot against the new ruler.\n\n" +
                      "Stats: L = Leadership, D = Diplomacy, S = Stewardship, M = Martial, I = Intrigue.";
        PopupUI.Show("The " + (d.isMale ? "King" : "Queen") + " is dead", body, choices.ToArray());
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle(d.DisplayName + " " + d.surname + " died (" + cause + ").");
    }

    public void Crown(Villager heir, Villager eldest, VillagerData dead)
    {
        Pending = false;
        if (heir == null || !heir.IsAlive) { heir = eldest != null && eldest.IsAlive ? eldest : null; }
        if (heir == null)
        {
            GameOverManager.Instance.GameOver("The bloodline has ended", "The chosen heir did not survive to be crowned.");
            return;
        }

        var hd = heir.Data;
        heir.Unassign();
        heir.SetSoldier(false);
        hd.isCouncillor = false;
        if (hd.ruler == null) hd.ruler = VillagerGenerator.StatsFromAttributes(hd);

        if (heir == eldest)
        {
            var r = hd.ruler;
            r.leadership = Mathf.Min(10, r.leadership + 1); r.diplomacy = Mathf.Min(10, r.diplomacy + 1);
            r.stewardship = Mathf.Min(10, r.stewardship + 1); r.martial = Mathf.Min(10, r.martial + 1);
            r.intrigue = Mathf.Min(10, r.intrigue + 1);
        }
        else if (eldest != null && eldest.IsAlive)
        {
            eldest.Data.wasPassedOver = true;
            eldest.Data.coupMeter = Mathf.Min(100f, eldest.Data.coupMeter + 45f);
            HappinessManager.Instance.AddModifier("disputed succession", -15f, 8);
            GameEvents.RaiseNotify(eldest.Data.DisplayName + " was passed over and is furious. Watch for plots!", GameEvents.Attention);
        }

        // The old ruler's widow(er) becomes Queen Mother / Prince.
        var widow = VillagerManager.Instance.FindById(dead.spouseId);
        if (widow != null && widow != heir) widow.Data.royalTitle = widow.Data.isMale ? "Prince" : "Queen Mother";

        hd.royalTitle = hd.isMale ? "King" : "Queen";
        hd.wasPassedOver = false;
        hd.coupMeter = 0f;
        hd.loyalty = 10;
        if (hd.deathAge < hd.age + 1) hd.deathAge = hd.age + Random.Range(5, 20);

        var spouse = VillagerManager.Instance.FindById(hd.spouseId);
        if (spouse != null) spouse.Data.royalTitle = spouse.Data.isMale ? "Prince Consort" : "Queen";

        if (heir.Home != BuildingManager.Instance.RoyalSeat) { heir.SetHome(null); VillagerManager.Instance.AssignHomes(); }

        VillagerManager.Instance.SetRuler(heir);
        GameEvents.RaiseNotify("Long live " + hd.DisplayName + " " + hd.surname + "!", GameEvents.News, heir.transform.position);
        if (hd.age < 16) GameEvents.RaiseNotify("The new ruler is only " + hd.age + ". The court will help until they come of age.", GameEvents.News);
    }
}
