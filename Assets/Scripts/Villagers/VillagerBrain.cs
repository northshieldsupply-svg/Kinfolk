// VillagerBrain.cs
// ------------------------------------------------------------
// Decides what a villager does, one step at a time (a "state machine").
//
//  No job:   wander around near home, resting now and then.
//  Has job:  walk to work -> work -> carry the result to storage -> repeat.
//
// Work speed = job skill level + job attribute + nearby trees/rocks.
// Every finished cycle also trains the job skill (up to the villager's potential).
// ------------------------------------------------------------
using UnityEngine;

public class VillagerBrain : MonoBehaviour
{
    public enum State
    {
        Resting,          // standing still for a moment
        Wandering,        // strolling around (no job)
        GoingToWork,
        Working,
        WaitingAtWork,    // at work but can't produce (winter, unfinished building...)
        CarryingToStorage,
        Scouting,         // walking out into the unknown
        ScoutReturning,
    }

    [Header("Read-only, for watching in the Inspector")]
    public State state = State.Resting;
    public bool IsScouting => state == State.Scouting || state == State.ScoutReturning;
    public float workProgress;           // seconds of work done this cycle
    public float carrying;               // how much they're carrying
    public ResourceType carryingType;

    Villager villager;
    float restTimer;
    string waitReason = "";

    void Awake()
    {
        villager = GetComponent<Villager>();
        restTimer = Random.Range(0.5f, 3f);
    }

    Vector3 scoutTarget;

    // Send this villager to explore a far point, then come home.
    public void Scout(Vector3 target)
    {
        scoutTarget = target;
        villager.Mover.MoveTo(target);
        state = State.Scouting;
    }

    // Called when the villager is given a new job or loses one.
    public void OnJobChanged()
    {
        if (state == State.Scouting || state == State.ScoutReturning) return; // finish the trip first
        workProgress = 0f;
        // Keep anything they were carrying: they'll still deliver it.
        if (carrying > 0f) GoToStorage();
        else if (villager.Workplace != null) GoToWork();
        else Rest();
    }

    void Update()
    {
        switch (state)
        {
            case State.Resting:
                restTimer -= Time.deltaTime;
                if (restTimer <= 0f) DecideNext();
                break;

            case State.Wandering:
                if (villager.Mover.HasArrived) Rest();
                break;

            case State.GoingToWork:
                if (villager.Workplace == null) { Rest(); break; }
                if (villager.Mover.HasArrived) state = State.Working;
                break;

            case State.Working:
            case State.WaitingAtWork:
                DoWork();
                break;

            case State.CarryingToStorage:
                if (villager.Mover.HasArrived) DeliverOrWait();
                break;

            case State.Scouting:
                if (villager.Mover.HasArrived)
                {
                    var seat = BuildingManager.Instance.RoyalSeat;
                    villager.Mover.MoveTo(seat != null ? seat.DoorPosition : Vector3.zero);
                    state = State.ScoutReturning;
                    villager.Data.AddSkillXp(Skill.Gathering, 0.3f);
                }
                break;

            case State.ScoutReturning:
                if (villager.Mover.HasArrived)
                {
                    GameEvents.RaiseNotify(villager.Data.FullName + " is back from scouting.", GameEvents.News, transform.position);
                    state = State.Resting;
                    restTimer = 1f;
                }
                break;
        }
    }

    void DecideNext()
    {
        if (carrying > 0f) GoToStorage();
        else if (villager.Workplace != null) GoToWork();
        else Wander();
    }

    void Rest()
    {
        state = State.Resting;
        restTimer = Random.Range(1f, 4f);
        villager.Mover.Stop();
    }

    void Wander()
    {
        // Wander around home, or the royal seat if homeless.
        Vector3 centre = transform.position;
        if (villager.Home != null) centre = villager.Home.DoorPosition;
        else if (BuildingManager.Instance.RoyalSeat != null) centre = BuildingManager.Instance.RoyalSeat.DoorPosition;

        Vector2 offset = Random.insideUnitCircle * 5f;
        float edge = GridMap.Instance.HalfSize - 1f;
        Vector3 target = centre + new Vector3(offset.x, 0f, offset.y);
        target.x = Mathf.Clamp(target.x, -edge, edge);
        target.z = Mathf.Clamp(target.z, -edge, edge);

        villager.Mover.MoveTo(target);
        state = State.Wandering;
    }

    void GoToWork()
    {
        villager.Mover.MoveTo(villager.Workplace.GetWorkSpot());
        state = State.GoingToWork;
    }

    void DoWork()
    {
        Building work = villager.Workplace;
        if (work == null) { Rest(); return; }

        if (!work.CanProduce(out waitReason))
        {
            state = State.WaitingAtWork;
            return;
        }
        state = State.Working;

        workProgress += Time.deltaTime * WorkSpeed(work);
        if (workProgress >= work.Def.workSeconds)
        {
            workProgress = 0f;
            villager.Data.AddSkillXp(work.Def.jobSkill, Game.Settings.skillXpPerCycle);

            // Healers, taverns, temples, schools and spy houses do their job
            // just by being staffed (see their systems) and carry nothing.
            if (work.IsService) return;

            if (!work.ConsumeInputs()) { state = State.WaitingAtWork; return; }
            carrying = work.Def.amountPerCycle * TechManager.OutputMultiplier(work);
            carryingType = work.Produces;

            // Miners sometimes find gems.
            if (work.Def.type == BuildingType.Mine && Random.value < 0.05f)
            {
                ResourceBank.Instance.Add(ResourceType.Gems, 1f);
                GameEvents.RaiseNotify(villager.Data.FullName + " found a gemstone in the mine!", GameEvents.News, transform.position);
            }
            GoToStorage();
        }
    }

    // 1.0 = normal speed. Skill level and the job's attribute make it faster;
    // too few trees/rocks nearby make it slower.
    public float WorkSpeed(Building work)
    {
        VillagerData d = villager.Data;
        float skill = d.GetSkill(work.Def.jobSkill).level;
        float attr = d.GetAttribute(work.Def.jobAttribute);
        float speed = 1f + (skill - 1f) * Game.Settings.workSpeedPerSkillLevel + (attr - 5f) * 0.02f;
        return Mathf.Max(0.2f, speed) * work.NatureEfficiency * work.LevelSpeed
               * HappinessManager.WorkMultiplier(d) * TechManager.WorkSpeedMultiplier()
               * (work.Def.type == BuildingType.GatherersHut && GameClock.Instance.IsWinter ? 0.4f : 1f);
    }

    void GoToStorage()
    {
        villager.ShowCarrying(true, carryingType);
        Building storage = BuildingManager.Instance.FindNearestStorage(transform.position, carryingType);
        if (storage != null) villager.Mover.MoveTo(storage.DoorPosition + RandomNudge());
        else villager.Mover.Stop(); // nowhere to take it: wait here
        state = State.CarryingToStorage;
    }

    void DeliverOrWait()
    {
        Building storage = BuildingManager.Instance.FindNearestStorage(transform.position, carryingType);
        if (storage == null) { waitReason = "No storage building!"; return; }

        // Make sure we're actually at a storage (it may have been the wrong one).
        if ((storage.DoorPosition - transform.position).magnitude > 2f)
        {
            villager.Mover.MoveTo(storage.DoorPosition + RandomNudge());
            return;
        }

        ResourceBank.Instance.Add(carryingType, carrying);
        carrying = 0f;
        villager.ShowCarrying(false, carryingType);

        if (villager.Workplace != null) GoToWork();
        else Rest();
    }

    Vector3 RandomNudge() => new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.4f, 0.4f));

    // Short description for the villager info panel.
    public string StatusText
    {
        get
        {
            switch (state)
            {
                case State.GoingToWork: return "Walking to work";
                case State.Working: return "Working (" + Mathf.FloorToInt(100f * workProgress / Mathf.Max(1f, villager.Workplace != null ? villager.Workplace.Def.workSeconds : 1f)) + "%)";
                case State.WaitingAtWork: return "Waiting: " + waitReason;
                case State.CarryingToStorage: return "Carrying " + carrying.ToString("0.#") + " " + ResourceInfo.Name(carryingType) + " to storage";
                case State.Scouting: return "Scouting the unknown";
                case State.ScoutReturning: return "Coming home from scouting";
                case State.Wandering: return "Strolling";
                default: return "Resting";
            }
        }
    }
}
