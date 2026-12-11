// SeasonVisuals.cs
// ------------------------------------------------------------
// Changes the mood of the world with the seasons (agreed art direction:
// warm and cosy on good days, cold and grim in winter).
//   * ground colour: green in spring/summer, golden in autumn, snowy in winter
//   * sunlight colour and strength
//   * sky colour
// Colours blend smoothly through each season.
// ------------------------------------------------------------
using UnityEngine;

public class SeasonVisuals : MonoBehaviour
{
    // One entry per season: Spring, Summer, Autumn, Winter.
    public Color[] groundColors =
    {
        new Color(0.38f, 0.64f, 0.32f),
        new Color(0.42f, 0.62f, 0.28f),
        new Color(0.62f, 0.55f, 0.28f),
        new Color(0.88f, 0.9f, 0.94f),
    };
    public Color[] sunColors =
    {
        new Color(1f, 0.96f, 0.88f),
        new Color(1f, 0.93f, 0.8f),
        new Color(1f, 0.82f, 0.62f),
        new Color(0.75f, 0.82f, 0.95f),
    };
    public float[] sunIntensity = { 1.1f, 1.2f, 1.0f, 0.75f };
    public Color[] skyColors =
    {
        new Color(0.58f, 0.78f, 0.92f),
        new Color(0.55f, 0.76f, 0.95f),
        new Color(0.7f, 0.72f, 0.75f),
        new Color(0.6f, 0.64f, 0.7f),
    };

    Light sun;
    Camera cam;

    void Start()
    {
        sun = FindFirstObjectByType<Light>(); // the scene's sun (Directional Light)
        cam = Camera.main;
    }

    void Update()
    {
        var clock = GameClock.Instance;
        int now = (int)clock.CurrentSeason;
        int next = (now + 1) % 4;

        // Stay at this season's colour for most of the season, then blend into the next.
        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, clock.SeasonProgress));

        Renderer ground = GridMap.Instance.GroundRenderer;
        if (ground != null) ground.material.color = Color.Lerp(groundColors[now], groundColors[next], t);

        if (sun != null)
        {
            sun.color = Color.Lerp(sunColors[now], sunColors[next], t);
            sun.intensity = Mathf.Lerp(sunIntensity[now], sunIntensity[next], t);
        }

        if (cam != null) cam.backgroundColor = Color.Lerp(skyColors[now], skyColors[next], t);
    }
}
