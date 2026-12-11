// MinimapUI.cs
// ------------------------------------------------------------
// The minimap, bottom-right above the bottom bar (agreed design):
//   * explored land, forests, rocks, your buildings, other kingdoms
//   * your people as dots, a box for what the camera sees
//   * coloured PINGS where alerts happen (red / yellow / blue)
//   * tap or click anywhere on it to jump the camera there
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class MinimapUI : MonoBehaviour
{
    public static MinimapUI Instance { get; private set; }

    const float MapSize = 170f;
    Texture2D tex;
    float rebuildTimer;

    class PingMark { public Vector3 where; public Color color; public float until; }
    readonly List<PingMark> pings = new List<PingMark>();

    void Awake() => Instance = this;

    public void Ping(Vector3 where, Color color)
    {
        pings.Add(new PingMark { where = where, color = color, until = Time.unscaledTime + 6f });
        if (pings.Count > 20) pings.RemoveAt(0);
    }

    void Rebuild()
    {
        var map = GridMap.Instance;
        int n = map.Size;
        if (tex == null || tex.width != n)
        {
            tex = new Texture2D(n, n) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }
        var px = new Color[n * n];
        Color grass = GameClock.Instance.IsWinter ? new Color(0.8f, 0.82f, 0.86f) : new Color(0.35f, 0.55f, 0.28f);
        for (int i = 0; i < px.Length; i++) px[i] = grass;

        foreach (var node in NatureNode.All)
        {
            Vector2Int c = map.WorldToCell(node.transform.position);
            if (!map.IsInside(c)) continue;
            px[c.y * n + c.x] = node.kind == NatureKind.Tree ? new Color(0.15f, 0.35f, 0.15f) : new Color(0.55f, 0.55f, 0.58f);
        }
        foreach (var b in BuildingManager.Instance.All)
        {
            Color col = b.Def.type == BuildingType.Road ? new Color(0.6f, 0.55f, 0.45f) : b.Def.isRoyalSeat ? BuildingVisuals.ClanColor : Color.Lerp(b.Def.color, Color.white, 0.2f);
            for (int x = 0; x < b.Def.size; x++)
                for (int y = 0; y < b.Def.size; y++)
                {
                    int cx = b.Origin.x + x, cy = b.Origin.y + y;
                    if (cx >= 0 && cy >= 0 && cx < n && cy < n) px[cy * n + cx] = col;
                }
        }
        foreach (var k in KingdomManager.Instance.Kingdoms)
        {
            if (!k.discovered || k.villagePosition == Vector3.zero) continue;
            Color col = k.fate == KingdomFate.Collapsed ? Color.gray : k.IsYours ? BuildingVisuals.ClanColor : k.color;
            Vector2Int c = map.WorldToCell(k.villagePosition);
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                {
                    int cx = c.x + x, cy = c.y + y;
                    if (cx >= 0 && cy >= 0 && cx < n && cy < n) px[cy * n + cx] = col;
                }
        }
        // Fog
        var fog = FogOfWar.Instance;
        if (fog != null)
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                    if (!fog.IsExploredCell(x, y)) px[y * n + x] = new Color(0.06f, 0.06f, 0.08f);

        tex.SetPixels(px);
        tex.Apply();
    }

    void OnGUI()
    {
        if (GridMap.Instance == null) return;
        if (TabWindowUI.Instance != null && TabWindowUI.Instance.IsOpen) return;
        if (BuildingPlacer.Instance != null && BuildingPlacer.Instance.IsPlacing) return;

        rebuildTimer -= Time.unscaledDeltaTime;
        if (tex == null || rebuildTimer <= 0f) { Rebuild(); rebuildTimer = 1.5f; }

        UIStyle.Begin();
        bool panelOpen = SelectionManager.Instance.SelectedBuilding != null || SelectionManager.Instance.SelectedVillager != null;
        float x = panelOpen ? UIStyle.Width - 380f - 16f - MapSize - 10f : UIStyle.Width - MapSize - 12f;
        Rect r = new Rect(x, UIStyle.Height - BottomBarUI.BarHeight - MapSize - 12f, MapSize, MapSize);
        UIStyle.DrawPanel(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f));
        GUI.DrawTexture(r, tex);

        var map = GridMap.Instance;
        float half = map.HalfSize;

        // People dots
        Color old = GUI.color;
        GUI.color = new Color(1f, 0.95f, 0.6f);
        foreach (var v in VillagerManager.Instance.All)
        {
            if (!v.gameObject.activeSelf) continue;
            Vector2 p = ToMap(v.transform.position, r, half);
            GUI.DrawTexture(new Rect(p.x - 1f, p.y - 1f, 2f, 2f), Texture2D.whiteTexture);
        }

        // Pings
        pings.RemoveAll(pg => Time.unscaledTime > pg.until);
        foreach (var pg in pings)
        {
            Vector2 p = ToMap(pg.where, r, half);
            float pulse = 4f + Mathf.PingPong(Time.unscaledTime * 12f, 5f);
            GUI.color = pg.color;
            GUI.DrawTexture(new Rect(p.x - pulse / 2f, p.y - pulse / 2f, pulse, pulse), Texture2D.whiteTexture);
        }

        // Camera view
        var cam = Camera.main;
        if (cam != null)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float enter))
            {
                Vector2 p = ToMap(ray.GetPoint(enter), r, half);
                GUI.color = Color.white;
                float s = 14f;
                GUI.DrawTexture(new Rect(p.x - s / 2f, p.y - s / 2f, s, 1f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x - s / 2f, p.y + s / 2f, s, 1f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x - s / 2f, p.y - s / 2f, 1f, s), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x + s / 2f, p.y - s / 2f, 1f, s), Texture2D.whiteTexture);
            }
        }
        GUI.color = old;

        // Tap to jump
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            Vector2 m = Event.current.mousePosition;
            float fx = (m.x - r.x) / r.width, fy = 1f - (m.y - r.y) / r.height;
            Vector3 world = new Vector3(Mathf.Lerp(-half, half, fx), 0f, Mathf.Lerp(-half, half, fy));
            var bc = cam != null ? cam.GetComponent<BirdsEyeCamera>() : null;
            if (bc != null) bc.LookAt(world);
        }
    }

    static Vector2 ToMap(Vector3 world, Rect r, float half)
    {
        float fx = Mathf.InverseLerp(-half, half, world.x);
        float fy = Mathf.InverseLerp(-half, half, world.z);
        return new Vector2(r.x + fx * r.width, r.y + (1f - fy) * r.height);
    }
}
