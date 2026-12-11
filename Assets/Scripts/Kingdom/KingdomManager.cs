// KingdomManager.cs
// ------------------------------------------------------------
// The other kingdoms of the world, and all diplomacy with them.
//
// Diplomacy-first (agreed design):
//   envoys and gifts raise opinion  ->  trade pact  ->  alliance
//   ->  unite the kingdoms peacefully (their people join yours).
//   Royal marriages give a big boost and bring a noble to your court.
//   War is the last resort: it angers everyone and feeds the hidden
//   COLLUSION meter (kingdoms secretly ganging up on you).
//
// Every season: gold income, opinions drift, rival kingdoms grow,
// enemies may attack. Every year: weak kingdoms may collapse.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class KingdomManager : MonoBehaviour
{
    public static KingdomManager Instance { get; private set; }

    public readonly List<RivalKingdom> Kingdoms = new List<RivalKingdom>();

    [Tooltip("HIDDEN. 0-100. Rises when you conquer or start wars. Only spies can estimate it.")]
    public float collusion;

    public Color PlayerColor { get; private set; }
    public bool WorldUnited { get; private set; }

    // Costs (gold)
    public const int EnvoyCost = 10;
    public const int GiftGold = 40;
    public const int GiftFood = 60;
    public const int PeaceCost = 40;

    static readonly string[] NameStarts = { "Var", "Hel", "Os", "Brin", "Kald", "Thor", "Ulm", "Ask", "Grim", "Sol", "Yr", "Dun", "Rav", "Eld", "Fen", "Mor" };
    static readonly string[] NameEnds = { "holm", "gard", "vik", "mark", "heim", "dale", "fjord", "stad", "wick", "moor", "berg", "ness" };
    static readonly string[] Directions = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

    // The 10 clan colours. The player gets the first one.
    public static readonly Color[] ClanColors =
    {
        new Color(0.2f, 0.4f, 0.85f),  // blue (player)
        new Color(0.8f, 0.2f, 0.2f),   // red
        new Color(0.2f, 0.65f, 0.3f),  // green
        new Color(0.9f, 0.75f, 0.2f),  // yellow
        new Color(0.55f, 0.3f, 0.7f),  // purple
        new Color(0.95f, 0.5f, 0.15f), // orange
        new Color(0.2f, 0.7f, 0.7f),   // teal
        new Color(0.85f, 0.85f, 0.85f),// white
        new Color(0.35f, 0.25f, 0.2f), // brown
        new Color(0.9f, 0.45f, 0.65f), // pink
    };

    void Awake()
    {
        Instance = this;
        PlayerColor = ClanColors[0];
        CreateKingdoms(Game.Settings.rivalKingdoms);
        GameEvents.SeasonChanged += OnSeasonChanged;
        GameEvents.YearChanged += OnYearChanged;
    }

    void OnDestroy()
    {
        GameEvents.SeasonChanged -= OnSeasonChanged;
        GameEvents.YearChanged -= OnYearChanged;
    }

    // ---------- Setup ----------

    void CreateKingdoms(int count)
    {
        var usedNames = new HashSet<string>();
        for (int i = 0; i < count; i++)
        {
            string name;
            do { name = NameStarts[Random.Range(0, NameStarts.Length)] + NameEnds[Random.Range(0, NameEnds.Length)]; }
            while (usedNames.Contains(name));
            usedNames.Add(name);

            int pop = Random.Range(8, 40);
            var k = new RivalKingdom
            {
                id = i + 1,
                name = name,
                color = ClanColors[1 + i % (ClanColors.Length - 1)],
                direction = Directions[Random.Range(0, Directions.Length)],
                distance = Random.Range(2, 15),
                rulerName = VillagerGenerator.RandomFirstName(true),
                dynasty = name + "ing",
                rulerAge = Random.Range(22, 60),
                ruler = new RulerStats
                {
                    leadership = Random.Range(2, 10), diplomacy = Random.Range(2, 10), stewardship = Random.Range(2, 10),
                    martial = Random.Range(2, 10), intrigue = Random.Range(2, 10), health = Random.Range(2, 10),
                },
                rulerTraits = VillagerGenerator.PickTraits(),
                population = pop,
                soldiers = Mathf.Max(1, Mathf.RoundToInt(pop * Random.Range(0.15f, 0.3f))),
                soldierQuality = Random.Range(3f, 5.5f),
                opinion = Random.Range(-25f, 30f),
                roughGuessNoise = Random.Range(-0.4f, 0.4f),
                discovered = i < 2,   // two neighbours have already sent word
            };
            Kingdoms.Add(k);
        }
    }

    // ---------- Helpers ----------

    King KingStats => new King(VillagerManager.Instance.King);

    // Small wrapper so diplomacy still works (badly) if the king is gone.
    // Diplomacy includes the council and kingdom bonuses.
    struct King
    {
        public readonly int diplomacy, intrigue, martial;
        public King(Villager v)
        {
            var r = v != null ? v.Data.ruler : null;
            diplomacy = PoliticsManager.EffectiveDiplomacy();
            intrigue = r != null ? r.intrigue : 3;
            martial = r != null ? r.martial : 3;
        }
    }

    static HappinessManager Mood => HappinessManager.Instance;

    static bool SpendGold(int amount)
    {
        if (ResourceBank.Instance.Get(ResourceType.Gold) < amount)
        {
            GameEvents.RaiseNotify("Not enough gold (need " + amount + ").", GameEvents.Attention);
            return false;
        }
        ResourceBank.Instance.Take(ResourceType.Gold, amount);
        return true;
    }

    static void Chronicle(string text)
    {
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle(text);
    }

    static ReignRecord Reign => HallOfRecords.Instance != null ? HallOfRecords.Instance.CurrentReign : null;

    public int CountIndependent()
    {
        int n = 0;
        foreach (var k in Kingdoms) if (k.IsIndependent) n++;
        return n;
    }

    public int CountWithFate(KingdomFate fate)
    {
        int n = 0;
        foreach (var k in Kingdoms) if (k.fate == fate) n++;
        return n;
    }

    public int CountTreaty(TreatyStatus t)
    {
        int n = 0;
        foreach (var k in Kingdoms) if (k.IsIndependent && k.treaty == t) n++;
        return n;
    }

    public bool AtWarWithAnyone()
    {
        foreach (var k in Kingdoms) if (k.IsIndependent && k.atWar) return true;
        return false;
    }

    public int GoldIncomePerSeason()
    {
        var s = Game.Settings;
        var seat = BuildingManager.Instance.RoyalSeat;
        int income = s.goldPerSeason + (seat != null ? (seat.Level - 1) * 4 : 0) + TechManager.GoldBonus;
        foreach (var k in Kingdoms)
        {
            if (!k.IsIndependent && k.fate == KingdomFate.Vassal) income += s.goldPerVassal;
            if (k.IsIndependent && !k.atWar && k.treaty != TreatyStatus.None) income += s.goldPerTradePact;
        }
        return income;
    }

    // ---------- Diplomacy actions (called from the Diplomacy tab) ----------

    // What a treaty needs. Better royal diplomacy lowers the bar.
    public float TradePactNeeds => 15f - (KingStats.diplomacy - 5) * 2f;
    public float AllianceNeeds => 50f - (KingStats.diplomacy - 5) * 2f;
    public float MarriageNeeds => 35f - (KingStats.diplomacy - 5) * 2f;
    public float UnionNeeds(RivalKingdom k) => (k.marriageTie ? 60f : 75f) - (KingStats.diplomacy - 5) * 2f;

    public void SendEnvoy(RivalKingdom k)
    {
        if (k.envoyCooldown > 0 || !SpendGold(EnvoyCost)) return;
        float gain = (3f + KingStats.diplomacy + Random.Range(0f, 3f)) * TechManager.OpinionGainMultiplier;
        if (k.atWar) gain *= 0.5f;
        k.ChangeOpinion(gain);
        k.envoyCooldown = 1;
        if (RivalMap.Instance != null) RivalMap.Instance.SendWalker(k, RivalMap.WalkerKind.Envoy);

        string learned = Random.value < 0.6f ? k.RevealTrait() : null;
        string msg = "Your envoy visited " + k.name + ". Opinion +" + Mathf.RoundToInt(gain) + ".";
        if (learned != null) msg += " They learned King " + k.rulerName + " is " + learned + ".";
        GameEvents.RaiseNotify(msg, GameEvents.News);
    }

    public void SendGift(RivalKingdom k, bool food)
    {
        if (food)
        {
            if (ResourceBank.Instance.FoodTotal() < GiftFood)
            {
                GameEvents.RaiseNotify("Not enough food to send (need " + GiftFood + ").", GameEvents.Attention);
                return;
            }
            ResourceBank.Instance.TakeFood(GiftFood, out _);
        }
        else if (!SpendGold(GiftGold)) return;

        float gain = ((food ? 6f : 9f) + KingStats.diplomacy * 0.5f) * TechManager.OpinionGainMultiplier;
        if (k.HasTrait("Greedy")) gain *= 1.5f;
        if (k.HasTrait("Generous")) gain *= 0.8f;
        if (k.atWar) gain *= 0.4f;
        k.ChangeOpinion(gain);
        if (Reign != null) Reign.giftsGiven++;
        if (Mood != null) Mood.recentGifts++;
        if (RivalMap.Instance != null) RivalMap.Instance.SendWalker(k, RivalMap.WalkerKind.Cart);
        GameEvents.RaiseNotify(k.name + " accepted your gift of " + (food ? GiftFood + " food" : GiftGold + " gold") +
                               ". Opinion +" + Mathf.RoundToInt(gain) + ".", GameEvents.News);
    }

    public void ProposeTradePact(RivalKingdom k)
    {
        if (k.atWar || k.treaty != TreatyStatus.None) return;
        if (k.opinion < TradePactNeeds)
        {
            k.ChangeOpinion(-2f);
            GameEvents.RaiseNotify(k.name + " refused a trade pact. They need to like you more.", GameEvents.Attention);
            return;
        }
        k.treaty = TreatyStatus.TradePact;
        k.ChangeOpinion(5f);
        if (Reign != null) Reign.treatiesSigned++;
        ReignStats.Current.treaties++;
        if (Mood != null) Mood.recentTreaties++;
        if (Random.value < 0.5f && TechManager.Instance != null) TechManager.Instance.LearnFromKingdom(k.name);
        Chronicle("Signed a trade pact with " + k.name + ".");
        GameEvents.RaiseNotify("Trade pact signed with " + k.name + "! +" + Game.Settings.goldPerTradePact + " gold every season.", GameEvents.News);
    }

    public void ProposeAlliance(RivalKingdom k)
    {
        if (k.atWar || k.treaty != TreatyStatus.TradePact) return;
        if (k.opinion < AllianceNeeds)
        {
            k.ChangeOpinion(-2f);
            GameEvents.RaiseNotify(k.name + " is not ready for an alliance.", GameEvents.Attention);
            return;
        }
        k.treaty = TreatyStatus.Alliance;
        k.ChangeOpinion(8f);
        if (Reign != null) Reign.treatiesSigned++;
        ReignStats.Current.treaties++;
        if (Mood != null) Mood.recentTreaties++;
        Chronicle("Formed an alliance with " + k.name + ".");
        GameEvents.RaiseNotify(k.name + " is now your ally!", GameEvents.News);
    }

    public void ProposeMarriage(RivalKingdom k)
    {
        if (k.atWar || k.marriageTie) return;
        if (k.opinion < MarriageNeeds)
        {
            k.ChangeOpinion(-3f);
            GameEvents.RaiseNotify(k.name + " turned down a royal marriage.", GameEvents.Attention);
            return;
        }
        k.marriageTie = true;
        k.ChangeOpinion(20f);
        if (Reign != null) Reign.marriagesArranged++;
        ReignStats.Current.marriages++;
        if (TechManager.Instance != null) TechManager.Instance.LearnFromKingdom(k.name);

        // A noble of their house comes to live at your court.
        Vector3 at = BuildingManager.Instance.RoyalSeat != null ? BuildingManager.Instance.RoyalSeat.DoorPosition : Vector3.zero;
        var noble = VillagerManager.Instance.Spawn(VillagerGenerator.CreateForeignNoble(k.dynasty, k.name), at + new Vector3(0f, 0f, -2f));
        VillagerManager.Instance.AssignHomes();
        // Agreed design: your son marries their daughter (or the other way round), if you have a child of age.
        var king = VillagerManager.Instance.King;
        if (king != null)
        {
            foreach (int id in king.Data.childrenIds)
            {
                var child = VillagerManager.Instance.FindById(id);
                if (child == null || child.Data.IsMarried || child.Data.age < 16) continue;
                if (child.Data.isMale == noble.Data.isMale) noble.Data.isMale = !child.Data.isMale;
                noble.Data.royalTitle = child.Data.isMale ? "Princess" : "Prince";
                noble.Data.firstName = VillagerGenerator.RandomFirstName(noble.Data.isMale);
                FamilyManager.Instance.Marry(child, noble);
                break;
            }
        }
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddLifeEvent(noble, "joined your court through a royal marriage with " + k.name + ".");

        Chronicle("A royal marriage joined your house with the " + k.dynasty + " of " + k.name + ".");
        GameEvents.RaiseNotify("Royal marriage agreed with " + k.name + "! " + noble.Data.DisplayName + " " + noble.Data.surname +
                               " joins your court.", GameEvents.News);
    }

    // Peaceful merge: their people become yours.
    public void ProposeUnion(RivalKingdom k)
    {
        if (k.atWar || k.treaty != TreatyStatus.Alliance) return;
        if (k.opinion < UnionNeeds(k))
        {
            k.ChangeOpinion(-4f);
            GameEvents.RaiseNotify(k.name + " won't give up its crown yet.", GameEvents.Attention);
            return;
        }
        int joined = BringPeopleOver(k, conquered: false);
        k.fate = KingdomFate.United;
        k.treaty = TreatyStatus.None;
        if (Reign != null) Reign.kingdomsUnited++;
        ReignStats.Current.unions++;
        if (TechManager.Instance != null) { TechManager.Instance.LearnFromKingdom(k.name); TechManager.Instance.LearnFromKingdom(k.name); }
        // Peaceful merges risk revolts against the new king (agreed design).
        HappinessManager.Instance.AddModifier("newcomers from " + k.name + " settling in", -3f, 4);
        if (RivalMap.Instance != null) RivalMap.Instance.Refresh(k);
        Chronicle(k.name + " united with your kingdom in peace. " + joined + " people joined you.");
        GameEvents.RaiseNotify(k.name + " has joined your kingdom! " + joined + " new people are coming. Build houses!", GameEvents.News);
        CheckWorldUnited();
    }

    public void DeclareWar(RivalKingdom k)
    {
        if (k.atWar || !k.IsIndependent) return;
        k.atWar = true;
        k.seasonsAtWar = 0;
        k.treaty = TreatyStatus.None;
        k.ChangeOpinion(-40f);
        collusion = Mathf.Clamp(collusion + 12f, 0f, 100f);
        foreach (var other in Kingdoms)
        {
            if (other == k || !other.IsIndependent) continue;
            other.ChangeOpinion(other.treaty == TreatyStatus.Alliance ? -2f : -6f);
        }
        Chronicle("Declared war on " + k.name + ".");
        if (Mood != null) Mood.recentWars++;
        GameEvents.RaiseNotify("You declared war on " + k.name + ". Other kingdoms are watching...", GameEvents.Urgent);
    }

    public void OfferPeace(RivalKingdom k)
    {
        if (!k.atWar) return;
        if (!SpendGold(PeaceCost)) return;
        float ours = MilitaryManager.Instance.ArmyStrength();
        float chance = 0.35f + (ours - k.Strength) / Mathf.Max(1f, ours + k.Strength) * 0.5f + k.seasonsAtWar * 0.05f + KingStats.diplomacy * 0.02f;
        if (Random.value < chance)
        {
            k.atWar = false;
            k.ChangeOpinion(10f);
            Chronicle("Made peace with " + k.name + ".");
            GameEvents.RaiseNotify(k.name + " accepted peace.", GameEvents.News);
        }
        else
        {
            GameEvents.RaiseNotify(k.name + " kept your gold and refused peace!", GameEvents.Attention);
        }
    }

    // ---------- After a battle ----------

    // You beat their whole army: take them over by force.
    public void Annex(RivalKingdom k)
    {
        int joined = BringPeopleOver(k, conquered: true);
        k.fate = KingdomFate.Conquered;
        k.atWar = false;
        collusion = Mathf.Clamp(collusion + 15f, 0f, 100f);
        foreach (var other in Kingdoms) if (other.IsIndependent) other.ChangeOpinion(-8f);
        if (Reign != null) Reign.kingdomsConquered++;
        ReignStats.Current.conquests++;
        if (Mood != null) Mood.recentConquests++;
        if (RivalMap.Instance != null) RivalMap.Instance.Refresh(k);
        Chronicle("Conquered " + k.name + ". " + joined + " survivors were brought into your kingdom.");
        GameEvents.RaiseNotify("You conquered " + k.name + "! " + joined + " people join you, but they are not very loyal.", GameEvents.Attention);
        CheckWorldUnited();
    }

    // Agreed duel rules: winner takes the territory, and the loser's army joins the winner.
    public void AnnexByDuel(RivalKingdom k)
    {
        int soldiers = Mathf.Clamp(k.soldiers, 0, 10);
        Annex(k);
        // Their soldiers arrive as your soldiers (but they're not loyal yet).
        Vector3 at = BuildingManager.Instance.RoyalSeat != null ? BuildingManager.Instance.RoyalSeat.DoorPosition : Vector3.zero;
        for (int i = 0; i < soldiers; i++)
        {
            var d = VillagerGenerator.CreateNewcomer(k.dynasty, true);
            d.origin = k.name;
            d.isMale = true;
            d.firstName = VillagerGenerator.RandomFirstName(true);
            var v = VillagerManager.Instance.Spawn(d, at + new Vector3(Random.Range(-5f, 5f), 0f, -6f));
            v.SetSoldier(true);
        }
        VillagerManager.Instance.AssignHomes();
    }

    // You beat their army: they keep their land but pay you every season.
    public void MakeVassal(RivalKingdom k)
    {
        k.fate = KingdomFate.Vassal;
        k.atWar = false;
        k.opinion = -15f;
        collusion = Mathf.Clamp(collusion + 8f, 0f, 100f);
        if (Reign != null) Reign.vassalsMade++;
        ReignStats.Current.conquests++;
        if (RivalMap.Instance != null) RivalMap.Instance.Refresh(k);
        Chronicle(k.name + " bent the knee and became your vassal.");
        GameEvents.RaiseNotify(k.name + " is now your vassal and will pay " + Game.Settings.goldPerVassal + " gold every season.", GameEvents.News);
        CheckWorldUnited();
    }

    int BringPeopleOver(RivalKingdom k, bool conquered)
    {
        // Their people walk in as real villagers. Capped for now so the phone stays fast.
        int count = Mathf.Clamp(k.population, 0, 25);
        Vector3 at = BuildingManager.Instance.RoyalSeat != null ? BuildingManager.Instance.RoyalSeat.DoorPosition : Vector3.zero;
        string family = k.dynasty;
        for (int i = 0; i < count; i++)
        {
            if (i % 3 == 0) family = Random.value < 0.3f ? k.dynasty : VillagerGenerator.RandomSurname();
            var d = VillagerGenerator.CreateNewcomer(family, conquered);
            d.origin = k.name;
            Vector2 o = Random.insideUnitCircle * 6f;
            VillagerManager.Instance.Spawn(d, at + new Vector3(o.x, 0f, o.y - 4f));
        }
        VillagerManager.Instance.AssignHomes();
        k.population = 0;
        k.soldiers = 0;
        return count;
    }

    void CheckWorldUnited()
    {
        if (WorldUnited || CountIndependent() > 0) return;
        WorldUnited = true;
        Chronicle("Every kingdom of the world now answers to your crown.");
        if (GameOverManager.Instance != null)
            GameOverManager.Instance.Victory("You rule the world", "Every kingdom answers to your crown, " + (GameOverManager.AsteroidYear - GameClock.Instance.Year) + " years before the asteroid.");
    }

    public void Discover(RivalKingdom k)
    {
        if (k.discovered) return;
        k.discovered = true;
        GameEvents.RaiseNotify("Your people found the kingdom of " + k.name + "! Open the Diplomacy tab.", GameEvents.News, k.villagePosition);
        Chronicle("Discovered the kingdom of " + k.name + ".");
    }

    public void RestoreKingdoms(List<RivalKingdom> saved, float savedCollusion)
    {
        Kingdoms.Clear();
        Kingdoms.AddRange(saved);
        collusion = savedCollusion;
        foreach (var k in Kingdoms) if (k.traitKnown == null || k.traitKnown.Length != 3) k.traitKnown = new bool[3];
    }

    // ---------- Simulation ----------

    void OnSeasonChanged(Season s, int year)
    {
        // Gold income from the royal seat, trade and vassals.
        ResourceBank.Instance.Add(ResourceType.Gold, GoldIncomePerSeason());

        // Merchant carts roll to your trade partners.
        if (RivalMap.Instance != null)
            foreach (var k in Kingdoms)
                if (k.IsIndependent && !k.atWar && k.treaty != TreatyStatus.None) RivalMap.Instance.SendWalker(k, RivalMap.WalkerKind.Cart);

        collusion = Mathf.Max(0f, collusion - 2f);

        foreach (var k in Kingdoms)
        {
            if (k.envoyCooldown > 0) k.envoyCooldown--;

            if (k.fate == KingdomFate.Vassal)
            {
                // Vassals slowly grow resentful unless you keep them happy.
                k.ChangeOpinion(-1f);
                continue;
            }
            if (!k.IsIndependent) continue;

            // Opinions drift with treaties and war.
            float drift = 0f;
            if (k.treaty == TreatyStatus.TradePact) drift += 1f;
            if (k.treaty == TreatyStatus.Alliance) drift += 2f;
            if (k.marriageTie) drift += 1f;
            if (k.atWar) drift -= 2f;
            if (k.HasTrait("Hot-tempered")) drift -= 0.5f;
            if (k.HasTrait("Patient") && k.opinion < 0f) drift += 0.5f;
            k.ChangeOpinion(drift);

            // They grow and train soldiers (more when at war).
            if (s != Season.Winter && Random.value < 0.5f) k.population++;
            int wantSoldiers = Mathf.RoundToInt(k.population * (k.atWar ? 0.4f : 0.25f));
            if (k.soldiers < wantSoldiers) k.soldiers++;

            if (k.atWar)
            {
                k.seasonsAtWar++;
                // They may march on you.
                float attackChance = 0.25f + (k.ruler.martial - 5) * 0.03f;
                if (!MilitaryManager.Instance.BattleRunning && k.soldiers > 0 && Random.value < attackChance)
                    MilitaryManager.Instance.StartBattle(k, weAttack: false);
            }
            else if (k.discovered && k.opinion < -50f && k.Strength > MilitaryManager.Instance.DefenseStrength() * 1.2f && Random.value < 0.1f)
            {
                k.atWar = true;
                k.seasonsAtWar = 0;
                k.treaty = TreatyStatus.None;
                Chronicle(k.name + " declared war on you.");
                GameEvents.RaiseNotify(k.name + " has declared war on you!", GameEvents.Urgent);
            }
        }

        // The collusion meter: when it's high and you're at war, kingdoms that
        // dislike you join in against you.
        if (collusion > 65f && AtWarWithAnyone())
        {
            foreach (var k in Kingdoms)
            {
                if (!k.IsIndependent || !k.discovered || k.atWar || k.treaty == TreatyStatus.Alliance || k.opinion > 0f) continue;
                if (Random.value < 0.35f)
                {
                    k.atWar = true;
                    k.seasonsAtWar = 0;
                    k.treaty = TreatyStatus.None;
                    Chronicle(k.name + " joined a coalition against you.");
                    GameEvents.RaiseNotify(k.name + " has joined a secret coalition and declared war on you!", GameEvents.Urgent);
                    break; // one at a time
                }
            }
        }
    }

    void OnYearChanged(int year)
    {
        foreach (var k in Kingdoms)
        {
            if (!k.IsIndependent && k.fate != KingdomFate.Vassal) continue;
            k.rulerAge++;

            if (k.fate == KingdomFate.Vassal)
            {
                // Unhappy vassals may rebel.
                if (k.opinion < -30f && Random.value < 0.3f)
                {
                    k.fate = KingdomFate.Independent;
                    k.atWar = true;
                    k.seasonsAtWar = 0;
                    Chronicle(k.name + " rebelled and broke free.");
                    GameEvents.RaiseNotify(k.name + " has rebelled against you!", GameEvents.Urgent);
                }
                continue;
            }

            // Old rulers die and a new one takes over (opinion resets a bit).
            if (k.rulerAge > 55 && Random.value < (k.rulerAge - 55) * 0.04f)
            {
                string old = k.rulerName;
                k.rulerName = VillagerGenerator.RandomFirstName(true);
                k.rulerAge = Random.Range(18, 35);
                k.rulerTraits = VillagerGenerator.PickTraits();
                k.traitKnown = new bool[3];
                k.opinion *= 0.5f;
                GameEvents.RaiseNotify("King " + old + " of " + k.name + " has died. " + k.rulerName + " is their new king.", GameEvents.News);
            }

            // Small kingdoms that aren't tied to you may collapse (frees land).
            if (!k.atWar && k.treaty == TreatyStatus.None && k.population < 15 && Random.value < 0.08f && CountIndependent() > Kingdoms.Count / 2)
            {
                k.fate = KingdomFate.Collapsed;
                if (RivalMap.Instance != null) RivalMap.Instance.Refresh(k);
                Chronicle(k.name + " collapsed. Its lands lie empty.");
                GameEvents.RaiseNotify(k.name + " has collapsed. Its land is free for the taking.", GameEvents.News);
                CheckWorldUnited();
            }
        }
    }
}
