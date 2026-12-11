// TopBarUI.cs
// ------------------------------------------------------------
// The bar across the top of the screen (agreed layout):
//   Menu | clan name | food (trend) | wood | stone | iron | gold | More v |
//   people | happiness face | ... date + asteroid countdown | speed buttons
// "More" drops down every other resource (salt, herbs, horses, spices,
// silk, gems, tools, weapons, clothing, and the food chain goods).
// ------------------------------------------------------------
using UnityEngine;

public class TopBarUI : MonoBehaviour
{
    const float BarHeight = 46f;
    bool dropdownOpen;

    void OnGUI()
    {
        UIStyle.Begin();
        float w = UIStyle.Width;

        Rect bar = new Rect(0f, 0f, w, BarHeight);
        UIStyle.DrawPanel(bar);

        // ---- Menu ----
        if (GUI.Button(new Rect(6f, 7f, 58f, 32f), "Menu", SettingsUI.Instance != null && SettingsUI.Instance.IsOpen ? UIStyle.ButtonSelected : UIStyle.Button))
            if (SettingsUI.Instance != null) SettingsUI.Instance.IsOpen = !SettingsUI.Instance.IsOpen;

        // ---- Clan name ----
        var king = VillagerManager.Instance.King;
        string clan = king != null ? king.Data.surname : "Kinfolk";
        GUI.Label(new Rect(70f, 11f, 106f, 30f), clan, UIStyle.LabelBold);

        // ---- Resources ----
        var bank = ResourceBank.Instance;
        float x = 176f;
        x = DrawFood(x);
        x = DrawValue(x, "Wood", bank.GetDisplay(ResourceType.Wood).ToString(), 90f);
        x = DrawValue(x, "Stone", bank.GetDisplay(ResourceType.Stone).ToString(), 92f);
        x = DrawValue(x, "Iron", bank.GetDisplay(ResourceType.Iron).ToString(), 76f);
        x = DrawValue(x, "Gold", bank.GetDisplay(ResourceType.Gold).ToString(), 84f);
        if (GUI.Button(new Rect(x, 9f, 62f, 28f), dropdownOpen ? "More ^" : "More v", dropdownOpen ? UIStyle.ButtonSelected : UIStyle.Button)) dropdownOpen = !dropdownOpen;
        x += 70f;

        int homeless = VillagerManager.Instance.HomelessCount;
        string pop = VillagerManager.Instance.Population + (homeless > 0 ? " (" + homeless + "!)" : "");
        x = DrawValue(x, "Pop", pop, 100f);

        // ---- Happiness face ----
        float happy = HappinessManager.Instance != null ? HappinessManager.Instance.Average : 60f;
        Color old = GUI.contentColor;
        GUI.contentColor = HappinessManager.FaceColor(happy);
        GUI.Label(new Rect(x, 11f, 70f, 26f), HappinessManager.Face(happy) + " " + Mathf.RoundToInt(happy), UIStyle.LabelBold);
        GUI.contentColor = old;

        // ---- Date + season bar + asteroid ----
        var clock = GameClock.Instance;
        float right = w - 250f;
        GUI.Label(new Rect(right - 160f, 2f, 160f, 22f), clock.DateText, UIStyle.LabelBold);
        Color seasonColor = clock.IsWinter ? new Color(0.75f, 0.85f, 1f) : new Color(0.55f, 0.8f, 0.4f);
        UIStyle.Bar(new Rect(right - 160f, 24f, 70f, 6f), clock.SeasonProgress, seasonColor);
        int left = Mathf.Max(0, GameOverManager.AsteroidYear - clock.Year);
        GUI.contentColor = left < 50 ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.8f, 0.6f);
        GUI.Label(new Rect(right - 86f, 20f, 90f, 22f), "Asteroid " + left + "y", UIStyle.LabelSmall);
        GUI.contentColor = old;

        // ---- Speed buttons ----
        DrawSpeedButton(new Rect(w - 244f, 6f, 56f, 34f), "II", GameSpeed.Paused);
        DrawSpeedButton(new Rect(w - 184f, 6f, 56f, 34f), "1x", GameSpeed.Normal);
        DrawSpeedButton(new Rect(w - 124f, 6f, 56f, 34f), "2x", GameSpeed.Fast);
        DrawSpeedButton(new Rect(w - 64f, 6f, 56f, 34f), "4x", GameSpeed.VeryFast);

        if (dropdownOpen) DrawDropdown();
    }

    void DrawDropdown()
    {
        var bank = ResourceBank.Instance;
        ResourceType[] extras =
        {
            ResourceType.Food, ResourceType.Bread, ResourceType.Meat, ResourceType.SaltedMeat,
            ResourceType.Wheat, ResourceType.Flour, ResourceType.Barley, ResourceType.Ale,
            ResourceType.Salt, ResourceType.Herbs, ResourceType.Horses, ResourceType.Clothing,
            ResourceType.Tools, ResourceType.Weapons, ResourceType.Spices, ResourceType.Silk, ResourceType.Gems,
        };
        int cols = 4;
        int rows = Mathf.CeilToInt(extras.Length / (float)cols);
        Rect panel = new Rect(176f, BarHeight + 4f, cols * 150f + 20f, rows * 26f + 16f);
        UIStyle.DrawPanel(panel);
        for (int i = 0; i < extras.Length; i++)
        {
            int c = i % cols, r = i / cols;
            GUI.Label(new Rect(panel.x + 10f + c * 150f, panel.y + 8f + r * 26f, 148f, 24f),
                      ResourceInfo.Name(extras[i]) + ": " + bank.GetDisplay(extras[i]), UIStyle.LabelSmall);
        }
    }

    float DrawValue(float x, string name, string value, float width)
    {
        GUI.Label(new Rect(x, 12f, width, 26f), name + " " + value, UIStyle.Label);
        return x + width;
    }

    // Food (all kinds) shows an arrow: green if production is keeping up with
    // what people will eat this season, red if not.
    float DrawFood(float x)
    {
        var bank = ResourceBank.Instance;
        var clock = GameClock.Instance;
        float progress = Mathf.Max(0.1f, clock.SeasonProgress);
        float producedThisSeason = Mathf.Max(0f, bank.FoodChangeThisSeason());
        float projected = producedThisSeason / progress;
        float needed = FoodSystem.Instance.FoodNeededThisSeason();

        bool goingUp = projected >= needed;
        Color old = GUI.contentColor;
        GUI.Label(new Rect(x, 12f, 100f, 26f), "Food " + Mathf.FloorToInt(bank.FoodTotal()), UIStyle.Label);
        GUI.contentColor = goingUp ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.4f);
        GUI.Label(new Rect(x + 82f, 12f, 30f, 26f), goingUp ? "(+)" : "(-)", UIStyle.Label);
        GUI.contentColor = old;
        return x + 112f;
    }

    void DrawSpeedButton(Rect r, string text, GameSpeed speed)
    {
        bool active = GameClock.Instance.Speed == speed;
        if (GUI.Button(r, text, active ? UIStyle.ButtonSelected : UIStyle.Button))
            GameClock.Instance.SetSpeed(speed);
    }
}
