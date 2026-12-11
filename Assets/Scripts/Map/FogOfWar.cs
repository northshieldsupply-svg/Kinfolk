// FogOfWar.cs
// ------------------------------------------------------------
// The world starts dark except around your village. Land gets explored
// (and stays explored) wherever your people, buildings, envoys and scouts
// go. Watchtowers see much further. Trees, rocks and rival villages in
// unexplored land are hidden, and finding a rival village "discovers"
// that kingdom for diplomacy.
//
// It works by darkening pixels of the ground texture (one pixel per tile).
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class FogOfWar : MonoBehaviour
{
    public static FogOfWar Instance { get; private set; }

    bool[,] explored;
    Color[] basePixels;
    Texture2D tex;
    int size;
    bool dirty;
    float timer;

    // Trees/rocks waiting to be revealed, by cell.
    readonly Dictionary<int, List<Renderer>> hiddenNature = new Dictionary<int, List<Renderer>>();

    static readonly Color FogTint = new Color(0.12f, 0.12f, 0.14f);

    void Awake() => Instance = this;

    public void Build(bool[] savedExplored)
    {
        var map = GridMap.Instance;
        size = map.Size;
        tex = map.GroundTexture;
        explored = new bool[size, size];
        basePixels = tex.GetPixels();

        if (savedExplored != null && savedExplored.Length == size * size)
            for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) explored[x, y] = savedExplored[y * size + x];

        // Hide nature in unexplored cells.
        foreach (var node in NatureNode.All)
        {
            Vector2Int c = map.WorldToCell(node.transform.position);
            if (!map.IsInside(c) || explored[c.x, c.y]) continue;
            int key = c.y * size + c.x;
            if (!hiddenNature.TryGetValue(key, out var list)) { list = new List<Renderer>(); hiddenNature[key] = list; }
            foreach (var r in node.GetComponentsInChildren<Renderer>()) { r.enabled = false; list.Add(r); }
        }

        RevealAround(Vector3.zero, 16f);
        ApplyAll();
    }

    public bool IsExplored(Vector3 world)
    {
        if (explored == null) return true;
        Vector2Int c = GridMap.Instance.WorldToCell(world);
        return GridMap.Instance.IsInside(c) && explored[c.x, c.y];
    }

    public bool IsExploredCell(int x, int y) => explored == null || explored[x, y];

    public bool[] Save()
    {
        var flat = new bool[size * size];
        for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) flat[y * size + x] = explored[x, y];
        return flat;
    }

    public void RevealAround(Vector3 world, float radius)
    {
        if (explored == null) return;
        var map = GridMap.Instance;
        Vector2Int c = map.WorldToCell(world);
        int r = Mathf.CeilToInt(radius);
        for (int x = c.x - r; x <= c.x + r; x++)
        {
            if (x < 0 || x >= size) continue;
            for (int y = c.y - r; y <= c.y + r; y++)
            {
                if (y < 0 || y >= size || explored[x, y]) continue;
                if ((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) > r * r) continue;
                explored[x, y] = true;
                tex.SetPixel(x, y, basePixels[y * size + x]);
                dirty = true;
                int key = y * size + x;
                if (hiddenNature.TryGetValue(key, out var list))
                {
                    foreach (var rend in list) if (rend != null) rend.enabled = true;
                    hiddenNature.Remove(key);
                }
            }
        }
    }

    void ApplyAll()
    {
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                tex.SetPixel(x, y, explored[x, y] ? basePixels[y * size + x] : basePixels[y * size + x] * FogTint);
        tex.Apply();
        dirty = false;
    }

    void Update()
    {
        if (explored == null) return;
        timer += Time.deltaTime;
        if (timer < 0.5f) return;
        timer = 0f;

        foreach (var v in VillagerManager.Instance.All)
            if (v.gameObject.activeSelf) RevealAround(v.transform.position, v.IsScouting ? 9f : 5f);
        foreach (var b in BuildingManager.Instance.All)
        {
            if (!b.IsComplete) continue;
            float r = b.Def.type == BuildingType.Watchtower ? 18f + 4f * b.Level : b.Def.isRoyalSeat ? 16f + 2f * b.Level : 7f;
            RevealAround(b.Center, r);
        }

        // Found a rival village?
        foreach (var k in KingdomManager.Instance.Kingdoms)
        {
            if (k.discovered || k.villagePosition == Vector3.zero) continue;
            if (IsExplored(k.villagePosition))
            {
                KingdomManager.Instance.Discover(k);
                if (RivalMap.Instance != null) RivalMap.Instance.SetVisible(k, true);
            }
        }

        if (dirty) { tex.Apply(); dirty = false; }
    }
}
