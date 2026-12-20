using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class CaveOreNode
    {
        public string itemId;
        public int spriteCol;
        public int maxHp;
        public int hp;
        public bool bonusFossil;
        public Vector3 pos;
        public GameObject visual;
        public Renderer spriteR;
        public float flashTimer;
    }

    public class ValleyChest
    {
        public string id;
        public string relicId;
        public int goldReward;
        public Vector2Int cell;
        public Vector3 pos;
        public bool opened;
        public GameObject visual;
        public Renderer spriteR;
    }

    /// <summary>LIFE-04: Explorable Crystal Cave (chill ore & crystal mining) + 4 hidden valley treasure chests.</summary>
    public class CaveSystem
    {
        public static readonly Vector3 CaveOrigin = new Vector3(420f, 0f, 420f);
        public const float HalfW = 8.4f;
        public const float HalfD = 6.2f;

        GameBootstrap g;
        Transform caveRoot, chestsRoot;
        public bool InCave { get; private set; }
        public Vector2Int CaveCell { get; private set; }
        public Vector3 ExitPos { get; private set; }
        public Vector3 ValleyReturnPos { get; private set; }
        public int TotalMined { get; private set; }

        public readonly List<CaveOreNode> Ores = new List<CaveOreNode>(16);
        public readonly List<ValleyChest> Chests = new List<ValleyChest>(4);
        readonly HashSet<string> openedIds = new HashSet<string>();

        static readonly Color ValleyBg = Cfg.Hex("293d1f");
        static readonly Color CaveBg = Cfg.Hex("141222");

        public void Init(GameBootstrap game)
        {
            g = game;
            CaveCell = new Vector2Int(WorldBiomes.CircleCenterCell.x, WorldBiomes.CircleCenterCell.y + 8);
            ValleyReturnPos = Cfg.CellCenter(CaveCell.x, CaveCell.y - 2);
            ExitPos = CaveOrigin + new Vector3(0f, 0f, -HalfD + 1.15f);

            PlaceEntranceInValley();
            BuildCaveChamber();
            SpawnValleyChests();
        }

        void PlaceEntranceInValley()
        {
            if (g == null || g.Grid == null) return;
            WorldGrid grid = g.Grid;
            for (int dz = -2; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int ix = CaveCell.x + dx, iz = CaveCell.y + dz;
                    if (!grid.InPlay(ix, iz)) continue;
                    int gi = grid.Idx(ix, iz);
                    grid.terrain[gi] = dz <= -1 ? Terrain.Path : Terrain.Grass;
                    grid.obj[gi] = ObjType.None;
                    grid.crop[gi] = 0;
                    grid.hp[gi] = 0;
                    if (g.View != null) g.View.RefreshCell(ix, iz);
                }
            }
            int ci = grid.Idx(CaveCell.x, CaveCell.y);
            grid.obj[ci] = ObjType.CaveEntrance;
            grid.hp[ci] = 255;
            if (g.View != null) g.View.RefreshCell(CaveCell.x, CaveCell.y);
        }

        void BuildCaveChamber()
        {
            caveRoot = new GameObject("CrystalCave").transform;
            caveRoot.position = CaveOrigin;

            // Dark cobblestone cave floor (tiled pixel rock)
            var floor = new GameObject("CaveFloor");
            floor.transform.SetParent(caveRoot, false);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localScale = new Vector3(HalfW * 2f + 3f, 1f, HalfD * 2f + 3f);
            var fmf = floor.AddComponent<MeshFilter>();
            fmf.sharedMesh = BuildTiledFloorMesh(HalfW * 2f + 3f, HalfD * 2f + 3f);
            var fmr = floor.AddComponent<MeshRenderer>();
            fmr.sharedMaterial = MatLib.OpaqueStone;
            MatLib.Set(fmr, Cfg.Hex("3c3a56"), new Color(0.06f, 0.05f, 0.12f, 1f));
            fmr.receiveShadows = true;

            // Cozy cavern stone border walls
            MakeWall("NorthWall", new Vector3(0f, 0.9f, HalfD + 0.9f), new Vector3(HalfW * 2f + 3f, 1.8f, 1.4f));
            MakeWall("WestWall", new Vector3(-HalfW - 0.9f, 0.9f, 0f), new Vector3(1.4f, 1.8f, HalfD * 2f + 2f));
            MakeWall("EastWall", new Vector3(HalfW + 0.9f, 0.9f, 0f), new Vector3(1.4f, 1.8f, HalfD * 2f + 2f));
            MakeWall("SouthWallL", new Vector3(-HalfW * 0.55f - 0.7f, 0.7f, -HalfD - 0.9f), new Vector3(HalfW * 0.9f, 1.4f, 1.2f));
            MakeWall("SouthWallR", new Vector3(HalfW * 0.55f + 0.7f, 0.7f, -HalfD - 0.9f), new Vector3(HalfW * 0.9f, 1.4f, 1.2f));

            // Glowing ambient cave lights (warm torches + lavender amethyst glow)
            MakeCaveLight(new Vector3(0f, 2.4f, -HalfD + 1.5f), Cfg.Hex("ffba68"), 14f, 2.4f);
            MakeCaveLight(new Vector3(-5.2f, 2.4f, 1.8f), Cfg.Hex("7cd4ff"), 13f, 2.0f);
            MakeCaveLight(new Vector3(5.2f, 2.4f, 2.4f), Cfg.Hex("d488ff"), 13f, 2.2f);
            MakeCaveLight(new Vector3(0f, 2.8f, 4.6f), Cfg.Hex("9ce4ff"), 14f, 2.1f);

            // Exit archway + warm flanking lanterns at south end
            GameObject exitArch = Props.Create(ObjType.CaveEntrance, 1);
            if (exitArch != null)
            {
                exitArch.name = "CaveExit";
                exitArch.transform.SetParent(caveRoot, false);
                exitArch.transform.localPosition = new Vector3(0f, 0f, -HalfD + 0.25f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject l = Props.Create(ObjType.Lantern, s + 3);
                if (l != null) { l.transform.SetParent(caveRoot, false); l.transform.localPosition = new Vector3(s * 2.1f, 0f, -HalfD + 1.0f); }
            }

            // Decorative perimeter rocks & glowing border crystal formations
            for (int i = -3; i <= 3; i++)
            {
                if (i == 0) continue;
                GameObject rk = Props.Create(ObjType.Rock, i + 10);
                if (rk != null) { rk.transform.SetParent(caveRoot, false); rk.transform.localPosition = new Vector3(i * 2.3f, 0f, HalfD - 0.1f); }
            }

            // 16 mineable ore & crystal nodes inside the chamber
            // (localX, localZ, col: 0=Copper 1=Iron 2=Gold 3=Amethyst, bonusFossil)
            float[,] layout = {
                { -6.4f, -3.0f, 0, 0 }, { -4.2f, -2.4f, 0, 0 }, { 4.4f, -2.6f, 0, 0 }, { 6.6f, -2.2f, 0, 0 },
                { -6.8f,  0.2f, 0, 0 }, {  6.4f,  0.6f, 0, 0 },
                { -4.8f,  0.8f, 1, 0 }, { -2.2f,  1.2f, 1, 1 }, { 2.4f,  1.0f, 1, 0 }, { 4.8f,  1.6f, 1, 0 }, { -6.0f, 3.2f, 1, 0 },
                { -3.2f,  3.8f, 2, 0 }, {  3.4f,  3.6f, 2, 0 }, { 5.8f,  3.8f, 2, 1 },
                { -1.2f,  4.5f, 3, 0 }, {  1.5f,  4.4f, 3, 0 },
            };
            string[] ids = { "ore_copper", "ore_iron", "ore_gold", "gem_ameth" };
            int[] hps = { 2, 2, 3, 3 };
            Ores.Clear();
            for (int k = 0; k < layout.GetLength(0); k++)
            {
                int col = (int)layout[k, 2];
                Vector3 wp = CaveOrigin + new Vector3(layout[k, 0], 0f, layout[k, 1]);
                float sz = col == 3 ? 1.48f : 1.32f;
                var go = PixelSprites.CreateCard("Ore_" + k, caveRoot, PixelSprites.CropsMulti, col, 1, 4, 2, sz, sz, true, true, 0.72f, true);
                go.transform.position = wp;
                Renderer sr = go.transform.Find("Sprite").GetComponent<Renderer>();
                if (col == 3 && sr != null)
                    PixelSprites.SetCell(sr, col, 1, 4, 2, false, Color.white, new Color(0.28f, 0.14f, 0.42f, 1f));
                Ores.Add(new CaveOreNode
                {
                    itemId = ids[col],
                    spriteCol = col,
                    maxHp = hps[col],
                    hp = hps[col],
                    bonusFossil = layout[k, 3] > 0.5f,
                    pos = wp,
                    visual = go,
                    spriteR = sr,
                });
            }
            caveRoot.gameObject.SetActive(false);
        }

        static Mesh BuildTiledFloorMesh(float w, float d)
        {
            var m = new Mesh { name = "CaveFloorMesh" };
            float u = w * 0.5f, v = d * 0.5f;
            m.SetVertices(new List<Vector3> {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, v), new Vector2(u, v), new Vector2(u, 0f) });
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }

        void MakeWall(string name, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(caveRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MatLib.OpaqueStone;
            MatLib.Set(r, Cfg.Hex("211e33"));
        }

        void MakeCaveLight(Vector3 localPos, Color col, float range, float intensity)
        {
            var go = new GameObject("CaveLight");
            go.transform.SetParent(caveRoot, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        void SpawnValleyChests()
        {
            chestsRoot = new GameObject("ValleyChests").transform;
            Chests.Clear();
            AddChest("chest_pine", "relic_coin", 45, new Vector2Int(Cfg.CampCell.x - 44, Cfg.CampCell.y + 46));
            AddChest("chest_pond", "relic_vase", 45, new Vector2Int(Cfg.CampCell.x + 32, Cfg.CampCell.y - 46));
            AddChest("chest_circle", "relic_gem", 50, WorldBiomes.CircleCenterCell);
            AddChest("chest_flower", "fossil", 45, new Vector2Int(Cfg.CampCell.x - 46, Cfg.CampCell.y - 44));
        }

        void AddChest(string id, string relicId, int gold, Vector2Int rawCell)
        {
            Vector2Int cell = FindSafeLandCell(rawCell);
            if (g != null && g.Grid != null)
            {
                int gi = g.Grid.Idx(cell.x, cell.y);
                g.Grid.obj[gi] = ObjType.None;
                if (g.View != null) g.View.RefreshCell(cell.x, cell.y);
            }
            Vector3 wp = Cfg.CellCenter(cell.x, cell.y);
            GameObject go = PixelSprites.CreateCard("Chest_" + id, chestsRoot, PixelSprites.Npcs, 3, 0, 4, 1, 1.32f, 1.24f, true, true, 0.72f, true);
            go.transform.position = wp;
            Renderer sr = go.transform.Find("Sprite").GetComponent<Renderer>();
            Chests.Add(new ValleyChest
            {
                id = id, relicId = relicId, goldReward = gold,
                cell = cell, pos = wp, opened = openedIds.Contains(id),
                visual = go, spriteR = sr,
            });
            SyncChestVisual(Chests[Chests.Count - 1]);
        }

        Vector2Int FindSafeLandCell(Vector2Int near)
        {
            if (g == null || g.Grid == null) return near;
            for (int r = 0; r <= 8; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = near.x + dx, iz = near.y + dz;
                        if (!g.Grid.InPlay(ix, iz)) continue;
                        int gi = g.Grid.Idx(ix, iz);
                        if (g.Grid.terrain[gi] != Terrain.Water && !WorldBiomes.IsMonolithCell(ix, iz))
                            return new Vector2Int(ix, iz);
                    }
            return near;
        }

        void SyncChestVisual(ValleyChest ch)
        {
            if (ch.visual == null) return;
            ch.visual.SetActive(!ch.opened);
        }

        // ------------------------------------------------------------------ Enter / Exit / Movement
        public void EnterCave()
        {
            if (InCave || g == null || g.Player == null) return;
            InCave = true;
            if (g.Fishing != null) g.Fishing.Cancel();
            if (caveRoot != null) caveRoot.gameObject.SetActive(true);
            if (g.Cam != null) g.Cam.backgroundColor = CaveBg;
            g.Player.Teleport(ExitPos + new Vector3(0f, 0f, 1.15f));
            g.Focus = g.Player.Pos;
            g.Sfx("place", 0.8f);
            g.Toast(Loc.T("t_cave_enter"));
        }

        public void ExitCave()
        {
            if (!InCave || g == null || g.Player == null) return;
            InCave = false;
            if (caveRoot != null) caveRoot.gameObject.SetActive(false);
            if (g.Cam != null) g.Cam.backgroundColor = ValleyBg;
            g.Player.Teleport(ValleyReturnPos);
            g.Focus = g.Player.Pos;
            g.Sfx("place", 0.7f);
            g.Toast(Loc.T("t_cave_exit"));
        }

        public bool CanMove(Vector3 pos, float r)
        {
            float lx = pos.x - CaveOrigin.x;
            float lz = pos.z - CaveOrigin.z;
            if (lx < -HalfW + r || lx > HalfW - r || lz < -HalfD + r || lz > HalfD - r) return false;
            for (int i = 0; i < Ores.Count; i++)
            {
                CaveOreNode n = Ores[i];
                if (n.hp <= 0) continue;
                float dx = pos.x - n.pos.x, dz = pos.z - n.pos.z;
                if (dx * dx + dz * dz < (0.48f + r) * (0.48f + r)) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ Interaction (Mining + Chests)
        public CaveOreNode FindOreNear(Vector3 p, float maxDist)
        {
            CaveOreNode best = null;
            float bd = maxDist * maxDist;
            for (int i = 0; i < Ores.Count; i++)
            {
                CaveOreNode n = Ores[i];
                if (n.hp <= 0) continue;
                float dx = p.x - n.pos.x, dz = p.z - n.pos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bd) { bd = d2; best = n; }
            }
            return best;
        }

        public ValleyChest FindChestNear(Vector3 p, float maxDist)
        {
            ValleyChest best = null;
            float bd = maxDist * maxDist;
            for (int i = 0; i < Chests.Count; i++)
            {
                ValleyChest ch = Chests[i];
                if (ch.opened) continue;
                float dx = p.x - ch.pos.x, dz = p.z - ch.pos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bd) { bd = d2; best = ch; }
            }
            return best;
        }

        public bool IsNearExit(Vector3 p, float maxDist = 2.4f)
        {
            float dx = p.x - ExitPos.x, dz = p.z - ExitPos.z;
            return dx * dx + dz * dz <= maxDist * maxDist;
        }

        public bool TryCaveInteract(Vector3 targetPos, Vector3 playerPos, bool allowExit)
        {
            if (!InCave) return false;
            if (allowExit && IsNearExit(targetPos, 2.3f) && IsNearExit(playerPos, 3.2f))
            {
                ExitCave();
                return true;
            }
            CaveOreNode node = FindOreNear(targetPos, 1.5f);
            if (node == null) node = FindOreNear(playerPos, 2.45f);
            if (node == null) return false;
            float dist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(node.pos.x, node.pos.z));
            if (dist > 3.0f) return false;
            return MineOre(node);
        }

        public bool MineOre(CaveOreNode node)
        {
            if (node == null || node.hp <= 0 || g == null) return false;
            node.hp--;
            node.flashTimer = 0.14f;
            if (node.visual != null) PhysicsDrops.Wobble(node.visual.transform, g.Player != null ? g.Player.Pos : node.pos, 1.15f);
            g.Sfx("rock", 0.9f);
            Color spk = node.spriteCol == 3 ? Cfg.Hex("d890ff") : node.spriteCol == 2 ? Cfg.Hex("ffd858") : Cfg.Hex("c4c8d4");
            Particles.Emit(node.pos + Vector3.up * 0.45f, spk, 7, 1.7f, 0.45f, 0.085f, 7f, 2.5f);
            PixelVfxSystem.Play(VfxKind.ChopBurst, node.pos + Vector3.up * 0.55f, spk, 1.15f, 0.34f);

            if (node.hp <= 0)
            {
                TotalMined++;
                if (node.visual != null) node.visual.SetActive(false);
                if (g.Economy != null) g.Economy.AddItem(node.itemId, 1);
                g.Inv.stone += 1;
                PhysicsDrops.Spawn(node.pos, DropKind.Stone, 1, "+1", spk);
                PixelVfxSystem.Play(VfxKind.HarvestSparkle, node.pos + Vector3.up * 0.5f, Color.white, 1.25f, 0.45f);
                string nm = g.Economy != null ? g.Economy.ItemName(node.itemId) : node.itemId;
                g.Toast(Loc.F("t_mined", nm));
                if (node.bonusFossil && g.Economy != null)
                {
                    g.Economy.AddItem("fossil", 1);
                    g.Toast(Loc.F("t_mined", g.Economy.ItemName("fossil")));
                }
            }
            return true;
        }

        public bool TryOpenChest(ValleyChest ch)
        {
            if (ch == null || ch.opened || g == null) return false;
            ch.opened = true;
            openedIds.Add(ch.id);
            SyncChestVisual(ch);
            if (g.Economy != null)
            {
                g.Economy.AddItem(ch.relicId, 1);
                g.Economy.AddGold(ch.goldReward);
            }
            g.Sfx("discover", 0.95f);
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, ch.pos + Vector3.up * 0.5f, Cfg.Hex("ffe068"), 1.5f, 0.55f);
            PhysicsDrops.Spawn(ch.pos, DropKind.Crop, 1, "+" + ch.goldReward + "g", Cfg.Hex("ffd858"));
            string rn = g.Economy != null ? g.Economy.ItemName(ch.relicId) : ch.relicId;
            g.Toast(Loc.F("t_chest_open", rn, ch.goldReward));
            return true;
        }

        public string CaveHoverLabel(Vector3 hoverPoint)
        {
            if (IsNearExit(hoverPoint, 2.2f)) return Loc.T("h_cave_exit");
            CaveOreNode n = FindOreNear(hoverPoint, 1.45f);
            if (n != null && g != null && g.Economy != null)
                return Loc.F("h_ore_node", g.Economy.ItemName(n.itemId), n.hp, n.maxHp);
            return Loc.T("h_cave_floor");
        }

        public void OnNewDay()
        {
            for (int i = 0; i < Ores.Count; i++)
            {
                Ores[i].hp = Ores[i].maxHp;
                if (Ores[i].visual != null) Ores[i].visual.SetActive(true);
            }
        }

        public void Tick(float dt)
        {
            float t = Time.time;
            if (InCave)
            {
                for (int i = 0; i < Ores.Count; i++)
                {
                    CaveOreNode n = Ores[i];
                    if (n.hp <= 0 || n.spriteR == null) continue;
                    if (n.flashTimer > 0f)
                    {
                        n.flashTimer -= dt;
                        Color em = n.flashTimer > 0f ? new Color(0.7f, 0.65f, 0.5f, 1f) : (n.spriteCol == 3 ? new Color(0.28f, 0.14f, 0.42f, 1f) : Color.black);
                        PixelSprites.SetCell(n.spriteR, n.spriteCol, 1, 4, 2, false, Color.white, em);
                    }
                    else if (n.spriteCol == 3)
                    {
                        float pulse = 0.22f + 0.12f * Mathf.Sin(t * 2.6f + i);
                        PixelSprites.SetCell(n.spriteR, 3, 1, 4, 2, false, Color.white, new Color(pulse * 1.1f, pulse * 0.55f, pulse * 1.6f, 1f));
                    }
                }
            }
            else
            {
                for (int i = 0; i < Chests.Count; i++)
                {
                    ValleyChest ch = Chests[i];
                    if (ch.opened || ch.visual == null) continue;
                    ch.visual.transform.position = ch.pos + new Vector3(0f, Mathf.Sin(t * 2.8f + i * 1.4f) * 0.04f, 0f);
                }
            }
        }

        public string[] ExportOpenedChests()
        {
            var arr = new string[openedIds.Count];
            openedIds.CopyTo(arr);
            return arr;
        }

        public void ImportOpenedChests(string[] list)
        {
            openedIds.Clear();
            if (list != null)
                for (int i = 0; i < list.Length; i++)
                    if (!string.IsNullOrEmpty(list[i])) openedIds.Add(list[i]);
            for (int i = 0; i < Chests.Count; i++)
            {
                Chests[i].opened = openedIds.Contains(Chests[i].id);
                SyncChestVisual(Chests[i]);
            }
        }

        public int OpenedChestCount { get { return openedIds.Count; } }
    }
}
