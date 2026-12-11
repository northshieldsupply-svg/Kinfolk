// DisasterManager.cs
// ------------------------------------------------------------
// The elements are the enemy (agreed disasters):
//   PLAGUE      - spreads from spoiled food and crowding. Healers + herbs fight it. Wells help.
//   EARTHQUAKE  - destroys 1-3 random buildings.
//   FIRE        - a building burns and may spread to its neighbours. Wells help.
//   BLIZZARD    - winter only: double firewood use, extra cold damage.
//   FLOOD       - (tsunami on the coast later) ruins stored food and a farm.
//   DROUGHT     - summer only: farms make half for 2 seasons -> famine risk.
//
// Checked at the start of every season after the first two years.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class DisasterManager : MonoBehaviour
{
    public static DisasterManager Instance { get; private set; }

    public int droughtSeasons;          // farms produce half while > 0
    public bool BlizzardThisWinter { get; private set; }
    public float FarmMultiplier => droughtSeasons > 0 ? 0.5f : 1f;

    // Weather systems read these to show storms.
    public float StormUntilTime { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.SeasonChanged += OnSeasonChanged;
    }

    void OnDestroy() => GameEvents.SeasonChanged -= OnSeasonChanged;

    void OnSeasonChanged(Season s, int year)
    {
        if (droughtSeasons > 0) droughtSeasons--;
        BlizzardThisWinter = false;
        if (year < 3) return; // a gentle start

        float wells = BuildingManager.Instance.LevelSum(BuildingType.Well);

        // Plague: more likely with lots of spoiled food and many people, less with healers and wells.
        float plague = 0.03f + FoodSystem.Instance.LastSpoiled * 0.001f + VillagerManager.Instance.Population * 0.0008f
                       - BuildingManager.Instance.StaffedLevelSum(BuildingType.HealersHouse) * 0.01f - wells * 0.005f;
        if (Random.value < Mathf.Clamp(plague, 0.005f, 0.15f)) Plague();

        if (Random.value < 0.025f) Earthquake();
        if (Random.value < Mathf.Max(0.01f, 0.05f - wells * 0.01f)) Fire();
        if (s == Season.Winter && Random.value < 0.25f) Blizzard();
        if (s == Season.Spring && Random.value < 0.04f) Flood();
        if (s == Season.Summer && Random.value < 0.08f) Drought();
    }

    public void Plague()
    {
        var vm = VillagerManager.Instance;
        int infected = 0;
        foreach (var v in vm.All)
        {
            if (Random.value > 0.3f) continue;
            v.Data.sick = true;
            v.Data.health -= Random.Range(25f, 50f) / TechManager.HealingMultiplier;
            infected++;
        }
        if (infected == 0) return;
        Storm(20f);
        GameEvents.RaiseBigEvent("PLAGUE! " + infected + " people have fallen sick. Healers with herbs can save them.");
        Chronicle("A plague struck, sickening " + infected + " people.");
        var dead = new List<Villager>();
        foreach (var v in vm.All) if (v.Data.health <= 0f) dead.Add(v);
        foreach (var v in dead) vm.Kill(v, "plague");
    }

    public void Earthquake()
    {
        int count = Random.Range(1, 4);
        GameEvents.RaiseBigEvent("EARTHQUAKE! The ground shakes and buildings collapse.");
        Chronicle("An earthquake destroyed " + count + " buildings.");
        for (int i = 0; i < count; i++)
        {
            var b = BuildingManager.Instance.RandomBuilding();
            if (b != null) BuildingManager.Instance.DestroyBuilding(b, "the earthquake");
        }
        // Some people are hurt.
        foreach (var v in VillagerManager.Instance.All) if (Random.value < 0.1f) v.Data.health -= 30f;
        KillTheDead("the earthquake");
    }

    public void Fire()
    {
        var b = BuildingManager.Instance.RandomBuilding();
        if (b == null) return;
        Vector3 at = b.Center;
        GameEvents.RaiseBigEvent("FIRE! The " + b.DisplayName + " is burning!", at);
        Chronicle("A fire burned down the " + b.DisplayName + ".");
        BuildingManager.Instance.DestroyBuilding(b, "fire");

        // Spread to close neighbours (wells make it less likely).
        float spread = Mathf.Max(0.05f, 0.35f - BuildingManager.Instance.LevelSum(BuildingType.Well) * 0.08f);
        foreach (var other in BuildingManager.Instance.All.ToArray())
        {
            if (other.Def.isRoyalSeat || other.Def.type == BuildingType.Road) continue;
            if ((other.Center - at).magnitude < 5f && Random.value < spread)
                BuildingManager.Instance.DestroyBuilding(other, "the spreading fire");
        }
    }

    public void Blizzard()
    {
        BlizzardThisWinter = true;
        Storm(GameClock.Instance != null ? Game.Settings.secondsPerSeason : 120f);
        GameEvents.RaiseBigEvent("BLIZZARD! A terrible storm. People will burn twice the firewood this winter.");
        foreach (var v in VillagerManager.Instance.All) if (v.Home == null) v.Data.health -= 15f;
        KillTheDead("the blizzard");
    }

    public void Flood()
    {
        var bank = ResourceBank.Instance;
        float lost = bank.TakeFood(bank.FoodTotal() * 0.3f, out _);
        Storm(40f);
        GameEvents.RaiseBigEvent("FLOOD! Rivers burst their banks and ruined " + Mathf.RoundToInt(lost) + " food.");
        Chronicle("A great flood ruined the food stores.");
        foreach (var b in BuildingManager.Instance.All.ToArray())
            if (b.Def.type == BuildingType.Farm && Random.value < 0.3f) { BuildingManager.Instance.DestroyBuilding(b, "the flood"); break; }
    }

    public void Drought()
    {
        droughtSeasons = 2;
        GameEvents.RaiseBigEvent("DROUGHT! No rain. Farms will make half as much for two seasons. Famine may follow.");
        Chronicle("A drought scorched the fields.");
    }

    void Storm(float seconds) => StormUntilTime = Time.time + seconds;

    static void KillTheDead(string cause)
    {
        var vm = VillagerManager.Instance;
        var dead = new List<Villager>();
        foreach (var v in vm.All) if (v.Data.health <= 0f) dead.Add(v);
        foreach (var v in dead) vm.Kill(v, cause);
    }

    static void Chronicle(string text)
    {
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle(text);
        if (HallOfRecords.Instance != null && HallOfRecords.Instance.CurrentReign != null) HallOfRecords.Instance.CurrentReign.disasters++;
    }
}
