// Settings.cs
// ------------------------------------------------------------
// Player preferences, remembered between sessions (Unity PlayerPrefs):
// auto-pause on big events, which alert colours are muted, sound volume,
// and whether the tutorial has been finished.
// Changed in the Settings menu (top-left "Menu" button).
// ------------------------------------------------------------
using UnityEngine;

public static class Settings
{
    public static bool AutoPauseOnBigEvents
    {
        get => PlayerPrefs.GetInt("kf_autopause", 1) == 1;
        set => PlayerPrefs.SetInt("kf_autopause", value ? 1 : 0);
    }

    // Mute alert categories (they still go into the bell log).
    public static bool MuteNews
    {
        get => PlayerPrefs.GetInt("kf_mute_news", 0) == 1;
        set => PlayerPrefs.SetInt("kf_mute_news", value ? 1 : 0);
    }
    public static bool MuteAttention
    {
        get => PlayerPrefs.GetInt("kf_mute_attention", 0) == 1;
        set => PlayerPrefs.SetInt("kf_mute_attention", value ? 1 : 0);
    }

    public static float Volume
    {
        get => PlayerPrefs.GetFloat("kf_volume", 0.7f);
        set { PlayerPrefs.SetFloat("kf_volume", value); SoundManager.Volume = value; }
    }

    public static bool SoundMuted
    {
        get => PlayerPrefs.GetInt("kf_mute_sound", 0) == 1;
        set { PlayerPrefs.SetInt("kf_mute_sound", value ? 1 : 0); SoundManager.Muted = value; }
    }

    public static bool TutorialDone
    {
        get => PlayerPrefs.GetInt("kf_tutorial_done", 0) == 1;
        set => PlayerPrefs.SetInt("kf_tutorial_done", value ? 1 : 0);
    }

    public static void Apply()
    {
        SoundManager.Volume = Volume;
        SoundManager.Muted = SoundMuted;
    }
}
