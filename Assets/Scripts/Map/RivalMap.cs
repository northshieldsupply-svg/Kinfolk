// RivalMap.cs
// ------------------------------------------------------------
// Shows the other kingdoms ON THE MAP: a small village of huts in their
// clan colour, a banner, and a ring marking their border (you can't build
// inside it). Villages are hidden in the fog until your people explore
// near them, which "discovers" the kingdom for diplomacy.
//
// Also sends little WALKERS across the map: envoys walking to a kingdom
// and back, and merchant carts rolling to trade partners.
//
// When a kingdom joins you its banner and border turn your colour;
// when it collapses its village becomes empty ruins and the land is free.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class RivalMap : MonoBehaviour
{
    public static RivalMap Instance { get; private set; }

    public enum WalkerKind { Envoy, Cart, Scout }

    class Walker
    {
        public GameObject go;
        public Vector3 from, to;
        public float t, duration;
        public bool returns, returning;
        public RivalKingdom kingdom;
    }

    readonly Dictionary<int, GameObject> villages = new Dictionary<int, GameObject>();
    readonly List<Walker> walkers = new List<Walker>();
    Transform root;

    void Awake() => Instance = this;

    // Called by the bootstrap after the map and kingdoms exist.
    public void Build()
    {
        root = new GameObject("RivalVillages").transform;
        root.SetParent(transform, false);
        var km = KingdomManager.Instance;
        var map = GridMap.Instance;
        float half = map.HalfSize - 8f;
        var placed = new List<Vector3>();

        foreach (var k in km.Kingdoms)
        {
            if (k.villagePosition == Vector3.zero)
            {
                // Find a spot far from your village and from other kingdoms.
                Vector3 best = Vector3.zero;
                for (int tries = 0; tries < 200; tries++)
                {
                    Vector3 p = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                    float minDistCentre = Mathf.Min(30f, half * 0.6f);
                    if (p.magnitude < minDistCentre) continue;
                    bool ok = true;
                    foreach (var q in placed) if ((q - p).magnitude < Mathf.Min(22f, half * 0.45f)) { ok = false; break; }
                    if (!ok) continue;
                    best = p;
                    break;
                }
                if (best == Vector3.zero) best = new Vector3(Random.Range(-half, half), 0f, half);
                k.villagePosition = best;
                k.borderRadius = Mathf.Clamp(5f + k.population * 0.15f, 6f, 11f);
                // The first two (already discovered) neighbours: their direction matches the map.
            }
            k.direction = DirectionName(k.villagePosition);
            k.distance = Mathf.Max(1, Mathf.RoundToInt(k.villagePosition.magnitude / 8f));
            placed.Add(k.villagePosition);
            map.ClearNatureCircle(k.villagePosition, 5f);
            CreateVillage(k);
        }
    }

    static string DirectionName(Vector3 p)
    {
        float angle = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg; // 0 = north (+z)
        if (angle < 0f) angle += 360f;
        string[] names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
        return names[Mathf.RoundToInt(angle / 45f) % 8];
    }

    void CreateVillage(RivalKingdom k)
    {
        if (villages.TryGetValue(k.id, out var old) && old != null) Destroy(old);
        var v = new GameObject("Village_" + k.name).transform;
        v.SetParent(root, false);
        v.position = k.villagePosition;
        villages[k.id] = v.gameObject;

        bool ruins = k.fate == KingdomFate.Collapsed;
        bool ours = k.IsYours;
        Color banner = ours ? BuildingVisuals.ClanColor : k.color;
        Color hut = ruins ? new Color(0.35f, 0.33f, 0.3f) : new Color(0.6f, 0.45f, 0.3f);

        // Huts (fewer and flatter if in ruins).
        int huts = ruins ? 3 : Mathf.Clamp(3 + k.population / 6, 3, 9);
        for (int i = 0; i < huts; i++)
        {
            float a = i * Mathf.PI * 2f / huts;
            float r = 2.2f + (i % 2) * 1.3f;
            float hgt = ruins ? 0.3f : 1.1f;
            var h = Shapes.Make(PrimitiveType.Cube, v, new Vector3(Mathf.Cos(a) * r, hgt / 2f, Mathf.Sin(a) * r), new Vector3(1.4f, hgt, 1.4f), hut);
            if (!ruins)
            {
                var roof = Shapes.Make(PrimitiveType.Cube, v, new Vector3(Mathf.Cos(a) * r, hgt + 0.3f, Mathf.Sin(a) * r), new Vector3(1f, 1f, 1.4f), new Color(0.45f, 0.25f, 0.18f));
                roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }

        if (!ruins)
        {
            // Hall + banner in clan colour
            Shapes.Make(PrimitiveType.Cube, v, new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 2.2f), new Color(0.5f, 0.35f, 0.22f));
            Shapes.Make(PrimitiveType.Cylinder, v, new Vector3(1.2f, 2.5f, 1.2f), new Vector3(0.1f, 2.5f, 0.1f), new Color(0.3f, 0.2f, 0.1f));
            Shapes.Make(PrimitiveType.Cube, v, new Vector3(1.7f, 4.4f, 1.2f), new Vector3(1f, 0.6f, 0.05f), banner);
            if (k.fate == KingdomFate.Vassal)
                Shapes.Make(PrimitiveType.Cube, v, new Vector3(1.7f, 3.8f, 1.2f), new Vector3(0.6f, 0.3f, 0.05f), BuildingVisuals.ClanColor);

            // Border ring
            int segments = 36;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var seg = Shapes.Make(PrimitiveType.Cube, v, new Vector3(Mathf.Cos(a) * k.borderRadius, 0.03f, Mathf.Sin(a) * k.borderRadius),
                                      new Vector3(0.9f, 0.05f, 0.25f), banner);
                seg.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            }
        }

        // You can't build inside an independent kingdom's border.
        GridMap.Instance.SetBlockedCircle(k.villagePosition, k.borderRadius, !ruins && !ours);
        if (ours) GridMap.Instance.SetBlockedCircle(k.villagePosition, 4f, true); // their old village still stands

        SetVisible(k, k.discovered || (FogOfWar.Instance != null && FogOfWar.Instance.IsExplored(k.villagePosition)));
    }

    public void Refresh(RivalKingdom k) => CreateVillage(k);

    public void SetVisible(RivalKingdom k, bool visible)
    {
        if (!villages.TryGetValue(k.id, out var go) || go == null) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = visible;
    }

    // ---------- Walkers ----------

    public void SendWalker(RivalKingdom k, WalkerKind kind)
    {
        var seat = BuildingManager.Instance.RoyalSeat;
        if (seat == null || k.villagePosition == Vector3.zero) return;
        var go = new GameObject(kind.ToString());
        go.transform.SetParent(transform, false);
        if (kind == WalkerKind.Cart)
        {
            Shapes.Make(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 0.6f, 1.4f), new Color(0.55f, 0.4f, 0.25f));
            Shapes.Make(PrimitiveType.Cube, go.transform, new Vector3(0f, 1f, 0f), new Vector3(0.8f, 0.3f, 1.2f), new Color(0.9f, 0.85f, 0.7f));
            Shapes.Make(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.6f, 1.3f), new Vector3(0.4f, 0.5f, 0.8f), new Color(0.45f, 0.3f, 0.2f)); // horse
        }
        else
        {
            Shapes.Make(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.5f, 0.8f, 0.5f), kind == WalkerKind.Envoy ? new Color(0.9f, 0.9f, 0.95f) : new Color(0.4f, 0.5f, 0.3f));
            Shapes.Make(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.9f, 0f), new Vector3(0.5f, 0.3f, 0.05f), BuildingVisuals.ClanColor); // little flag
        }
        Vector3 from = seat.DoorPosition;
        float speed = kind == WalkerKind.Cart ? 5f : 4f;
        if (ResourceBank.Instance.Get(ResourceType.Horses) >= 1f) speed *= 1.3f;
        var w = new Walker
        {
            go = go, from = from, to = k.villagePosition, kingdom = k,
            duration = Mathf.Max(3f, (k.villagePosition - from).magnitude / speed),
            returns = kind == WalkerKind.Envoy,
        };
        go.transform.position = from;
        walkers.Add(w);
    }

    void Update()
    {
        for (int i = walkers.Count - 1; i >= 0; i--)
        {
            var w = walkers[i];
            if (w.go == null) { walkers.RemoveAt(i); continue; }
            w.t += Time.deltaTime / w.duration;
            Vector3 a = w.returning ? w.to : w.from;
            Vector3 b = w.returning ? w.from : w.to;
            w.go.transform.position = Vector3.Lerp(a, b, w.t);
            Vector3 dir = b - a;
            if (dir.sqrMagnitude > 0.01f) w.go.transform.rotation = Quaternion.LookRotation(dir.normalized);
            if (w.t >= 1f)
            {
                if (w.returns && !w.returning) { w.returning = true; w.t = 0f; }
                else { Destroy(w.go); walkers.RemoveAt(i); }
            }
        }

        // Walkers out in the world reveal the fog around them.
        if (FogOfWar.Instance != null)
            foreach (var w in walkers) if (w.go != null) FogOfWar.Instance.RevealAround(w.go.transform.position, 5f);
    }
}
