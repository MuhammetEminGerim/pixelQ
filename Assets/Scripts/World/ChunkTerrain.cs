using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public sealed class ChunkShimmer
    {
        public Transform tr;
        public Renderer r;
        public Vector3 basePos;
        public Color color;
        public float phase;
    }

    /// <summary>TASK-04A: 16x16 organic 2D ground / auto-tile overlay / sprite decor builders.</summary>
    public static class ChunkTerrain
    {
        public const int Size = 16;
        static Color H(string s) { return Cfg.Hex(s); }

        static void DestroyRoot(Transform t)
        {
            if (t != null) Object.Destroy(t.gameObject);
        }

        public static void ClearSurface(Transform root, List<Mesh> meshes)
        {
            if (root != null) DestroyRoot(root);
            if (meshes != null)
            {
                for (int i = 0; i < meshes.Count; i++) if (meshes[i] != null) Object.Destroy(meshes[i]);
                meshes.Clear();
            }
        }

        static Rect CellRect(int col, int row, int cols, int rows)
        {
            float insetU = 0.5f / (cols * 32f) + 0.001f;
            float insetV = 0.5f / (rows * 32f) + 0.001f;
            return new Rect(col / (float)cols + insetU, 1f - (row + 1) / (float)rows + insetV, 1f / cols - insetU * 2f, 1f / rows - insetV * 2f);
        }

        static Color GroundTint(WorldGrid g, int ix, int iz, int seed)
        {
            Vector3 c = Cfg.CellCenter(ix, iz);
            float n = Mathf.PerlinNoise(c.x * 0.09f + 13.1f, c.z * 0.09f + 51.7f);
            float b = Mathf.Lerp(0.95f, 1.03f, n);
            Biome bio = WorldBiomes.BiomeAt(ix, iz);
            Color hue;
            switch (bio)
            {
                case Biome.PineGrove: hue = new Color(0.92f, 0.99f, 0.93f); break;
                case Biome.Highland: hue = new Color(0.99f, 0.98f, 0.93f); break;
                case Biome.Wildflower: hue = new Color(1.03f, 1.02f, 0.94f); break;
                default: hue = new Color(1.00f, 1.00f, 0.95f); break;
            }
            Color col = new Color(hue.r * b, hue.g * b, hue.b * b, 1f);
            if (!g.InPlay(ix, iz)) col = Cfg.Mul(col, 0.52f);
            return col;
        }

        static int GrassTile(int ix, int iz, Biome bio, int seed)
        {
            switch (bio)
            {
                case Biome.PineGrove: return 1;
                case Biome.Wildflower: return 2;
                case Biome.Highland: return 3;
                default: return 0;
            }
        }

        static bool Same(WorldGrid g, int ix, int iz, Terrain t)
        {
            if (!g.InBounds(ix, iz)) return false;
            return g.terrain[g.Idx(ix, iz)] == t;
        }

        // Dual-grid 4-corner mask: SW=1, SE=2, NE=4, NW=8 (sheet 4x4, 32px rounded tiles).
        static int CornerMask(WorldGrid g, int vx, int vz, Terrain t)
        {
            int m = 0;
            if (Same(g, vx - 1, vz - 1, t)) m |= 1;
            if (Same(g, vx, vz - 1, t)) m |= 2;
            if (Same(g, vx, vz, t)) m |= 4;
            if (Same(g, vx - 1, vz, t)) m |= 8;
            return m;
        }

        public static void BuildSurface(WorldGrid g, Transform parent, int cx, int cz, int seed,
            List<ChunkShimmer> shimmers, List<Mesh> meshes, out Transform surfaceRoot, out Renderer waterR)
        {
            surfaceRoot = new GameObject("Surface").transform;
            surfaceRoot.SetParent(parent, false);
            waterR = null;
            shimmers.Clear();
            var ground = new MeshKit.Builder();
            var path = new MeshKit.Builder();
            var water = new MeshKit.Builder();
            var soil = new MeshKit.Builder();
            int ix0 = cx * Size, iz0 = cz * Size;
            int waterCells = 0;
            for (int lz = 0; lz < Size; lz++)
                for (int lx = 0; lx < Size; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!g.InBounds(ix, iz)) continue;
                    int gi = g.Idx(ix, iz);
                    Terrain ter = g.terrain[gi];
                    Biome bio = WorldBiomes.BiomeAt(ix, iz);
                    float x = ix - Cfg.N * 0.5f + 0.5f, z = iz - Cfg.N * 0.5f + 0.5f;
                    Vector3 center = new Vector3(x, 0f, z);
                    int tile = GrassTile(ix, iz, bio, seed);
                    ground.QuadY_UV(center, 1f, 1f, CellRect(tile, 0, 4, 2), GroundTint(g, ix, iz, seed));

                    if (ter == Terrain.Water)
                    {
                        waterCells++;
                        float r = Cfg.Hash01(ix, iz, seed + 411);
                        if (r < 0.045f && shimmers.Count < 3)
                        {
                            Color sc = Color.Lerp(H("9fe0ff"), H("f2fbff"), Cfg.Hash01(ix, iz, seed + 517));
                            Vector3 pos = new Vector3(x, 0.035f, z);
                            GameObject ws = MeshKit.MeshObject("ws", surfaceRoot, MeshKit.Quad, pos, MatLib.Unlit, Color.black, sc, false);
                            ws.transform.localScale = new Vector3(0.46f, 0.015f, 0.07f);
                            ws.transform.localRotation = Quaternion.Euler(0f, Cfg.Hash01(ix, iz, seed + 611) * 180f, 0f);
                            shimmers.Add(new ChunkShimmer { tr = ws.transform, r = ws.GetComponent<Renderer>(), basePos = pos, color = sc, phase = Cfg.Hash01(ix, iz, seed + 809) * 6.28f });
                        }
                    }
                    else if (ter == Terrain.Tilled)
                    {
                        Color soilCol = g.watered[gi] ? H("452b1a") : H("7d5533");
                        Color rimCol = g.watered[gi] ? H("593a24") : H("916742");
                        LowPolyMesh.BevelBox(soil, new Vector3(x, 0.032f, z), new Vector3(0.94f, 0.064f, 0.94f), 0.045f, soilCol);
                        for (int fz = -1; fz <= 1; fz++)
                            LowPolyMesh.BevelBox(soil, new Vector3(x, 0.072f, z + fz * 0.24f), new Vector3(0.80f, 0.024f, 0.13f), 0.015f, rimCol);
                    }
                }
            // Dual-grid overlays: every chunk owns half-open vertex range so curved tiles never overlap.
            int vxStart = ix0 == 0 ? 0 : ix0 + 1;
            int vzStart = iz0 == 0 ? 0 : iz0 + 1;
            for (int vz = vzStart; vz <= iz0 + Size; vz++)
                for (int vx = vxStart; vx <= ix0 + Size; vx++)
                {
                    float vpx = vx - Cfg.N * 0.5f, vpz = vz - Cfg.N * 0.5f;
                    int pm = CornerMask(g, vx, vz, Terrain.Path);
                    if (pm != 0) path.QuadY_UV(new Vector3(vpx, 0.006f, vpz), 1f, 1f, CellRect(pm & 3, pm >> 2, 4, 4), Color.white);
                    int wm = CornerMask(g, vx, vz, Terrain.Water);
                    if (wm != 0) water.QuadY_UV(new Vector3(vpx, 0.008f, vpz), 1f, 1f, CellRect(wm & 3, wm >> 2, 4, 4), Color.white);
                }
            AddMesh(surfaceRoot, "Ground", ground, MatLib.SpriteLit(PixelSprites.Tiles), meshes);
            AddMesh(surfaceRoot, "Paths", path, MatLib.SpriteBlend(PixelSprites.PathAuto), meshes);
            if (waterCells > 0)
            {
                GameObject w = AddMesh(surfaceRoot, "Water", water, MatLib.SpriteBlend(PixelSprites.WaterAuto), meshes);
                waterR = w != null ? w.GetComponent<Renderer>() : null;
            }
            AddMesh(surfaceRoot, "TilledSoil", soil, MatLib.OpaqueSoil, meshes);
        }

        static GameObject AddMesh(Transform parent, string name, MeshKit.Builder b, Material mat, List<Mesh> meshes)
        {
            if (b.IsEmpty) return null;
            Mesh m = b.Build(name);
            meshes.Add(m);
            return MeshKit.MeshObject(name, parent, m, Vector3.zero, mat);
        }

        public static void ClearDecor(Transform root, ref Mesh mesh)
        {
            if (root != null) DestroyRoot(root);
            if (mesh != null) Object.Destroy(mesh);
            mesh = null;
        }

        public static void BuildDecor(WorldGrid g, Transform parent, int cx, int cz, int seed, out Transform decorRoot, out Mesh mesh)
        {
            decorRoot = new GameObject("Decor").transform;
            decorRoot.SetParent(parent, false);
            mesh = null;
            int ix0 = cx * Size, iz0 = cz * Size;
            for (int lz = 0; lz < Size; lz++)
                for (int lx = 0; lx < Size; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!g.InPlay(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    if (WorldBiomes.IsMonolithCell(ix, iz)) continue;
                    Terrain ter = g.terrain[i];
                    Vector3 c0 = Cfg.CellCenter(ix, iz);
                    if (ter == Terrain.Water)
                    {
                        if (Cfg.Hash01(ix, iz, seed + 703) < 0.085f)
                        {
                            float lx2 = (Cfg.Hash01(ix, iz, seed + 701) - 0.5f) * 0.45f;
                            float lz2 = (Cfg.Hash01(ix, iz, seed + 702) - 0.5f) * 0.45f;
                            float sz = 0.78f;
                            GameObject lily = PixelSprites.CreateFlatCard("Lily", decorRoot, PixelSprites.Nature, 3, 1, 4, 2, sz * 1.35f, sz * 1.15f,
                                true, Cfg.Hash01(ix, iz, seed + 705) * 360f);
                            lily.transform.localPosition = new Vector3(c0.x + lx2, 0.022f, c0.z + lz2);
                        }
                        continue;
                    }
                    if (ter != Terrain.Grass || g.obj[i] != ObjType.None || g.crop[i] > 0) continue;
                    Biome bio = WorldBiomes.BiomeAt(ix, iz);
                    float dxc = c0.x - Cfg.CampCenter.x, dzc = c0.z - Cfg.CampCenter.z, dc = Mathf.Sqrt(dxc * dxc + dzc * dzc);
                    float r = Cfg.Hash01(ix, iz, seed + 201);
                    float density = dc < 4.6f ? 0.25f : bio == Biome.Wildflower ? 0.36f : bio == Biome.PineGrove ? 0.22f
                        : bio == Biome.Highland ? 0.14f : bio == Biome.Pond ? 0.26f : 0.24f;
                    density *= 1.25f;
                    if (r > density) continue;
                    float rr = Cfg.Hash01(ix, iz, seed + 307);
                    float ox = (Cfg.Hash01(ix, iz, 7) - 0.5f) * 0.66f, oz = (Cfg.Hash01(ix, iz, 8) - 0.5f) * 0.66f;
                    Vector3 c = new Vector3(c0.x + ox, 0f, c0.z + oz);
                    bool shore = bio == Biome.Pond && WorldBiomes.IsShore(ix, iz);
                    if (shore && rr < 0.64f)
                    {
                        int nr = 1 + (int)(Cfg.Hash01(ix, iz, 16) * 2f);
                        for (int k = 0; k < nr; k++)
                        {
                            float rx = (Cfg.Hash01(ix, iz, 70 + k) - 0.5f) * 0.32f;
                            float rz = (Cfg.Hash01(ix, iz, 76 + k) - 0.5f) * 0.22f;
                            GameObject reeds = PixelSprites.CreateCard("Reeds", decorRoot, PixelSprites.Nature, 2, 1, 4, 2, 0.98f, 0.98f, true, false, 1f, false);
                            reeds.transform.localPosition = c + new Vector3(rx, 0f, rz);
                        }
                    }
                    else if (dc < 2.9f)
                    {
                        GameObject peb = PixelSprites.CreateCard("Pebbles", decorRoot, PixelSprites.Nature, 1, 1, 4, 2, 0.44f, 0.38f, true, false, 1f, false);
                        peb.transform.localPosition = c + new Vector3(0f, 0.002f, 0f);
                    }
                    else if (rr < (bio == Biome.PineGrove ? 0.28f : 0.09f))
                    {
                        bool red = rr < 0.12f;
                        GameObject mus = PixelSprites.CreateCard("Mushroom", decorRoot, PixelSprites.Decor, red ? 3 : 0, red ? 0 : 1, 4, 2, 0.44f, 0.44f, true, false, 1f, false);
                        mus.transform.localPosition = c;
                    }
                    else if (rr < (bio == Biome.Wildflower ? 0.78f : bio == Biome.Highland ? 0.24f : 0.40f))
                    {
                        int nf = 1 + (int)(Cfg.Hash01(ix, iz, 14) * 2f);
                        for (int k = 0; k < nf; k++)
                        {
                            int fcol = (int)(Cfg.Hash01(ix, iz, 30 + k) * 3f) % 3;
                            float fx = k == 0 ? 0f : 0.18f;
                            float fz = k == 0 ? 0f : -0.14f;
                            GameObject fl = PixelSprites.CreateCard("Flower", decorRoot, PixelSprites.Decor, fcol, 0, 4, 2, 0.48f, 0.48f, true, false, 1f, false);
                            fl.transform.localPosition = c + new Vector3(fx, 0.001f, fz);
                        }
                    }
                    else
                    {
                        int nb = 2 + (int)(Cfg.Hash01(ix, iz, 15) * 2f);
                        for (int k = 0; k < nb; k++)
                        {
                            int tcol = 1 + (k % 3);
                            float bx = k == 0 ? 0f : (Cfg.Hash01(ix, iz, 50 + k) - 0.5f) * 0.32f;
                            float bz = k == 0 ? 0f : (Cfg.Hash01(ix, iz, 56 + k) - 0.5f) * 0.32f;
                            GameObject tf = PixelSprites.CreateCard("Tuft", decorRoot, PixelSprites.Decor, tcol, 1, 4, 2, 0.44f, 0.44f, true, false, 1f, false);
                            tf.transform.localPosition = c + new Vector3(bx, 0f, bz);
                        }
                    }
                }
        }
    }
}
