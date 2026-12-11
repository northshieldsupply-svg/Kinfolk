// WorkforceOptimizer.cs
// ------------------------------------------------------------
// The "Optimize Workforce" button (People tab).
//
// Takes every working villager off their job, then hands out the jobs
// again, one round at a time: in each round every building that still
// has a free place gets the best-fitting person left. Farms go first
// in each round, so food is never left without hands.
// Soldiers, spies, children and royals are left alone.
// ------------------------------------------------------------
using System.Collections.Generic;

public static class WorkforceOptimizer
{
    public static int Optimize()
    {
        // 1. Everyone who can work, and every building that needs workers.
        var people = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All)
            if (v.CanWork) people.Add(v);

        var buildings = new List<Building>();
        foreach (var b in BuildingManager.Instance.All)
            if (b.IsComplete && b.CanHaveWorkers) buildings.Add(b);

        // Farms first, then everything else.
        buildings.Sort((a, b) => Priority(a).CompareTo(Priority(b)));

        // Remember the old jobs, so people who keep their job don't restart their walk.
        var oldJob = new Dictionary<Villager, Building>();
        foreach (var v in people) oldJob[v] = v.Workplace;

        var newJob = new Dictionary<Villager, Building>();
        var slotsLeft = new Dictionary<Building, int>();
        foreach (var b in buildings) slotsLeft[b] = b.Def.maxWorkers;

        // 2. Hand out jobs round by round.
        var free = new List<Villager>(people);
        bool anyAssigned = true;
        while (anyAssigned && free.Count > 0)
        {
            anyAssigned = false;
            foreach (var b in buildings)
            {
                if (slotsLeft[b] <= 0 || free.Count == 0) continue;
                Villager best = null;
                float bestFit = float.MinValue;
                foreach (var v in free)
                {
                    float fit = v.Data.JobFit(b.Def);
                    if (oldJob[v] == b) fit += 0.5f; // small bonus for staying put
                    if (fit > bestFit) { bestFit = fit; best = v; }
                }
                newJob[best] = b;
                free.Remove(best);
                slotsLeft[b]--;
                anyAssigned = true;
            }
        }

        // 3. Apply the changes.
        int changed = 0;
        foreach (var v in people)
        {
            newJob.TryGetValue(v, out Building target);
            if (target == oldJob[v]) continue;
            changed++;
            v.Unassign(); // free the old place first, so full buildings can be reshuffled
        }
        foreach (var kv in newJob)
            if (kv.Key.Workplace != kv.Value) kv.Key.AssignTo(kv.Value);

        GameEvents.RaiseNotify(changed == 0 ? "Your workforce is already well organised."
                                            : "Workforce optimised: " + changed + " people changed jobs.", GameEvents.News);
        return changed;
    }

    static int Priority(Building b)
    {
        return b.Def.produces == ResourceType.Food ? 0 : 1;
    }
}
