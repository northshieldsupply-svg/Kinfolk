// SaveSystem.cs
// ------------------------------------------------------------
// Saving and loading the whole game to a file (JSON text).
//
//   SaveSystem.SaveGame()   - save now (also happens automatically every spring)
//   SaveSystem.LoadGame()   - load the newest save (manual or autosave)
//
// Loading restarts the game objects and rebuilds everything from the file:
// the same map (from its seed), buildings, every villager with their
// family, jobs and stats, the other kingdoms, the Hall of Records,
// technologies, council, explored land...
//
// Files live in Unity's persistent data folder (shown in the Settings menu).
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class BuildingSave
{
    public int id, type, x, y, level, crop;
    public bool complete;
    public float progress;
}

[Serializable]
public class VillagerSave
{
    public VillagerData data;
    public bool hasRuler;
    public float x, z;
    public int homeId, workId;
    public bool soldier, away;
    public string awayReason;
}

[Serializable]
public class SpySave
{
    public int spyId, kingdomId, seasons;
}

[Serializable]
public class SaveData
{
    public int version = 3;
    public string savedAt;
    public int seed, mapSize;
    public int season, year;
    public float seasonTimer;
    public float[] amounts, totals;
    public List<BuildingSave> buildings = new List<BuildingSave>();
    public List<VillagerSave> villagers = new List<VillagerSave>();
    public int rulerId;
    public List<RivalKingdom> kingdoms = new List<RivalKingdom>();
    public float collusion;
    public List<SpySave> spies = new List<SpySave>();
    public List<LifeRecord> people = new List<LifeRecord>();
    public List<ReignRecord> reigns = new List<ReignRecord>();
    public List<string> chronicle = new List<string>();
    public List<string> techs = new List<string>();
    public int nextElectionYear;
    public List<HappinessManager.Modifier> moods = new List<HappinessManager.Modifier>();
    public int recentWars, recentGifts, recentTreaties, recentConquests;
    public int droughtSeasons;
    public ReignStats stats;
    public bool[] explored;
    public bool hasWon;
}

public static class SaveSystem
{
    // Set before restarting to load this data instead of starting fresh.
    public static SaveData Pending;

    static string Folder => Application.persistentDataPath;
    public static string ManualPath => Path.Combine(Folder, "kinfolk_save.json");
    public static string AutoPath => Path.Combine(Folder, "kinfolk_autosave.json");

    public static bool HasSave => File.Exists(ManualPath) || File.Exists(AutoPath);

    public static string NewestPath()
    {
        bool m = File.Exists(ManualPath), a = File.Exists(AutoPath);
        if (m && a) return File.GetLastWriteTimeUtc(ManualPath) >= File.GetLastWriteTimeUtc(AutoPath) ? ManualPath : AutoPath;
        return m ? ManualPath : a ? AutoPath : null;
    }

    // ---------- Save ----------

    public static void SaveGame(bool auto = false)
    {
        try
        {
            var data = Capture();
            File.WriteAllText(auto ? AutoPath : ManualPath, JsonUtility.ToJson(data));
            GameEvents.RaiseNotify(auto ? "Autosaved." : "Game saved.", GameEvents.News);
        }
        catch (Exception e)
        {
            Debug.LogError("[Kinfolk] Save failed: " + e);
            GameEvents.RaiseNotify("Saving failed: " + e.Message, GameEvents.Urgent);
        }
    }

    static SaveData Capture()
    {
        var d = new SaveData { savedAt = DateTime.Now.ToString("g") };
        var clock = GameClock.Instance;
        d.seed = GridMap.Instance.Seed;
        d.mapSize = GridMap.Instance.Size;
        d.season = (int)clock.CurrentSeason;
        d.year = clock.Year;
        d.seasonTimer = clock.SeasonTimer;
        d.amounts = ResourceBank.Instance.SaveAmounts();
        d.totals = ResourceBank.Instance.SaveTotals();

        foreach (var b in BuildingManager.Instance.All)
            d.buildings.Add(new BuildingSave
            {
                id = b.Id, type = (int)b.Def.type, x = b.Origin.x, y = b.Origin.y, level = b.Level,
                crop = (int)b.Crop, complete = b.IsComplete, progress = b.BuildProgress,
            });

        foreach (var v in VillagerManager.Instance.All)
            d.villagers.Add(new VillagerSave
            {
                data = v.Data, hasRuler = v.Data.ruler != null,
                x = v.transform.position.x, z = v.transform.position.z,
                homeId = v.Home != null ? v.Home.Id : 0, workId = v.Workplace != null ? v.Workplace.Id : 0,
                soldier = v.IsSoldier, away = v.IsAway, awayReason = v.AwayReason,
            });
        d.rulerId = VillagerManager.Instance.King != null ? VillagerManager.Instance.King.Data.id : 0;

        d.kingdoms = new List<RivalKingdom>(KingdomManager.Instance.Kingdoms);
        d.collusion = KingdomManager.Instance.collusion;
        foreach (var m in MilitaryManager.Instance.Spies)
            if (m.spy != null) d.spies.Add(new SpySave { spyId = m.spy.Data.id, kingdomId = m.target.id, seasons = m.seasons });

        var hall = HallOfRecords.Instance;
        d.people = new List<LifeRecord>(hall.People);
        d.reigns = new List<ReignRecord>(hall.Reigns);
        d.chronicle = new List<string>(hall.Chronicle);

        d.techs = new List<string>(TechManager.Instance.Known);
        d.nextElectionYear = PoliticsManager.Instance.nextElectionYear;
        var mood = HappinessManager.Instance;
        d.moods = new List<HappinessManager.Modifier>(mood.Modifiers);
        d.recentWars = mood.recentWars; d.recentGifts = mood.recentGifts;
        d.recentTreaties = mood.recentTreaties; d.recentConquests = mood.recentConquests;
        d.droughtSeasons = DisasterManager.Instance.droughtSeasons;
        d.stats = ReignStats.Current;
        d.explored = FogOfWar.Instance != null ? FogOfWar.Instance.Save() : null;
        d.hasWon = GameOverManager.Instance.HasWon;
        return d;
    }

    // ---------- Load ----------

    public static void LoadGame() => LoadFrom(NewestPath());

    public static void LoadFrom(string path)
    {
        if (path == null || !File.Exists(path))
        {
            GameEvents.RaiseNotify("There's no saved game yet.", GameEvents.Attention);
            return;
        }
        try
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            KinfolkBootstrap.Restart(data);
        }
        catch (Exception e)
        {
            Debug.LogError("[Kinfolk] Load failed: " + e);
            GameEvents.RaiseNotify("Loading failed: " + e.Message, GameEvents.Urgent);
        }
    }

    // Called by the bootstrap after the systems exist, instead of creating a new town.
    public static void Apply(SaveData d)
    {
        var settings = Game.Settings;
        GameClock.Instance.Restore((Season)d.season, d.year, d.seasonTimer);
        ResourceBank.Instance.Restore(d.amounts, d.totals);
        ReignStats.Current = d.stats ?? new ReignStats();

        // Buildings
        foreach (var bs in d.buildings)
        {
            var def = settings.GetDef((BuildingType)bs.type);
            if (def == null) continue;
            var b = BuildingManager.Instance.PlaceWithId(def, new Vector2Int(bs.x, bs.y), bs.complete, bs.id);
            if (b == null) continue;
            b.Crop = (ResourceType)bs.crop;
            b.SetLevel(bs.level);
            if (!bs.complete) b.RestoreProgress(false, bs.progress);
        }

        // Villagers
        var hall = HallOfRecords.Instance;
        hall.Loading = true;
        var vm = VillagerManager.Instance;
        foreach (var vs in d.villagers)
        {
            if (!vs.hasRuler) vs.data.ruler = null;
            if (vs.data.childrenIds == null) vs.data.childrenIds = new List<int>();
            vm.Spawn(vs.data, new Vector3(vs.x, 0f, vs.z));
        }
        hall.Loading = false;
        foreach (var vs in d.villagers)
        {
            var v = vm.FindById(vs.data.id);
            if (v == null) continue;
            var home = BuildingManager.Instance.FindById(vs.homeId);
            if (home != null) v.SetHome(home);
            if (vs.soldier) v.SetSoldier(true);
            var work = BuildingManager.Instance.FindById(vs.workId);
            if (work != null && !vs.soldier) v.AssignTo(work);
        }
        vm.RestoreRuler(vm.FindById(d.rulerId));
        vm.AssignHomes();

        // Kingdoms, spies
        if (d.kingdoms != null && d.kingdoms.Count > 0) KingdomManager.Instance.RestoreKingdoms(d.kingdoms, d.collusion);
        foreach (var sp in d.spies)
        {
            var spy = vm.FindById(sp.spyId);
            RivalKingdom target = null;
            foreach (var k in KingdomManager.Instance.Kingdoms) if (k.id == sp.kingdomId) target = k;
            if (spy == null || target == null) continue;
            spy.SendAway("Spy in " + target.name);
            MilitaryManager.Instance.Spies.Add(new SpyMission { spy = spy, target = target, seasons = sp.seasons });
        }
        // Records, techs, politics, moods
        hall.Restore(d.people, d.reigns, d.chronicle);
        foreach (var t in d.techs) TechManager.Instance.Known.Add(t);
        PoliticsManager.Instance.Restore(d.nextElectionYear);
        var mood = HappinessManager.Instance;
        mood.Modifiers.Clear();
        if (d.moods != null) mood.Modifiers.AddRange(d.moods);
        mood.recentWars = d.recentWars; mood.recentGifts = d.recentGifts;
        mood.recentTreaties = d.recentTreaties; mood.recentConquests = d.recentConquests;
        DisasterManager.Instance.droughtSeasons = d.droughtSeasons;
        if (d.hasWon) GameOverManager.Instance.MarkWon();

        GameEvents.RaiseNotify("Game loaded (saved " + d.savedAt + ").", GameEvents.News);
    }
}
