using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>TASK-03D: 16x16 chunk streamer (Chebyshev radius 3 active, cull beyond 4).</summary>
    public sealed class ChunkWorldView
    {
        public const int ChunkSize = 16, ChunksPerAxis = Cfg.N / 16, Radius = 3, KeepRadius = 4;
        public sealed class Chunk
        {
            public int cx, cz;
            public GameObject root;
            public Transform surfaceRoot, decorRoot;
            public Renderer waterR;
            public bool Active;
            public Mesh decorMesh;
            public readonly List<Mesh> surfaceMeshes = new List<Mesh>(8);
            public readonly List<ChunkShimmer> shimmers = new List<ChunkShimmer>(3);
            public readonly List<TreeFadeTarget> trees = new List<TreeFadeTarget>(8);
            public readonly Dictionary<int, GameObject> objViews = new Dictionary<int, GameObject>();
            public readonly Dictionary<int, GameObject> cropViews = new Dictionary<int, GameObject>();
            public readonly Dictionary<int, GameObject> soilViews = new Dictionary<int, GameObject>();
            public readonly byte[] terrainSnap = new byte[ChunkSize * ChunkSize];
            public readonly bool[] wateredSnap = new bool[ChunkSize * ChunkSize];
        }

        WorldView owner;
        WorldGrid grid;
        GameBootstrap game;
        DayNight clock;
        Transform worldRoot;
        int seed;
        readonly Dictionary<int, Chunk> chunks = new Dictionary<int, Chunk>(96);
        readonly List<Chunk> activeChunks = new List<Chunk>(64);
        readonly List<int> destroyScratch = new List<int>(16);
        int lastCx = -1, lastCz = -1;

        public List<Chunk> ActiveChunks { get { return activeChunks; } }
        public int ActiveCount { get { return activeChunks.Count; } }
        public int LoadedCount { get { return chunks.Count; } }
        public int TotalChunkCount { get { return ChunksPerAxis * ChunksPerAxis; } }

        public void Build(WorldView view, WorldGrid g, DayNight c, GameBootstrap bs, Transform root, int worldSeed)
        {
            owner = view; grid = g; clock = c; game = bs; worldRoot = root; seed = worldSeed;
            chunks.Clear(); activeChunks.Clear(); lastCx = lastCz = -1;
        }

        static int Key(int cx, int cz) { return cz * ChunksPerAxis + cx; }

        static void ChunkCoord(Vector3 pos, out int cx, out int cz)
        {
            Vector2Int c = Cfg.CellOf(pos);
            cx = Mathf.Clamp(c.x / ChunkSize, 0, ChunksPerAxis - 1);
            cz = Mathf.Clamp(c.y / ChunkSize, 0, ChunksPerAxis - 1);
        }

        void AddTreeTarget(Chunk c, GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int ri = 0; ri < renderers.Length; ri++)
            {
                Renderer r = renderers[ri];
                Material[] mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    Material m = mats[mi];
                    if (m == null) continue;
                    string sn = m.shader != null ? m.shader.name : "";
                    if (sn == "Filiz/CelCutout" || r.gameObject.name == "Leaves")
                    {
                        Texture2D tex = m.GetTexture("_MainTex") as Texture2D;
                        Color tint = m.HasProperty("_Tint") ? m.GetColor("_Tint") : Color.white;
                        Material fadeMat = ModelKit.GetMat(m.name, tex, true, true, tint);
                        c.trees.Add(new TreeFadeTarget { root = go.transform, canopy = r, matIdx = mi, opaqueMat = m, fadeMat = fadeMat });
                    }
                }
            }
        }

        void RemoveTreeTarget(Chunk c, GameObject go)
        {
            if (go == null) return;
            for (int i = c.trees.Count - 1; i >= 0; i--) if (c.trees[i].root == go.transform) c.trees.RemoveAt(i);
        }

        void BuildChunk(int cx, int cz)
        {
            var c = new Chunk { cx = cx, cz = cz };
            c.root = new GameObject("Chunk_" + cx + "_" + cz);
            c.root.transform.SetParent(worldRoot, false);
            int ix0 = cx * ChunkSize, iz0 = cz * ChunkSize;
            for (int lz = 0; lz < ChunkSize; lz++)
                for (int lx = 0; lx < ChunkSize; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (grid.InBounds(ix, iz)) { int gi = grid.Idx(ix, iz); c.terrainSnap[lz * ChunkSize + lx] = (byte)grid.terrain[gi]; c.wateredSnap[lz * ChunkSize + lx] = grid.watered[gi]; }
                }
            ChunkTerrain.BuildSurface(grid, c.root.transform, cx, cz, seed, c.shimmers, c.surfaceMeshes, out c.surfaceRoot, out c.waterR);
            ChunkTerrain.BuildDecor(grid, c.root.transform, cx, cz, seed, out c.decorRoot, out c.decorMesh);
            BuildBorderTrees(c);
            BuildCellViews(c);
            c.Active = true;
            c.root.SetActive(true);
            chunks[Key(cx, cz)] = c;
            activeChunks.Add(c);
        }

        void BuildBorderTrees(Chunk c)
        {
            int ix0 = c.cx * ChunkSize, iz0 = c.cz * ChunkSize;
            for (int lz = 0; lz < ChunkSize; lz++)
                for (int lx = 0; lx < ChunkSize; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!grid.InBounds(ix, iz) || grid.InPlay(ix, iz)) continue;
                    float r = Cfg.Hash01(ix, iz, seed + 91);
                    if (r > 0.48f) continue;
                    Vector3 cc = Cfg.CellCenter(ix, iz);
                    int ts = ix * 131 + iz * 57 + 11;
                    GameObject t = Props.Create(ObjType.Tree, ts);
                    t.transform.SetParent(c.root.transform, false);
                    t.transform.localPosition = new Vector3(cc.x + (Cfg.Hash01(ix, iz, 3) - 0.5f) * 0.35f, 0f, cc.z + (Cfg.Hash01(ix, iz, 4) - 0.5f) * 0.35f);
                    float sc = 0.95f + Cfg.Hash01(ix, iz, 21) * 0.32f;
                    t.transform.localScale = new Vector3(sc, sc, sc);
                    float dark = 0.62f + Cfg.Hash01(ix, iz, 24) * 0.15f;
                    Color tint = new Color(dark, dark * 1.07f, dark * 1.03f, 1f);
                    foreach (var rr in t.GetComponentsInChildren<Renderer>()) if (rr.gameObject.name != "Shadow") MatLib.Set(rr, tint);
                    if (r < 0.13f)
                    {
                        GameObject rk = Props.Create(ObjType.Rock, ts + 7);
                        rk.transform.SetParent(c.root.transform, false);
                        rk.transform.localPosition = new Vector3(cc.x + 0.15f, 0f, cc.z + 0.2f);
                        rk.transform.localScale = Vector3.one * 0.95f;
                        foreach (var rr in rk.GetComponentsInChildren<Renderer>()) if (rr.gameObject.name != "Shadow") MatLib.Set(rr, new Color(dark, dark * 1.04f, dark, 1f));
                    }
                }
        }

        void BuildCellViews(Chunk c)
        {
            int ix0 = c.cx * ChunkSize, iz0 = c.cz * ChunkSize;
            for (int lz = 0; lz < ChunkSize; lz++)
                for (int lx = 0; lx < ChunkSize; lx++)
                {
                    int ix = ix0 + lx, iz = iz0 + lz;
                    if (!grid.InBounds(ix, iz)) continue;
                    RefreshCellObjects(c, ix, iz);
                }
        }

        int FenceMask(int ix, int iz)
        {
            int m = 0;
            if (grid.InBounds(ix, iz + 1) && grid.obj[grid.Idx(ix, iz + 1)] == ObjType.Fence) m |= 1;
            if (grid.InBounds(ix + 1, iz) && grid.obj[grid.Idx(ix + 1, iz)] == ObjType.Fence) m |= 2;
            if (grid.InBounds(ix, iz - 1) && grid.obj[grid.Idx(ix, iz - 1)] == ObjType.Fence) m |= 4;
            if (grid.InBounds(ix - 1, iz) && grid.obj[grid.Idx(ix - 1, iz)] == ObjType.Fence) m |= 8;
            return m;
        }

        void RefreshCellObjects(Chunk c, int ix, int iz)
        {
            int i = grid.Idx(ix, iz);
            Vector3 cc = Cfg.CellCenter(ix, iz);
            Vector3 pos = new Vector3(cc.x, grid.HeightAt(cc.x, cc.z), cc.z);
            GameObject old;
            if (c.objViews.TryGetValue(i, out old))
            {
                RemoveTreeTarget(c, old);
                if (old != null) { owner.NotifyObjectRemoved(old); DestroyView(old); }
                c.objViews.Remove(i);
            }
            ObjType o = grid.obj[i];
            if (o != ObjType.None)
            {
                int mask = o == ObjType.Fence ? FenceMask(ix, iz) : 0;
                GameObject go = Props.Create(o, ix * 31 + iz * 17 + 5, mask);
                if (go != null)
                {
                    go.transform.SetParent(c.root.transform, false);
                    go.transform.localPosition = pos;
                    c.objViews[i] = go;
                    if (o == ObjType.Tree) AddTreeTarget(c, go);
                    owner.NotifyObjectCreated(go, ix, iz, o);
                }
            }
            if (c.cropViews.TryGetValue(i, out old))
            {
                if (old != null) DestroyView(old);
                c.cropViews.Remove(i);
            }
            if (grid.crop[i] > 0)
            {
                GameObject cg = Props.CreateCrop(grid.crop[i]);
                cg.transform.SetParent(c.root.transform, false);
                cg.transform.localPosition = pos + new Vector3(0f, 0.012f, 0f);
                cg.transform.localScale = Vector3.one * 1.18f;
                c.cropViews[i] = cg;
            }
            if (c.soilViews.TryGetValue(i, out old))
            {
                if (old != null) DestroyView(old);
                c.soilViews.Remove(i);
            }
        }

        static void DestroyView(GameObject go)
        {
            if (go != null) Object.Destroy(go);
        }

        void RebuildDecor(Chunk c)
        {
            ChunkTerrain.ClearDecor(c.decorRoot, ref c.decorMesh);
            ChunkTerrain.BuildDecor(grid, c.root.transform, c.cx, c.cz, seed, out c.decorRoot, out c.decorMesh);
        }

        void RebuildSurface(Chunk c)
        {
            ChunkTerrain.ClearSurface(c.surfaceRoot, c.surfaceMeshes);
            ChunkTerrain.BuildSurface(grid, c.root.transform, c.cx, c.cz, seed, c.shimmers, c.surfaceMeshes, out c.surfaceRoot, out c.waterR);
            RebuildDecor(c);
        }

        public void RefreshCell(int ix, int iz)
        {
            if (!grid.InBounds(ix, iz)) return;
            grid.changes++;
            if (worldRoot == null) return;
            int cx = ix / ChunkSize, cz = iz / ChunkSize;
            Chunk c;
            if (!chunks.TryGetValue(Key(cx, cz), out c) || !c.Active) return;
            int lx = ix - cx * ChunkSize, lz = iz - cz * ChunkSize;
            int gi = grid.Idx(ix, iz);
            byte now = (byte)grid.terrain[gi];
            bool waterNow = grid.watered[gi];
            int si = lz * ChunkSize + lx;
            bool terrChanged = c.terrainSnap[si] != now || c.wateredSnap[si] != waterNow;
            if (terrChanged)
            {
                c.terrainSnap[si] = now;
                c.wateredSnap[si] = waterNow;
                RebuildSurface(c);
            }
            else
            {
                RefreshCellObjects(c, ix, iz);
                RebuildDecor(c);
            }
            RefreshNeighborFences(ix, iz);
        }

        void RefreshNeighborFences(int ix, int iz)
        {
            int[] dx = { 0, 1, 0, -1 }, dz = { 1, 0, -1, 0 };
            for (int k = 0; k < 4; k++)
            {
                int nx = ix + dx[k], nz = iz + dz[k];
                if (!grid.InBounds(nx, nz)) continue;
                if (grid.obj[grid.Idx(nx, nz)] != ObjType.Fence) continue;
                Chunk nc;
                if (chunks.TryGetValue(Key(nx / ChunkSize, nz / ChunkSize), out nc) && nc.Active) RefreshCellObjects(nc, nx, nz);
            }
        }

        public Transform GetCellVisual(int ix, int iz)
        {
            if (!grid.InBounds(ix, iz)) return null;
            Chunk c;
            if (!chunks.TryGetValue(Key(ix / ChunkSize, iz / ChunkSize), out c) || !c.Active) return null;
            int idx = grid.Idx(ix, iz);
            GameObject go;
            if (c.objViews.TryGetValue(idx, out go) && go != null) return go.transform;
            if (c.cropViews.TryGetValue(idx, out go) && go != null) return go.transform;
            return null;
        }

        public bool HasCropVisual(int ix, int iz)
        {
            if (!grid.InBounds(ix, iz)) return false;
            Chunk c;
            if (!chunks.TryGetValue(Key(ix / ChunkSize, iz / ChunkSize), out c) || !c.Active) return false;
            GameObject go;
            return c.cropViews.TryGetValue(grid.Idx(ix, iz), out go) && go != null;
        }

        void SetActive(Chunk c, bool on)
        {
            if (c.Active == on) return;
            c.Active = on;
            if (c.root != null) c.root.SetActive(on);
            if (on) activeChunks.Add(c);
            else activeChunks.Remove(c);
        }

        void DestroyChunk(int key)
        {
            Chunk c;
            if (!chunks.TryGetValue(key, out c)) return;
            chunks.Remove(key);
            if (c.Active) activeChunks.Remove(c);
            foreach (var kv in c.objViews) if (kv.Value != null) owner.NotifyObjectRemoved(kv.Value);
            if (c.root != null) Object.Destroy(c.root);
            for (int i = 0; i < c.surfaceMeshes.Count; i++) if (c.surfaceMeshes[i] != null) Object.Destroy(c.surfaceMeshes[i]);
            if (c.decorMesh != null) Object.Destroy(c.decorMesh);
            c.surfaceMeshes.Clear(); c.decorMesh = null;
        }

        void ApplyCulling(int pcx, int pcz)
        {
            destroyScratch.Clear();
            foreach (var kv in chunks)
            {
                Chunk c = kv.Value;
                int dist = Mathf.Max(Mathf.Abs(c.cx - pcx), Mathf.Abs(c.cz - pcz));
                if (dist > KeepRadius) destroyScratch.Add(kv.Key);
                else if (dist > Radius) SetActive(c, false);
            }
            for (int i = 0; i < destroyScratch.Count; i++) DestroyChunk(destroyScratch[i]);
        }

        bool BuildIfNeeded(int cx, int cz)
        {
            if (cx < 0 || cz < 0 || cx >= ChunksPerAxis || cz >= ChunksPerAxis) return false;
            int key = Key(cx, cz);
            Chunk c;
            if (chunks.TryGetValue(key, out c))
            {
                if (c.Active) return false;
                DestroyChunk(key);
            }
            BuildChunk(cx, cz);
            return true;
        }

        public void EnsureImmediateAround(Vector3 pos)
        {
            if (worldRoot == null || grid == null) return;
            int pcx, pcz; ChunkCoord(pos, out pcx, out pcz);
            lastCx = pcx; lastCz = pcz;
            ApplyCulling(pcx, pcz);
            for (int dz = -Radius; dz <= Radius; dz++)
                for (int dx = -Radius; dx <= Radius; dx++) BuildIfNeeded(pcx + dx, pcz + dz);
        }

        public void Tick(Vector3 pos)
        {
            if (worldRoot == null || grid == null) return;
            int pcx, pcz; ChunkCoord(pos, out pcx, out pcz);
            if (pcx != lastCx || pcz != lastCz)
            {
                lastCx = pcx; lastCz = pcz;
                ApplyCulling(pcx, pcz);
            }
            int built = 0;
            for (int dz = -Radius; dz <= Radius; dz++)
                for (int dx = -Radius; dx <= Radius; dx++)
                    if (BuildIfNeeded(pcx + dx, pcz + dz) && ++built >= 3) return;
        }

        public void RebuildAll(Vector3 pos)
        {
            destroyScratch.Clear();
            foreach (var kv in chunks) destroyScratch.Add(kv.Key);
            for (int i = 0; i < destroyScratch.Count; i++) DestroyChunk(destroyScratch[i]);
            activeChunks.Clear();
            lastCx = lastCz = -1;
            EnsureImmediateAround(pos);
        }

        public void AnimateWater(float now)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(now * 1.7f);
            Color wt = new Color(0.86f + 0.14f * p, 0.92f + 0.08f * p, 1f, 1f);
            for (int ci = 0; ci < activeChunks.Count; ci++)
            {
                Chunk c = activeChunks[ci];
                if (c.waterR != null) MatLib.Set(c.waterR, wt);
                for (int i = 0; i < c.shimmers.Count; i++)
                {
                    ChunkShimmer sh = c.shimmers[i];
                    if (sh.r == null) continue;
                    float ph = now * 1.9f + sh.phase;
                    sh.tr.localPosition = sh.basePos + new Vector3(Mathf.Sin(ph) * 0.28f, 0.004f * Mathf.Sin(ph * 2.2f), Mathf.Cos(ph * 0.7f) * 0.1f);
                    sh.tr.localScale = new Vector3(0.36f + 0.14f * (0.5f + 0.5f * Mathf.Sin(ph * 1.3f)), 0.015f, 0.07f);
                    float a = 0.55f + 0.45f * Mathf.Sin(ph * 1.5f);
                    MatLib.Set(sh.r, Color.black, sh.color * a);
                }
            }
        }
    }
}
