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

    /// <summary>TASK-03D: 16x16 chunk terrain / cliff / water / decor mesh builders.</summary>
    public static class ChunkTerrain
    {
        public const int Size = 16;
        static Color H(string s) { return Cfg.Hex(s); }
        static readonly Color[] Petals = { H("f6efdc"), H("f6d35e"), H("ef94b0"), H("9fd0f5"), H("f6a85e") };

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

        static void Adopt(GameObject go, List<Mesh> meshes)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) meshes.Add(mf.sharedMesh);
        }

        static Color GroundColor(WorldGrid g, int ix, int iz)
        {
            Vector3 c = Cfg.CellCenter(ix, iz);
            Terrain ter = g.terrain[g.Idx(ix, iz)];
            Color col = WorldBiomes.BiomeColor(ix, iz, ter);
            if (ter == Terrain.Water) col = Cfg.Mul(col, 0.72f);
            else if (ter == Terrain.Tilled) col = Cfg.Mul(col, 0.84f);
            else if (ter == Terrain.Grass)
            {
                float n = Mathf.PerlinNoise(c.x * 0.16f + 40.3f, c.z * 0.16f + 12.7f);
                float n2 = Mathf.PerlinNoise(c.x * 0.55f + 7.1f, c.z * 0.55f + 3.4f);
                float n3 = Cfg.Hash01(ix, iz, 11);
                float dx = c.x - Cfg.CampCenter.x, dz = c.z - Cfg.CampCenter.z;
                float edge = Mathf.Sqrt(dx * dx + dz * dz) + (n - 0.5f) * 1.9f + (n3 - 0.5f) * 0.45f + (n2 - 0.5f) * 0.7f;
                if (edge < 2.75f)
                {
                    float dt = Mathf.Clamp01((2.75f - edge) * 0.85f + (n3 - 0.5f) * 0.5f);
                    col = Color.Lerp(col, Color.Lerp(Cfg.DirtDark, Cfg.DirtLight, n2), dt);
                }
                if (g.rampDir[g.Idx(ix, iz)] != 0) col = Color.Lerp(col, H("a5865a"), 0.35f);
            }
            if (!g.InPlay(ix, iz)) col = Cfg.Mul(col, 0.5f);
            return col;
        }

        public static void BuildSurface(WorldGrid g, Transform parent, int cx, int cz, int seed,
            List<ChunkShimmer> shimmers, List<Mesh> meshes, out Transform surfaceRoot, out Renderer waterR)
        {
            surfaceRoot = new GameObject("Surface").transform;
            surfaceRoot.SetParent(parent, false);
            waterR = null;
            shimmers.Clear();
            var grass = new MeshKit.Builder(); var path = new MeshKit.Builder();
            var cliffStone = new MeshKit.Builder(); var cliffSoil = new MeshKit.Builder();
            var water = new MeshKit.Builder(); var lilies = new MeshKit.Builder();
            int ix0 = cx * Size, iz0 = cz * Size;
            int waterCells = 0;
            for (int lz = 0; lz < Size; lz++)
                for (int lx = 0; lx < Size; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!g.InBounds(ix, iz)) continue;
                    int gi = g.Idx(ix, iz);
                    Terrain ter = g.terrain[gi];
                    float x0 = ix - Cfg.N * 0.5f, x1 = x0 + 1f, z0 = iz - Cfg.N * 0.5f, z1 = z0 + 1f;
                    float y00 = g.CellLocalY(ix, iz, 0f, 0f), y10 = g.CellLocalY(ix, iz, 1f, 0f);
                    float y11 = g.CellLocalY(ix, iz, 1f, 1f), y01 = g.CellLocalY(ix, iz, 0f, 1f);
                    Vector3 p00 = new Vector3(x0, y00, z0), p01 = new Vector3(x0, y01, z1);
                    Vector3 p11 = new Vector3(x1, y11, z1), p10 = new Vector3(x1, y10, z0);
                    Color gc = GroundColor(g, ix, iz);
                    if (ter == Terrain.Path) path.Quad(p00, p01, p11, p10, Vector3.up, gc);
                    else grass.Quad(p00, p01, p11, p10, Vector3.up, gc);
                    // ---- cliff skirts on sides where a neighbour is higher
                    for (int side = 0; side < 4; side++)
                    {
                        int nx = ix + (side == 0 ? 1 : side == 1 ? -1 : 0);
                        int nz = iz + (side == 2 ? 1 : side == 3 ? -1 : 0);
                        if (!g.InBounds(nx, nz)) continue;
                        float a0, a1, b0, b1;
                        Vector3 q0, q1, q2, q3, nrm;
                        if (side == 0) // +X edge, normal -X
                        {
                            a0 = y10; a1 = y11;
                            b0 = g.CellLocalY(nx, nz, 0f, 0f); b1 = g.CellLocalY(nx, nz, 0f, 1f);
                            if (b0 <= a0 + 0.001f && b1 <= a1 + 0.001f) continue;
                            float t0 = Mathf.Max(a0, b0), t1 = Mathf.Max(a1, b1);
                            q0 = new Vector3(x1, a0, z0); q1 = new Vector3(x1, a1, z1); q2 = new Vector3(x1, t1, z1); q3 = new Vector3(x1, t0, z0); nrm = Vector3.left;
                        }
                        else if (side == 1) // -X edge, normal +X
                        {
                            a0 = y00; a1 = y01;
                            b0 = g.CellLocalY(nx, nz, 1f, 0f); b1 = g.CellLocalY(nx, nz, 1f, 1f);
                            if (b0 <= a0 + 0.001f && b1 <= a1 + 0.001f) continue;
                            float t0 = Mathf.Max(a0, b0), t1 = Mathf.Max(a1, b1);
                            q0 = new Vector3(x0, a1, z1); q1 = new Vector3(x0, a0, z0); q2 = new Vector3(x0, t0, z0); q3 = new Vector3(x0, t1, z1); nrm = Vector3.right;
                        }
                        else if (side == 2) // +Z edge, normal -Z
                        {
                            a0 = y01; a1 = y11;
                            b0 = g.CellLocalY(nx, nz, 0f, 0f); b1 = g.CellLocalY(nx, nz, 1f, 0f);
                            if (b0 <= a0 + 0.001f && b1 <= a1 + 0.001f) continue;
                            float t0 = Mathf.Max(a0, b0), t1 = Mathf.Max(a1, b1);
                            q0 = new Vector3(x1, a1, z1); q1 = new Vector3(x0, a0, z1); q2 = new Vector3(x0, t0, z1); q3 = new Vector3(x1, t1, z1); nrm = Vector3.back;
                        }
                        else // -Z edge, normal +Z
                        {
                            a0 = y00; a1 = y10;
                            b0 = g.CellLocalY(nx, nz, 0f, 1f); b1 = g.CellLocalY(nx, nz, 1f, 1f);
                            if (b0 <= a0 + 0.001f && b1 <= a1 + 0.001f) continue;
                            float t0 = Mathf.Max(a0, b0), t1 = Mathf.Max(a1, b1);
                            q0 = new Vector3(x0, a0, z0); q1 = new Vector3(x1, a1, z0); q2 = new Vector3(x1, t1, z0); q3 = new Vector3(x0, t0, z0); nrm = Vector3.forward;
                        }
                        float n = Cfg.Hash01(nx, nz, seed + 77);
                        bool stone = WorldBiomes.BiomeAt(nx, nz) == Biome.Highland;
                        Color cc = stone ? Color.Lerp(H("565a56"), H("8e9288"), n) : Color.Lerp(H("463426"), H("7a5c3e"), n);
                        var cb = stone ? cliffStone : cliffSoil;
                        cb.Quad(q0, q1, q2, q3, nrm, cc);
                        cb.Quad(q3, q2, q1, q0, nrm, cc);
                    }
                    if (ter == Terrain.Water)
                    {
                        waterCells++;
                        float wn = Mathf.PerlinNoise(p00.x * 0.42f + 9.2f, p00.z * 0.42f + 2.8f);
                        Color wc = Color.Lerp(H("2f73a2"), H("58a9d4"), wn);
                        water.Quad(new Vector3(x0, Cfg.WaterY, z0), new Vector3(x0, Cfg.WaterY, z1),
                            new Vector3(x1, Cfg.WaterY, z1), new Vector3(x1, Cfg.WaterY, z0), Vector3.up, wc);
                        float h = Cfg.Hash01(ix, iz, seed + 700);
                        if (h < 0.10f)
                        {
                            float ox = (Cfg.Hash01(ix, iz, seed + 701) - 0.5f) * 0.4f;
                            float oz = (Cfg.Hash01(ix, iz, seed + 702) - 0.5f) * 0.4f;
                            float sz = 0.22f + Cfg.Hash01(ix, iz, seed + 703) * 0.12f;
                            Vector3 lp = new Vector3(p00.x + 0.5f + ox, Cfg.WaterY + 0.025f, p00.z + 0.5f + oz);
                            lilies.QuadY(lp, sz, sz, Color.Lerp(H("3f8245"), H("6cb35a"), h * 8f));
                            if (h < 0.03f) lilies.QuadY(lp + new Vector3(0.04f, 0.006f, 0f), 0.09f, 0.09f, H("f4b6cf"));
                        }
                        float r = Cfg.Hash01(ix, iz, seed + 411);
                        if (r < 0.06f && shimmers.Count < 3)
                        {
                            Color sc = Color.Lerp(H("9fe0ff"), H("f2fbff"), Cfg.Hash01(ix, iz, seed + 517));
                            Vector3 pos = new Vector3(p00.x + 0.5f, Cfg.WaterY + 0.035f, p00.z + 0.5f);
                            GameObject ws = MeshKit.BoxObject("ws", surfaceRoot, pos, new Vector3(0.46f, 0.015f, 0.07f), Color.black, Cfg.Hash01(ix, iz, seed + 611) * 40f, sc, false, MatLib.Unlit);
                            shimmers.Add(new ChunkShimmer { tr = ws.transform, r = ws.GetComponent<Renderer>(), basePos = pos, color = sc, phase = Cfg.Hash01(ix, iz, seed + 809) * 6.28f });
                        }
                    }
                }
            AddMesh(surfaceRoot, "Ground", grass, MatLib.OpaqueGrass, meshes);
            AddMesh(surfaceRoot, "Paths", path, MatLib.OpaqueSoil, meshes);
            AddMesh(surfaceRoot, "CliffStone", cliffStone, MatLib.OpaqueStone, meshes);
            AddMesh(surfaceRoot, "CliffSoil", cliffSoil, MatLib.OpaqueSoil, meshes);
            if (waterCells > 0)
            {
                GameObject w = AddMesh(surfaceRoot, "Water", water, MatLib.OpaqueWater, meshes);
                waterR = w != null ? w.GetComponent<Renderer>() : null;
            }
            AddMesh(surfaceRoot, "Lilies", lilies, MatLib.OpaqueFoliage, meshes);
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
            var b = new MeshKit.Builder();
            int ix0 = cx * Size, iz0 = cz * Size;
            for (int lz = 0; lz < Size; lz++)
                for (int lx = 0; lx < Size; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!g.InPlay(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    if (g.terrain[i] != Terrain.Grass || g.obj[i] != ObjType.None || g.crop[i] > 0 || g.rampDir[i] != 0) continue;
                    if (WorldBiomes.IsMonolithCell(ix, iz)) continue;
                    Biome bio = WorldBiomes.BiomeAt(ix, iz);
                    Vector3 c0 = Cfg.CellCenter(ix, iz);
                    float dxc = c0.x - Cfg.CampCenter.x, dzc = c0.z - Cfg.CampCenter.z, dc = Mathf.Sqrt(dxc * dxc + dzc * dzc);
                    float r = Cfg.Hash01(ix, iz, seed + 201);
                    float density = dc < 4.6f ? 0.20f : bio == Biome.Wildflower ? 0.34f : bio == Biome.PineGrove ? 0.20f : bio == Biome.Highland ? 0.13f : bio == Biome.Pond ? 0.22f : 0.21f;
                    if (r > density) continue;
                    float rr = Cfg.Hash01(ix, iz, seed + 307);
                    float ox = (Cfg.Hash01(ix, iz, 7) - 0.5f) * 0.66f, oz = (Cfg.Hash01(ix, iz, 8) - 0.5f) * 0.66f;
                    Vector3 c = new Vector3(c0.x + ox, g.HeightAt(c0.x, c0.z), c0.z + oz);
                    float yaw = Cfg.Hash01(ix, iz, 17) * 360f;
                    bool shore = bio == Biome.Pond && WorldBiomes.IsShore(ix, iz);
                    if (shore && rr < 0.58f)
                    {
                        int nr = 2 + (int)(Cfg.Hash01(ix, iz, 16) * 2f);
                        for (int k = 0; k < nr; k++)
                        {
                            float rx = (k - 0.5f) * 0.09f + (Cfg.Hash01(ix, iz, 70 + k) - 0.5f) * 0.12f;
                            float rz = (Cfg.Hash01(ix, iz, 76 + k) - 0.5f) * 0.22f;
                            float rh = 0.38f + Cfg.Hash01(ix, iz, 80 + k) * 0.34f;
                            b.Box(c + new Vector3(rx, rh * 0.5f, rz), new Vector3(0.045f, rh, 0.045f), (k % 2 == 0) ? H("5f9a54") : H("8a9a55"), k * 17f + yaw);
                            if (k == 0) b.Box(c + new Vector3(rx, rh + 0.02f, rz), new Vector3(0.09f, 0.13f, 0.09f), H("7a5a3a"), 20f + yaw);
                        }
                    }
                    else if (dc < 2.9f)
                    {
                        b.Box(c + new Vector3(0f, 0.03f, 0f), new Vector3(0.12f, 0.06f, 0.1f), (rr < 0.5f) ? H("9a8f80") : H("7d838c"), rr * 90f + yaw);
                        b.Box(c + new Vector3(0.1f, 0.02f, 0.06f), new Vector3(0.07f, 0.04f, 0.06f), H("b0a695"), rr * 40f + yaw);
                    }
                    else if (rr < (bio == Biome.PineGrove ? 0.28f : 0.09f))
                    {
                        Color cap = (rr < 0.12f) ? H("d95a4a") : H("c98a4a");
                        b.Box(c + new Vector3(0f, 0.07f, 0f), new Vector3(0.07f, 0.14f, 0.07f), H("f0e6d0"), yaw);
                        b.Box(c + new Vector3(0f, 0.16f, 0f), new Vector3(0.2f, 0.09f, 0.2f), cap, 15f + yaw);
                        b.Box(c + new Vector3(0f, 0.21f, 0f), new Vector3(0.12f, 0.03f, 0.12f), Cfg.Mul(cap, 1.25f), 15f + yaw);
                    }
                    else if (rr < (bio == Biome.Wildflower ? 0.78f : bio == Biome.Highland ? 0.24f : 0.38f))
                    {
                        int nf = 1 + (int)(Cfg.Hash01(ix, iz, 14) * 3f);
                        for (int k = 0; k < nf; k++)
                        {
                            float fx = (k == 0 ? 0f : (k == 1 ? 0.18f : -0.16f));
                            float fz = (k == 0 ? 0f : (k == 1 ? -0.1f : 0.14f));
                            Color pc = Petals[(int)(Cfg.Hash01(ix, iz, 30 + k) * Petals.Length) % Petals.Length];
                            float hgt = 0.16f + Cfg.Hash01(ix, iz, 40 + k) * 0.1f;
                            b.Box(c + new Vector3(fx, hgt * 0.5f, fz), new Vector3(0.035f, hgt, 0.035f), H("4a8a3f"), yaw);
                            b.Box(c + new Vector3(fx, hgt + 0.04f, fz), new Vector3(0.12f, 0.08f, 0.12f), pc, 25f + k * 20f + yaw);
                            b.Box(c + new Vector3(fx, hgt + 0.085f, fz), new Vector3(0.055f, 0.04f, 0.055f), H("ffd95e"), yaw);
                        }
                    }
                    else
                    {
                        int nb = 3 + (int)(Cfg.Hash01(ix, iz, 15) * 3f);
                        for (int k = 0; k < nb; k++)
                        {
                            float a = k * 2.1f + Cfg.Hash01(ix, iz, 50 + k) * 0.8f;
                            float bx = Mathf.Cos(a) * 0.09f, bz = Mathf.Sin(a) * 0.09f;
                            float hgt = 0.15f + Cfg.Hash01(ix, iz, 60 + k) * 0.16f;
                            b.Box(c + new Vector3(bx, hgt * 0.5f, bz), new Vector3(0.05f, hgt, 0.05f), (k % 2 == 0) ? H("5c9a48") : H("4a8840"), k * 33f + yaw);
                        }
                    }
                }
            if (b.IsEmpty) return;
            mesh = b.Build("Decor");
            MeshKit.MeshObject("DecorMesh", decorRoot, mesh, Vector3.zero, MatLib.OpaqueFoliage);
        }
    }
}
