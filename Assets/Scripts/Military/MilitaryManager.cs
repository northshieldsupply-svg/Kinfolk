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

    // Champion duels
    public bool isDuel;
    public Villager champion;
    public string enemyChampion = "";
    public float enemyChampionPower;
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
        float barracks = BuildingManager.Instance.LevelSum(BuildingType.Barracks) * 0.05f;
        return (1f + (martial - 5) * 0.05f + lead * 0.04f + barracks) * TechManager.ArmyMultiplier;
    }

    // Weapons: if there are enough for everyone, soldiers fight 30% better (partly armed = partly better).
    float WeaponsBonus(int soldiers)
    {
        if (soldiers == 0) return 1f;
        float armed = Mathf.Clamp01(ResourceBank.Instance.Get(ResourceType.Weapons) / soldiers);
        return 1f + 0.3f * armed;
    }

    public float ArmyStrength()
    {
        var list = Soldiers();
        float total = 0f;
        foreach (var v in list) total += FighterPower(v.Data);
        // Horses: up to one per soldier, each adds a bit of cavalry punch.
        total += Mathf.Min(ResourceBank.Instance.Get(ResourceType.Horses), list.Count) * 0.8f;
        return total * Multiplier() * WeaponsBonus(list.Count);
    }

    // Watchtowers and live bonuses make defending easier.
    public static float DefenseBonus()
    {
        return (1f + BuildingManager.Instance.LevelSum(BuildingType.Watchtower) * 0.1f) * TechManager.DefenseMultiplier;
    }

    // If there's no army, ordinary adults defend at 40% power.
    public float DefenseStrength()
    {
        float army = ArmyStrength();
        if (army > 0f) return army * DefenseBonus();
        float militia = 0f;
        foreach (var v in VillagerManager.Instance.All) if (v.IsAdultCommoner && !v.IsAway) militia += FighterPower(v.Data) * 0.4f;
        return militia * DefenseBonus();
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
            float catchChance = Mathf.Max(0.01f, 0.09f - intrigue * 0.007f - BuildingManager.Instance.LevelSum(BuildingType.SpyHouse) * 0.01f);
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

        b.ourStrength = weAttack ? ArmyStrength() : DefenseStrength();
        // Defenders get a small home advantage.
        b.theirStrength = enemy.Strength * (weAttack ? 1.15f : 1f);
        b.ourStart = b.fighters.Count;
        b.theirStart = enemy.soldiers;

        CurrentBattle = b;
        ReignStats.Current.battles++;
        GameClock.Instance.SetSpeed(GameSpeed.Paused); // auto-pause on big events
        if (SoundManager.Instance != null) SoundManager.Instance.PlayDrums();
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

        if (b.isDuel) b.momentum += (Random.value < p ? swing : -swing); // duels swing harder

        if (b.momentum <= 0f || b.momentum >= 1f || b.timer >= BattleSeconds)
        {
            b.momentum = Mathf.Clamp01(b.momentum);
            if (b.isDuel) FinishDuel(b, b.momentum >= 0.5f);
            else FinishBattle(b, b.momentum >= 0.5f);
        }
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
        if (weWon) ReignStats.Current.battlesWon++;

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
                float food = ResourceBank.Instance.TakeFood(ResourceBank.Instance.FoodTotal() * 0.25f, out _);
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
        if (b.isDuel)
        {
            CurrentBattle = null;
            if (b.weWon) KingdomManager.Instance.AnnexByDuel(b.enemy);
            else GameOverManager.Instance.GameOver("Your king was taken prisoner",
                "Your champion fell in single combat against " + b.enemy.name + ". As agreed, your king surrenders and is taken prisoner.");
            if (!GameOverManager.Instance.IsOver)
                GameClock.Instance.SetSpeed(b.speedBefore == GameSpeed.Paused ? GameSpeed.Normal : b.speedBefore);
            return;
        }
        if (b.enemyBroken)
        {
            if (choice == 1) KingdomManager.Instance.Annex(b.enemy);
            else if (choice == 2) KingdomManager.Instance.MakeVassal(b.enemy);
            else return; // must pick one
        }
        CurrentBattle = null;
        GameClock.Instance.SetSpeed(b.speedBefore == GameSpeed.Paused ? GameSpeed.Normal : b.speedBefore);
    }

    // ---------- Champion duels ----------

    // Their champion (made up the first time you ask).
    public static void EnsureChampion(RivalKingdom k)
    {
        if (k.championPower > 0f) return;
        k.championName = VillagerGenerator.RandomFirstName(true) + " the " + (Random.value < 0.5f ? "Strong" : Random.value < 0.5f ? "Grim" : "Bold");
        k.championPower = Random.Range(4f, 8.5f) + k.ruler.martial * 0.25f;
    }

    // What your spy thinks their champion is like (may be wrong).
    public string ChampionIntel(RivalKingdom k)
    {
        EnsureChampion(k);
        var spy = SpyIn(k);
        if (spy == null || spy.seasons == 0) return "Unknown. A spy in " + k.name + " could find out.";
        float conf = spy.Confidence;
        float guess = k.championPower * (1f + (k.roughGuessNoise) * (1f - conf));
        return "Your spy thinks " + k.championName + " has about " + guess.ToString("0.0") + " power (" + Mathf.RoundToInt(conf * 100f) + "% sure).";
    }

    public List<Villager> ChampionCandidates()
    {
        var list = new List<Villager>(Soldiers());
        list.Sort((a, b) => FighterPower(b.Data).CompareTo(FighterPower(a.Data)));
        if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
        var king = VillagerManager.Instance.King;
        if (king != null && !list.Contains(king)) list.Add(king);
        return list;
    }

    public static float ChampionPower(Villager v)
    {
        float p = FighterPower(v.Data);
        if (ResourceBank.Instance.Get(ResourceType.Weapons) >= 1f) p *= 1.2f;
        if (ResourceBank.Instance.Get(ResourceType.Horses) >= 1f) p += 0.5f;
        return p;
    }

    public void StartDuel(RivalKingdom enemy, Villager champion)
    {
        if (BattleRunning || enemy == null || champion == null || !champion.IsAlive) return;
        EnsureChampion(enemy);
        // The enemy may swap their champion at the last moment.
        if (Random.value < 0.2f)
        {
            enemy.championName = VillagerGenerator.RandomFirstName(true) + " the Unexpected";
            enemy.championPower = Random.Range(4f, 9f) + enemy.ruler.martial * 0.25f;
            GameEvents.RaiseNotify(enemy.name + " swapped their champion at the last moment!", GameEvents.Attention);
        }
        var b = new Battle
        {
            enemy = enemy, weAttack = true, isDuel = true, champion = champion, speedBefore = GameClock.Instance.Speed,
            ourStrength = ChampionPower(champion), theirStrength = enemy.championPower,
            enemyChampion = enemy.championName, enemyChampionPower = enemy.championPower, ourStart = 1, theirStart = 1,
        };
        b.fighters.Add(champion);
        CurrentBattle = b;
        GameClock.Instance.SetSpeed(GameSpeed.Paused);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayDrums();
        GameEvents.RaiseNotify(champion.Data.DisplayName + " faces " + enemy.championName + " in single combat!", GameEvents.Urgent);
    }

    void FinishDuel(Battle b, bool weWon)
    {
        b.finished = true;
        b.weWon = weWon;
        var hall = HallOfRecords.Instance;
        if (weWon)
        {
            ReignStats.Current.duelsWon++;
            b.champion.Data.AddSkillXp(Skill.Combat, 1f);
            if (hall != null) { hall.AddLifeEvent(b.champion, "won a champion duel against " + b.enemyChampion + " of " + b.enemy.name + "."); hall.AddChronicle(b.champion.Data.DisplayName + " won a duel and with it, " + b.enemy.name + "."); }
            b.result = "VICTORY! " + b.champion.Data.DisplayName + " defeated " + b.enemyChampion + ".\n" + b.enemy.name + " is yours, and its army joins you (they'll need time to become loyal).";
        }
        else
        {
            if (hall != null) hall.AddLifeEvent(b.champion, "fell in a champion duel against " + b.enemyChampion + ".");
            b.result = "DEFEAT. " + b.champion.Data.DisplayName + " fell to " + b.enemyChampion + ".\nYour king must surrender.";
            if (b.champion != VillagerManager.Instance.King) VillagerManager.Instance.Kill(b.champion, "killed in a duel");
        }
    }

    // ---------- Events ----------

    void OnSeasonChanged(Season s, int year)
    {
        // Soldiers drill: Combat and a little Leadership. A barracks doubles it.
        float drill = BuildingManager.Instance.CountComplete(BuildingType.Barracks) > 0 ? 2f : 1f;
        foreach (var v in Soldiers())
        {
            v.Data.AddSkillXp(Skill.Combat, 0.25f * drill);
            v.Data.AddSkillXp(Skill.Leadership, 0.08f * drill);
        }
        UpdateSpies();
    }

    void OnVillagerDied(Villager v, string cause)
    {
        Spies.RemoveAll(m => m.spy == v);
    }
}
