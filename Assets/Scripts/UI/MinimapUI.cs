using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>Cached 128x128 elevation-shaded minimap (downsampled from 256x256) + live dots.</summary>
    public class MinimapUI
    {
        public const int MapSize = 128;
        public bool Ready { get; private set; }
        public Texture2D Texture { get; private set; }

        GameBootstrap game;
        WorldGrid grid;
        Texture2D dotTex;
        Color32[] px;
        int lastChanges = -1;
        readonly List<Vector3> campfires = new List<Vector3>();
        readonly Vector3[] rotBuf = new Vector3[96];

        static readonly Color TreeCol = Cfg.Hex("1f4f2c"), RockCol = Cfg.Hex("9a9f98"), BushCol = Cfg.Hex("3d7d3a");
        static readonly Color CircleCol = Cfg.Hex("e6dfc7"), FenceCol = Cfg.Hex("b8894f"), StructureCol = Cfg.Hex("f2ead8");
        static readonly Color MiniPathCol = Cfg.Hex("d8b071");
        static readonly Color WaterDeep = Cfg.Hex("266a9a"), WaterLight = Cfg.Hex("7ac6ee");

        public void Init(GameBootstrap g)
        {
            game = g;
            grid = g != null ? g.Grid : null;
            Texture = new Texture2D(MapSize, MapSize, TextureFormat.RGBA32, false) { name = "Minimap", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            dotTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            dotTex.SetPixel(0, 0, Color.white);
            dotTex.Apply();
            px = new Color32[MapSize * MapSize];
            Refresh();
            Ready = true;
        }

        public void RefreshIfDirty()
        {
            if (!Ready || game == null) return;
            if (grid != game.Grid) { grid = game.Grid; lastChanges = -1; }
            if (grid == null) return;
            if (grid.changes != lastChanges) Refresh();
        }

        Color CellColor(int ix, int iz)
        {
            int gi = grid.Idx(ix, iz);
            Terrain t = grid.terrain[gi];
            Color c = WorldBiomes.BiomeColor(ix, iz, t);
            if (!grid.InPlay(ix, iz)) return Cfg.Mul(c, 0.42f);
            if (t == Terrain.Water)
            {
                float sh = Mathf.PerlinNoise(ix * 0.55f + 1.3f, iz * 0.55f + 7.2f);
                c = Color.Lerp(WaterDeep, WaterLight, Mathf.Clamp01(sh * 0.85f + 0.18f));
            }
            else if (t == Terrain.Path) c = Color.Lerp(c, MiniPathCol, 0.55f);
            if (WorldBiomes.IsMonolithCell(ix, iz)) c = CircleCol;
            else
            {
                ObjType o = grid.obj[gi];
                if (o == ObjType.Tree) c = TreeCol;
                else if (o == ObjType.Rock) c = RockCol;
                else if (o == ObjType.Bush || o == ObjType.BushPicked) c = BushCol;
                else if (o == ObjType.Fence) c = FenceCol;
                else if (Cfg.IsStructure(o) || o == ObjType.Crate || o == ObjType.Lantern) c = StructureCol;
            }
            // elevation shading: lake bed dark, plateaus bright; ramps slightly highlighted
            int h = grid.height[gi];
            float f = 0.66f + h * 0.125f;
            if (grid.rampDir[gi] != 0) f = 0.95f;
            c = Cfg.Mul(c, f);
            c.a = 1f;
            return c;
        }

        void Refresh()
        {
            if (grid == null || Texture == null) return;
            int n = Cfg.N;
            int step = Mathf.Max(1, n / MapSize);
            campfires.Clear();
            for (int iz = 0; iz < n; iz++)
            {
                for (int ix = 0; ix < n; ix++)
                {
                    int gi = grid.Idx(ix, iz);
                    ObjType o = grid.obj[gi];
                    if (o == ObjType.Campfire && grid.InPlay(ix, iz)) campfires.Add(Cfg.CellCenter(ix, iz));
                }
            }
            for (int my = 0; my < MapSize; my++)
            {
                for (int mx = 0; mx < MapSize; mx++)
                {
                    int sx = mx * n / MapSize, sz = my * n / MapSize;
                    float r = 0f, g = 0f, b = 0f; int cnt = 0;
                    for (int dz = 0; dz < step; dz++)
                        for (int dx = 0; dx < step; dx++)
                        {
                            int ix = Mathf.Min(sx + dx, n - 1), iz = Mathf.Min(sz + dz, n - 1);
                            Color c = CellColor(ix, iz);
                            r += c.r; g += c.g; b += c.b; cnt++;
                        }
                    if (cnt > 0) { r /= cnt; g /= cnt; b /= cnt; }
                    px[my * MapSize + mx] = new Color(r, g, b, 1f);
                }
            }
            Texture.SetPixels32(px);
            Texture.Apply(false, false);
            lastChanges = grid.changes;
        }

        Vector2 Point(Rect map, Vector3 wp)
        {
            float u = (wp.x + Cfg.N * 0.5f) / Cfg.N, v = (wp.z + Cfg.N * 0.5f) / Cfg.N;
            return new Vector2(map.x + Mathf.Clamp01(u) * map.width, map.y + (1f - Mathf.Clamp01(v)) * map.height);
        }

        void Px(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, dotTex);
            GUI.color = old;
        }

        public void DrawContent(Rect map, GameBootstrap g)
        {
            RefreshIfDirty();
            if (!Ready || Texture == null) return;
            Color old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(map, Texture, ScaleMode.StretchToFill, false);

            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5.2f);
            for (int i = 0; i < campfires.Count; i++)
            {
                Vector2 p = Point(map, campfires[i]);
                Px(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), new Color(0.12f, 0.07f, 0.03f, 0.9f));
                Px(new Rect(p.x - 1.8f, p.y - 1.8f, 3.6f, 3.6f), new Color(1f, 0.55f + 0.2f * pulse, 0.16f, 1f));
            }

            if (g != null && g.Shrines != null)
            {
                for (int i = 0; i < g.Shrines.All.Count; i++)
                {
                    ValleyShrine s = g.Shrines.All[i];
                    if (s.used) continue;
                    Vector2 p = Point(map, s.pos);
                    Color sc = s.kind == ShrineKind.LootChest ? new Color(1f, 0.85f, 0.25f, 1f) : new Color(0.35f, 0.92f, 1f, 1f);
                    Px(new Rect(p.x - 3f, p.y - 3f, 6f, 6f), new Color(0.05f, 0.04f, 0.09f, 0.95f));
                    Px(new Rect(p.x - 2f, p.y - 2f, 4f, 4f), sc);
                }
            }

            int rn = g != null && g.Zombies != null ? g.Zombies.CopyAlivePositions(rotBuf) : 0;
            for (int i = 0; i < rn; i++)
            {
                Vector2 p = Point(map, rotBuf[i]);
                Px(new Rect(p.x - 2.2f, p.y - 2.2f, 4.4f, 4.4f), new Color(0.1f, 0.02f, 0.03f, 0.9f));
                Px(new Rect(p.x - 1.4f, p.y - 1.4f, 2.8f, 2.8f), new Color(1f, 0.25f, 0.22f, 1f));
            }

            if (g != null && g.Zombies != null && g.Zombies.HasActiveBoss)
            {
                Vector2 bp = Point(map, g.Zombies.ActiveBossPos);
                Px(new Rect(bp.x - 4.5f, bp.y - 4.5f, 9f, 9f), new Color(0.12f, 0.02f, 0.06f, 0.98f));
                Px(new Rect(bp.x - 3.2f, bp.y - 3.2f, 6.4f, 6.4f), new Color(1f, 0.22f, 0.82f, 1f));
            }

            if (g != null && g.Player != null)
            {
                Vector2 pp = Point(map, g.Player.Pos);
                if (g.Cam != null)
                {
                    Vector3 f = g.Cam.transform.forward; f.y = 0f;
                    if (f.sqrMagnitude > 0.0001f)
                    {
                        f.Normalize();
                        for (int k = 1; k <= 3; k++)
                        {
                            float ds = k * 2.4f;
                            Px(new Rect(pp.x + f.x * ds - 1.1f, pp.y - f.z * ds - 1.1f, 2.2f, 2.2f), new Color(0.72f, 0.95f, 1f, 0.95f));
                        }
                    }
                }
                Px(new Rect(pp.x - 3.6f, pp.y - 3.6f, 7.2f, 7.2f), new Color(0.04f, 0.05f, 0.07f, 0.95f));
                Px(new Rect(pp.x - 2.5f, pp.y - 2.5f, 5f, 5f), new Color(1f, 1f, 0.96f, 1f));
            }
            GUI.color = old;
        }
    }
}
