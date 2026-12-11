// GameClock.cs
// ------------------------------------------------------------
// Keeps track of the in-game date: season and year.
//
// One season = Game.Settings.secondsPerSeason real seconds at 1x speed
// (150 s = 2.5 minutes, so a year is 10 minutes).
//
// Game speed (pause / 1x / 2x / 4x) is done with Unity's Time.timeScale.
// That way EVERYTHING that uses Time.deltaTime (walking, working,
// building) speeds up or pauses together, with no extra code.
// ------------------------------------------------------------
using UnityEngine;

public class GameClock : MonoBehaviour
{
    public static GameClock Instance { get; private set; }

    public Season CurrentSeason { get; private set; } = Season.Spring;
    public int Year { get; private set; } = 1;
    public GameSpeed Speed { get; private set; } = GameSpeed.Normal;

    // 0 at the start of a season, 1 at the end. Handy for progress bars.
    public float SeasonProgress => seasonTimer / Game.Settings.secondsPerSeason;
    public bool IsWinter => CurrentSeason == Season.Winter;

    float seasonTimer;

    void Awake()
    {
        Instance = this;
        Year = Game.Settings.startYear;
        SetSpeed(GameSpeed.Normal);
    }

    void Update()
    {
        // Time.deltaTime is already multiplied by the game speed (and is 0 when paused).
        seasonTimer += Time.deltaTime;

        if (seasonTimer >= Game.Settings.secondsPerSeason)
        {
            seasonTimer -= Game.Settings.secondsPerSeason;
            AdvanceSeason();
        }
    }

    void AdvanceSeason()
    {
        if (CurrentSeason == Season.Winter)
        {
            CurrentSeason = Season.Spring;
            Year++;
            GameEvents.RaiseYearChanged(Year);
        }
        else
        {
            CurrentSeason = CurrentSeason + 1;
        }

        GameEvents.RaiseSeasonChanged(CurrentSeason, Year);

        if (CurrentSeason == Season.Winter)
            GameEvents.RaiseNotify("Winter has come. The fields are frozen.", GameEvents.Attention);
        else if (CurrentSeason == Season.Autumn)
            GameEvents.RaiseNotify("Autumn. Store food before winter!", GameEvents.News);
        else if (CurrentSeason == Season.Spring)
            GameEvents.RaiseNotify("Spring of year " + Year + ".", GameEvents.News);
    }

    public void SetSpeed(GameSpeed speed)
    {
        Speed = speed;
        Time.timeScale = (int)speed; // 0 = paused, 1, 2 or 4
    }

    // The season that just finished, used by systems that run "at the end of a season".
    public static Season PreviousSeason(Season s) => s == Season.Spring ? Season.Winter : s - 1;

    public string DateText => CurrentSeason + ", Year " + Year;

    public float SeasonTimer => seasonTimer;

    // Used by loading a saved game.
    public void Restore(Season season, int year, float timer)
    {
        CurrentSeason = season;
        Year = year;
        seasonTimer = timer;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f; // don't leave the Editor paused after stopping
    }
}
