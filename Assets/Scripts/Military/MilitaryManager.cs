// MilitaryManager.cs
// ------------------------------------------------------------
// Your army and your spies.
//
// ARMY: soldiers are drafted from your villagers (they stop working).
//   Strength comes from their Combat skill, Strength and Composure, the
//   best Leadership among them (the commander) and the king's Martial.
//   Soldiers train Combat every season.
//
// BATTLES: auto-resolved from strength, but shown live with a tug-of-war
//   MOMENTUM bar (see BattleUI). The game pauses while a battle plays.
//   If you have no soldiers when attacked, your villagers fight as a
//   weak militia.
//
// SPIES: send a villager to live in another kingdom. The longer they stay
//   and the better their Intrigue, the more accurate their reports
//   (enemy soldiers, ruler traits, the hidden collusion meter).
//   They can get caught.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class SpyMission
{
    public Villager spy;
    public RivalKingdom target;
    public int seasons;

    // 0..1: how much to trust this spy's reports.
    public float Confidence
    {
        get
        {
            float intrigue = spy != null ? spy.Data.GetSkill(Skill.Intrigue).level : 1f;
            return Mathf.Clamp01(0.15f + seasons * 0.12f + intrigue * 0.04f);
        }
    }
}

public class Battle
{
    public RivalKingdom enemy;
    public bool weAttack;
    public bool militia;              // defending with ordinary villagers
    public List<Villager> fighters = new List<Villager>();
    public float ourStrength, theirStrength;
    public int ourStart, theirStart;
    public float momentum = 0.5f;     // 0 = they win, 1 = we win
    public float timer;
    public bool finished;
    public bool weWon;
    public bool enemyBroken;          // their army is gone: annex or make vassal
    public bool choiceMade;
    public string result = "";
    public GameSpeed speedBefore;
}

public class MilitaryManager : MonoBehaviour
{
    public static MilitaryManager Instance { get; private set; }

    public readonly List<SpyMission> Spies = new List<SpyMission>();
    public Battle CurrentBattle { get; private set; }
    public bool BattleRunning => CurrentBattle != null;

    // Best collusion estimate from your spies.
    public float CollusionReading { get; private set; } = -1f;
    public float CollusionConfidence { get; private set; }

    public const int SpyCost = 10;
    const float BattleSeconds = 14f;   // real seconds a battle takes to play out

    float tickTimer;

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.VillagerDied += OnVillagerDied;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.VillagerDied -= OnVillagerDied;
    }

    static ReignRecord Reign => HallOfRecords.Instance != null ? HallOfRecords.Instance.CurrentReign : null;

    // ---------- Army ----------

    public List<Villager> Soldiers()
    {
        var list = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All) if (v.IsSoldier && !v.IsAway) list.Add(v);
        return list;
    }

    // How good one person is in a fight.
    public static float FighterPower(VillagerData d)
    {
        return 1f + d.GetSkill(Skill.Combat).level * 0.6f
                  + d.GetAttribute(AttributeType.Strength) * 0.25f
                  + d.GetAttribute(AttributeType.Composure) * 0.15f
                  + d.GetAttribute(AttributeType.Intelligence) * 0.1f;
    }

    // Used to sort draft candidates.
    public static float DraftFit(VillagerData d) => FighterPower(d) + d.GetSkill(Skill.Combat).potential * 0.2f;

    public Villager Commander()
    {
        Villager best = null;
        float bestLevel = -1f;
        foreach (var v in Soldiers())
        {
            float l = v.Data.GetSkill(Skill.Leadership).level;
            if (l > bestLevel) { bestLevel = l; best = v; }
        }
        return best;
    }

    float Multiplier()
    {
        var king = VillagerManager.Instance.King;
        int martial = king != null && king.Data.ruler != null ? king.Data.ruler.martial : 3;
        var commander = Commander();
        float lead = commander != null ? commander.Data.GetSkill(Skill.Leadership).level : 0f;
        return 1f + (martial - 5) * 0.05f + lead * 0.04f;
    }

    public float ArmyStrength()
    {
        float total = 0f;
        foreach (var v in Soldiers()) total += FighterPower(v.Data);
        return total * Multiplier();
    }

    // If there's no army, ordinary adults defend at 40% power.
    public float DefenseStrength()
    {
        float army = ArmyStrength();
        if (army > 0f) return army;
        float militia = 0f;
        foreach (var v in VillagerManager.Instance.All) if (v.IsAdultCommoner && !v.IsAway) militia += FighterPower(v.Data) * 0.4f;
        return militia;
    }

    public void Draft(Villager v)
    {
        if (v == null || !v.IsAdultCommoner || v.IsSoldier || v.IsAway) return;
        v.SetSoldier(true);
        if (Reign != null) Reign.soldiersDrafted++;
    }

    public void Release(Villager v)
    {
        if (v != null) v.SetSoldier(false);
    }

    // ---------- Spies ----------

    public SpyMission SpyIn(RivalKingdom k)
    {
        foreach (var s in Spies) if (s.target == k) return s;
        return null;
    }

    public void SendSpy(Villager v, RivalKingdom target)
    {
        if (v == null || !v.CanWork || target == null || SpyIn(target) != null) return;
        if (ResourceBank.Instance.Get(ResourceType.Gold) < SpyCost)
        {
            GameEvents.RaiseNotify("Not enough gold to send a spy (need " + SpyCost + ").", GameEvents.Attention);
            return;
        }
        ResourceBank.Instance.Take(ResourceType.Gold, SpyCost);
        v.SendAway("Spy in " + target.name);
        Spies.Add(new SpyMission { spy = v, target = target });
        if (SelectionManager.Instance.SelectedVillager == v) SelectionManager.Instance.ClearSelection();
        GameEvents.RaiseNotify(v.Data.FullName + " left in secret to spy on " + target.name + ".", GameEvents.News);
    }

    public void RecallSpy(SpyMission m)
    {
        Spies.Remove(m);
        if (m.spy == null || !m.spy.IsAlive) return;
        Vector3 at = BuildingManager.Instance.RoyalSeat != null ? BuildingManager.Instance.RoyalSeat.DoorPosition : Vector3.zero;
        m.spy.ReturnHome(at + new Vector3(Random.Range(-2f, 2f), 0f, -2f));
        if (HallOfRecords.Instance != null)
            HallOfRecords.Instance.AddLifeEvent(m.spy, "spied on " + m.target.name + " for " + m.seasons + " seasons.");
        GameEvents.RaiseNotify(m.spy.Data.FullName + " is back from " + m.target.name + ".", GameEvents.News);
    }

    void UpdateSpies()
    {
        float bestConfidence = 0f;
        float collusion = KingdomManager.Instance.collusion;

        foreach (var m in Spies.ToArray())
        {
            if (m.spy == null || !m.spy.IsAlive) { Spies.Remove(m); continue; }
            if (!m.target.IsIndependent && m.target.fate != KingdomFate.Vassal) { RecallSpy(m); continue; }

            m.seasons++;
            m.spy.Data.AddSkillXp(Skill.Intrigue, 0.3f);

            // Caught?
            float intrigue = m.spy.Data.GetSkill(Skill.Intrigue).level;
            float catchChance = Mathf.Max(0.01f, 0.09f - intrigue * 0.007f);
            if (Random.value < catchChance)
            {
                Spies.Remove(m);
                m.target.ChangeOpinion(-25f);
                if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddLifeEvent(m.spy, "was caught spying in " + m.target.name + ".");
                GameEvents.RaiseNotify("Your spy in " + m.target.name + " was caught and executed! They are furious.", GameEvents.Urgent);
                VillagerManager.Instance.Kill(m.spy, "executed as a spy");
                continue;
            }

            float conf = m.Confidence;
            // Soldier estimate: the less confident, the more it can be off.
            float error = Random.Range(-1f, 1f) * (1f - conf) * 0.6f;
            m.target.estimatedSoldiers = Mathf.Max(0, Mathf.RoundToInt(m.target.soldiers * (1f + error)));
            m.target.intelConfidence = conf;

            if (Random.value < conf * 0.6f)
            {
                string t = m.target.RevealTrait();
                if (t != null) GameEvents.RaiseNotify("Spy report: King " + m.target.rulerName + " of " + m.target.name + " is " + t + ".", GameEvents.News);
            }

            if (conf > bestConfidence)
            {
                bestConfidence = conf;
                CollusionReading = Mathf.Clamp(collusion + Random.Range(-30f, 30f) * (1f - conf), 0f, 100f);
                CollusionConfidence = conf;
            }
        }

        if (Spies.Count == 0) { CollusionReading = -1f; CollusionConfidence = 0f; }
    }

    // ---------- Battles ----------

    public void StartBattle(RivalKingdom enemy, bool weAttack)
    {
        if (BattleRunning || enemy == null) return;

        var b = new Battle { enemy = enemy, weAttack = weAttack, speedBefore = GameClock.Instance.Speed };
        b.fighters = Soldiers();
        if (b.fighters.Count == 0)
        {
            if (weAttack)
            {
                GameEvents.RaiseNotify("You have no soldiers. Draft some in the Military tab first.", GameEvents.Attention);
                return;
            }
            b.militia = true;
            foreach (var v in VillagerManager.Instance.All) if (v.IsAdultCommoner && !v.IsAway) b.fighters.Add(v);
        }

        b.ourStrength = b.militia ? DefenseStrength() : ArmyStrength();
        // Defenders get a small home advantage.
        b.theirStrength = enemy.Strength * (weAttack ? 1.15f : 1f);
        b.ourStart = b.fighters.Count;
        b.theirStart = enemy.soldiers;

        CurrentBattle = b;
        GameClock.Instance.SetSpeed(GameSpeed.Paused); // auto-pause on big events
        GameEvents.RaiseNotify(weAttack ? "Your army marches on " + enemy.name + "!" : enemy.name + " is attacking your village!", GameEvents.Urgent);
    }

    // Our chance of winning (not shown to the player before the battle).
    public static float WinChance(float ours, float theirs) => ours / Mathf.Max(0.01f, ours + theirs);

    void Update()
    {
        var b = CurrentBattle;
        if (b == null || b.finished) return;

        // Runs on real time, because the game is paused during the battle.
        b.timer += Time.unscaledDeltaTime;
        tickTimer += Time.unscaledDeltaTime;
        if (tickTimer < 0.1f) return;
        tickTimer = 0f;

        float p = WinChance(b.ourStrength, b.theirStrength);
        float swing = Random.Range(0.005f, 0.03f);
        b.momentum += (Random.value < p ? swing : -swing) + (p - 0.5f) * 0.006f;
        b.momentum = Mathf.Clamp01(b.momentum);

        if (b.momentum <= 0f || b.momentum >= 1f || b.timer >= BattleSeconds)
            FinishBattle(b, b.momentum >= 0.5f);
    }

    // How many fighters each side has left, for the live display.
    public int OurRemaining(Battle b) => Mathf.RoundToInt(Mathf.Lerp(b.ourStart * 0.45f, b.ourStart, Mathf.Clamp01(b.momentum * 2f)));
    public int TheirRemaining(Battle b) => Mathf.RoundToInt(Mathf.Lerp(b.theirStart * 0.45f, b.theirStart, Mathf.Clamp01((1f - b.momentum) * 2f)));

    void FinishBattle(Battle b, bool weWon)
    {
        b.finished = true;
        b.weWon = weWon;
        RivalKingdom k = b.enemy;

        // Losses
        float ourLoss = weWon ? Random.Range(0.05f, 0.25f) : Random.Range(0.3f, 0.6f);
        float theirLoss = weWon ? Random.Range(0.4f, 0.8f) : Random.Range(0.05f, 0.25f);
        if (b.militia) ourLoss *= 0.5f; // militia scatter rather than fight to the death

        int ourDead = Mathf.Min(b.fighters.Count, Mathf.RoundToInt(b.fighters.Count * ourLoss));
        int theirDead = Mathf.Min(k.soldiers, Mathf.Max(weWon ? 1 : 0, Mathf.RoundToInt(k.soldiers * theirLoss)));

        // Pick who falls at random.
        var pool = new List<Villager>(b.fighters);
        for (int i = 0; i < ourDead && pool.Count > 0; i++)
        {
            int idx = Random.Range(0, pool.Count);
            Villager v = pool[idx];
            pool.RemoveAt(idx);
            if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddLifeEvent(v, "fell fighting " + k.name + ".");
            VillagerManager.Instance.Kill(v, "battle against " + k.name);
        }
        // Survivors get experience.
        foreach (var v in pool) if (v != null && v.IsAlive) v.Data.AddSkillXp(Skill.Combat, 0.5f);

        k.soldiers -= theirDead;
        k.population = Mathf.Max(0, k.population - theirDead);

        var reign = Reign;
        if (reign != null) { if (weWon) reign.battlesWon++; else reign.battlesLost++; }

        string where = b.weAttack ? "at " + k.name : "at your village";
        if (weWon)
        {
            b.result = "VICTORY " + where + "!\nYou lost " + ourDead + ", they lost " + theirDead + ".";
            if (b.weAttack && k.soldiers <= 0)
            {
                b.enemyBroken = true;
                b.result += "\nTheir army is destroyed. What will you do with " + k.name + "?";
            }
            else
            {
                int loot = Random.Range(10, 31);
                ResourceBank.Instance.Add(ResourceType.Gold, loot);
                b.result += "\nYou took " + loot + " gold.";
            }
        }
        else
        {
            b.result = "DEFEAT " + where + ".\nYou lost " + ourDead + ", they lost " + theirDead + ".";
            if (!b.weAttack)
            {
                // Raiders take a share of your stores.
                float food = ResourceBank.Instance.Take(ResourceType.Food, ResourceBank.Instance.Get(ResourceType.Food) * 0.25f);
                float gold = ResourceBank.Instance.Take(ResourceType.Gold, ResourceBank.Instance.Get(ResourceType.Gold) * 0.3f);
                float wood = ResourceBank.Instance.Take(ResourceType.Wood, ResourceBank.Instance.Get(ResourceType.Wood) * 0.2f);
                b.result += "\nThey plundered " + Mathf.RoundToInt(food) + " food, " + Mathf.RoundToInt(gold) + " gold and " + Mathf.RoundToInt(wood) + " wood.";
            }
        }

        if (HallOfRecords.Instance != null)
            HallOfRecords.Instance.AddChronicle((weWon ? "Won" : "Lost") + " a battle " + where + " against " + k.name + ".");
    }

    // Called by the battle window's buttons.
    public void CloseBattle(int choice)
    {
        var b = CurrentBattle;
        if (b == null || !b.finished) return;
        if (b.enemyBroken)
        {
            if (choice == 1) KingdomManager.Instance.Annex(b.enemy);
            else if (choice == 2) KingdomManager.Instance.MakeVassal(b.enemy);
            else return; // must pick one
        }
        CurrentBattle = null;
        GameClock.Instance.SetSpeed(b.speedBefore == GameSpeed.Paused ? GameSpeed.Normal : b.speedBefore);
    }

    // ---------- Events ----------

    void OnSeasonChanged(Season s, int year)
    {
        // Soldiers drill: Combat and a little Leadership.
        foreach (var v in Soldiers())
        {
            v.Data.AddSkillXp(Skill.Combat, 0.25f);
            v.Data.AddSkillXp(Skill.Leadership, 0.08f);
        }
        UpdateSpies();
    }

    void OnVillagerDied(Villager v, string cause)
    {
        Spies.RemoveAll(m => m.spy == v);
    }
}
