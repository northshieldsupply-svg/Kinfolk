// GameOverManager.cs
// ------------------------------------------------------------
// How the game ends (agreed design):
//   LOSE: everyone dies, the bloodline ends, your king loses a champion
//         duel (taken prisoner), or the asteroid strikes in year 600
//         before you rule the whole world.
//   WIN:  every kingdom is yours before the asteroid. You can keep playing.
// ------------------------------------------------------------
using UnityEngine;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }
    public const int AsteroidYear = 600;   // confirmed: the asteroid strikes in year 600

    public bool IsOver { get; private set; }
    public bool HasWon { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.VillagerDied += OnVillagerDied;
        GameEvents.YearChanged += OnYearChanged;
    }

    void OnDestroy()
    {
        GameEvents.VillagerDied -= OnVillagerDied;
        GameEvents.YearChanged -= OnYearChanged;
    }

    void OnVillagerDied(Villager v, string cause)
    {
        if (!IsOver && VillagerManager.Instance.Population == 0)
            GameOver("Your people are gone", "Every last villager has died. The kingdom is empty.");
    }

    void OnYearChanged(int year)
    {
        int left = AsteroidYear - year;
        if (left == 100 || left == 50 || left == 10 || left == 1)
            GameEvents.RaiseBigEvent("The sky-stone grows brighter. " + left + " year" + (left == 1 ? "" : "s") + " until it strikes!");
        if (year >= AsteroidYear && !IsOver)
        {
            if (HasWon)
                Victory("The world endures in your name", "The asteroid struck, but your united kingdom was ready. Your dynasty's story is complete.");
            else
                GameOver("The asteroid has struck", "The sky-stone fell in year " + AsteroidYear + " before the world was united. All is dust.");
        }
    }

    public void MarkWon() => HasWon = true;

    public void GameOver(string title, string text)
    {
        if (IsOver) return;
        IsOver = true;
        if (HallOfRecords.Instance != null) HallOfRecords.Instance.AddChronicle("GAME OVER: " + title + ".");
        if (SoundManager.Instance != null) SoundManager.Instance.PlayBell();
        string summary = text + "\n\nYear " + GameClock.Instance.Year + ". " + SummaryText();
        PopupUI.ShowFinal("GAME OVER: " + title, summary,
            new PopupUI.Choice("Load last save", () => SaveSystem.LoadGame()),
            new PopupUI.Choice("New game", NewGame));
    }

    public void Victory(string title, string text)
    {
        HasWon = true;
        if (AchievementManager.Instance != null) AchievementManager.Instance.Unlock("unite_world");
        PopupUI.Show("VICTORY: " + title, text + "\n\n" + SummaryText(),
            new PopupUI.Choice("Keep playing", null),
            new PopupUI.Choice("New game", NewGame));
    }

    static string SummaryText()
    {
        var reigns = HallOfRecords.Instance != null ? HallOfRecords.Instance.Reigns.Count : 0;
        return "Your dynasty had " + reigns + " ruler" + (reigns == 1 ? "" : "s") + ". See the Records tab for their deeds.";
    }

    public static void NewGame() => KinfolkBootstrap.Restart(null);
}
