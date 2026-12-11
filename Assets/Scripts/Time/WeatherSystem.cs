// WeatherSystem.cs
// ------------------------------------------------------------
// Weather and mood (agreed art direction: cosy warm days, dread and
// despair in storms and winter):
//   * snow falls in winter (heavy in a blizzard)
//   * rain showers come and go in spring and autumn
//   * storms (blizzards, plague, floods) darken the sun and grey the sky
// Runs after SeasonVisuals each frame and adjusts its colours.
// ------------------------------------------------------------
using UnityEngine;

public class WeatherSystem : MonoBehaviour
{
    ParticleSystem snow, rain;
    Light sun;
    Camera cam;
    float rainUntil, nextRainCheck;
    float storminess; // 0 calm .. 1 full storm (smoothed)

    void Start()
    {
        sun = FindFirstObjectByType<Light>();
        cam = Camera.main;
        snow = MakeParticles("Snow", 0.18f, 2.5f, 9f, new Color(1f, 1f, 1f, 0.9f), false);
        rain = MakeParticles("Rain", 0.06f, 22f, 1.6f, new Color(0.7f, 0.75f, 0.85f, 0.6f), true);
    }

    ParticleSystem MakeParticles(string name, float size, float speed, float life, Color color, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // emit downwards
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startSize = size;
        main.startSpeed = speed;
        main.startLifetime = life;
        main.startColor = color;
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(70f, 70f, 1f);
        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null) rend.material = new Material(shader);
        if (stretch)
        {
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.05f;
            rend.lengthScale = 1f;
        }
        ps.Play();
        return ps;
    }

    void LateUpdate()
    {
        var clock = GameClock.Instance;
        if (clock == null) return;
        if (cam == null) cam = Camera.main;

        // Keep the weather above what the camera looks at.
        Vector3 focus = Vector3.zero;
        if (cam != null)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter)) focus = ray.GetPoint(enter);
        }
        Vector3 top = focus + Vector3.up * 22f;
        if (snow != null) snow.transform.position = top;
        if (rain != null) rain.transform.position = top;

        bool storm = DisasterManager.Instance != null && Time.time < DisasterManager.Instance.StormUntilTime;
        bool blizzard = DisasterManager.Instance != null && DisasterManager.Instance.BlizzardThisWinter && clock.IsWinter;

        // Rain showers in spring and autumn.
        if (Time.time > nextRainCheck)
        {
            nextRainCheck = Time.time + 20f;
            bool wet = clock.CurrentSeason == Season.Spring || clock.CurrentSeason == Season.Autumn;
            if (wet && Random.value < 0.35f) rainUntil = Time.time + Random.Range(15f, 45f);
        }
        bool raining = (Time.time < rainUntil || (storm && !clock.IsWinter)) && !clock.IsWinter;

        if (snow != null) { var e = snow.emission; e.rateOverTime = clock.IsWinter ? (blizzard || storm ? 900f : 180f) : 0f; }
        if (rain != null) { var e = rain.emission; e.rateOverTime = raining ? (storm ? 1500f : 600f) : 0f; }

        // Mood lighting
        float target = blizzard || storm ? 1f : raining ? 0.5f : clock.IsWinter ? 0.25f : 0f;
        storminess = Mathf.MoveTowards(storminess, target, Time.unscaledDeltaTime * 0.3f);
        if (sun != null)
        {
            sun.intensity *= Mathf.Lerp(1f, 0.45f, storminess);
            sun.color = Color.Lerp(sun.color, new Color(0.6f, 0.65f, 0.75f), storminess * 0.7f);
        }
        if (cam != null) cam.backgroundColor = Color.Lerp(cam.backgroundColor, new Color(0.3f, 0.32f, 0.36f), storminess * 0.8f);
        RenderSettings.ambientLight = Color.Lerp(new Color(0.55f, 0.52f, 0.48f), new Color(0.3f, 0.33f, 0.4f), storminess);
    }
}
