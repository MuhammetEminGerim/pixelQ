using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public enum ShrineKind : byte { PowerShrine = 0, LootChest = 1, MagnetPillar = 2 }

    public class ValleyShrine
    {
        public ShrineKind kind;
        public Vector3 pos;
        public bool used;
        public float charge; // 0..1 for PowerShrine
        public GameObject visual;
        public Renderer spriteR;
        public GameObject ringGo;
        public Renderer ringR;
    }

    /// <summary>Megabonk-style open-valley Power Shrines, Boss/Valley Loot Chests & Map Magnet Pillars.</summary>
    public class ShrineSystem : MonoBehaviour
    {
        GameBootstrap g;
        public readonly List<ValleyShrine> All = new List<ValleyShrine>(16);
        public ValleyShrine ActiveCharging { get; private set; }
        public int ShrinesCompleted { get; private set; }
        public int ChestsOpened { get; private set; }

        Material ringMat;
        MaterialPropertyBlock mpb;

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            ringMat = new Material(sh) { name = "ShrineRingMat" };
            ringMat.SetTexture("_MainTex", MakeRingTex());
        }

        public void ResetForRun()
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].visual != null) Destroy(All[i].visual);
                if (All[i].ringGo != null) Destroy(All[i].ringGo);
            }
            All.Clear();
            ActiveCharging = null;
            ShrinesCompleted = 0;
            ChestsOpened = 0;

            if (g == null || g.Grid == null) return;
            // Place 5 Power Shrines, 3 Magnet Pillars & 3 Initial Loot Chests at approachable distances across the valley!
            Vector2Int[] shrineOffsets = {
                new Vector2Int(14, 10), new Vector2Int(-16, 12), new Vector2Int(20, -14),
                new Vector2Int(-22, -16), new Vector2Int(0, 26)
            };
            for (int i = 0; i < shrineOffsets.Length; i++)
                SpawnNear(ShrineKind.PowerShrine, Cfg.CampCell + shrineOffsets[i]);

            Vector2Int[] magOffsets = {
                new Vector2Int(-14, -4), new Vector2Int(28, 6), new Vector2Int(-8, 30)
            };
            for (int i = 0; i < magOffsets.Length; i++)
                SpawnNear(ShrineKind.MagnetPillar, Cfg.CampCell + magOffsets[i]);

            Vector2Int[] chestOffsets = {
                new Vector2Int(10, -10), new Vector2Int(-24, 24), new Vector2Int(34, 26)
            };
            for (int i = 0; i < chestOffsets.Length; i++)
                SpawnNear(ShrineKind.LootChest, Cfg.CampCell + chestOffsets[i]);
        }

        void SpawnNear(ShrineKind kind, Vector2Int target)
        {
            Vector2Int c = FindOpenCell(target);
            // Clear a cozy 2-tile grove around shrines/pillars so trees never obscure the obelisk!
            if (kind != ShrineKind.LootChest && g != null && g.Grid != null)
            {
                for (int dz = -2; dz <= 2; dz++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int ix = c.x + dx, iz = c.y + dz;
                        if (!g.Grid.InPlay(ix, iz)) continue;
                        int gi = g.Grid.Idx(ix, iz);
                        ObjType o = g.Grid.obj[gi];
                        if (o == ObjType.Tree || o == ObjType.Bush || o == ObjType.Rock)
                        {
                            g.Grid.obj[gi] = ObjType.None;
                            if (g.View != null) g.View.RefreshCell(ix, iz);
                        }
                    }
            }
            SpawnAt(kind, Cfg.CellCenter(c.x, c.y));
        }

        public ValleyShrine SpawnChestAt(Vector3 wp)
        {
            return SpawnAt(ShrineKind.LootChest, new Vector3(wp.x, 0f, wp.z));
        }

        ValleyShrine SpawnAt(ShrineKind kind, Vector3 wp)
        {
            if (PixelSprites.Monsters == null) return null;
            int col = kind == ShrineKind.PowerShrine ? 1 : kind == ShrineKind.LootChest ? 2 : 3;
            float w = kind == ShrineKind.LootChest ? 1.45f : 1.55f;
            float h = kind == ShrineKind.LootChest ? 1.38f : 1.95f;
            GameObject go = PixelSprites.CreateCard("Shrine_" + kind, transform, PixelSprites.Monsters, col, 1, 4, 2, w, h, true, true, 0.72f, true);
            go.transform.position = wp;
            Transform sp = go.transform.Find("Sprite");
            Renderer sr = sp != null ? sp.GetComponent<Renderer>() : null;

            GameObject ring = null;
            Renderer rr = null;
            if (kind == ShrineKind.PowerShrine)
            {
                ring = new GameObject("ChargeRing");
                ring.transform.SetParent(transform, false);
                ring.transform.position = wp + new Vector3(0f, 0.05f, 0f);
                ring.transform.localScale = new Vector3(5.4f, 1f, 5.4f);
                ring.AddComponent<MeshFilter>().sharedMesh = PixelSprites.UnitGroundQuad;
                rr = ring.AddComponent<MeshRenderer>();
                rr.sharedMaterial = ringMat;
                rr.shadowCastingMode = ShadowCastingMode.Off;
                rr.receiveShadows = false;
            }

            var s = new ValleyShrine { kind = kind, pos = wp, visual = go, spriteR = sr, ringGo = ring, ringR = rr };
            All.Add(s);
            return s;
        }

        Vector2Int FindOpenCell(Vector2Int near)
        {
            WorldGrid grid = g.Grid;
            for (int r = 0; r <= 12; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = near.x + dx, iz = near.y + dz;
                        if (!grid.InPlay(ix, iz)) continue;
                        int gi = grid.Idx(ix, iz);
                        if (grid.terrain[gi] != Terrain.Water && grid.obj[gi] == ObjType.None)
                            return new Vector2Int(ix, iz);
                    }
            return Cfg.CampCell;
        }

        public void Tick(float dt)
        {
            ActiveCharging = null;
            if (g == null || g.Run == null || !g.Run.Active || g.Run.IsPausedByUI || g.State != GameState.Playing || g.Player == null) return;

            Vector3 pp = g.Player.Pos;
            float t = Time.time;

            for (int i = 0; i < All.Count; i++)
            {
                ValleyShrine s = All[i];
                if (s.used) continue;

                float dx = pp.x - s.pos.x, dz = pp.z - s.pos.z;
                float d2 = dx * dx + dz * dz;

                if (s.kind == ShrineKind.PowerShrine)
                {
                    bool inside = d2 <= 2.75f * 2.75f;
                    if (inside)
                    {
                        s.charge = Mathf.Min(1f, s.charge + dt / 2.8f);
                        ActiveCharging = s;
                        if (Random.value < dt * 10f)
                            Particles.Emit(s.pos + Vector3.up * 0.5f, Cfg.Hex("74f4ff"), 1, 1.0f, 0.55f, 0.08f, -1.8f, 1.4f);
                        if (s.charge >= 1f) CompleteShrine(s);
                    }
                    else if (s.charge > 0f) s.charge = Mathf.Max(0f, s.charge - dt * 0.25f);

                    if (s.ringR != null)
                    {
                        Color rc = inside ? Color.Lerp(Cfg.Hex("54e8ff"), Cfg.Hex("ffe068"), s.charge) : new Color(0.45f, 0.85f, 1f, 0.55f + 0.2f * Mathf.Sin(t * 3.5f + i));
                        mpb.Clear();
                        mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
                        mpb.SetColor("_BaseColor", rc);
                        mpb.SetColor("_Emission", rc * 0.4f);
                        s.ringR.SetPropertyBlock(mpb);
                    }
                }
                else if (s.kind == ShrineKind.MagnetPillar)
                {
                    if (d2 <= 1.85f * 1.85f) ActivateMagnet(s);
                }
                else if (s.kind == ShrineKind.LootChest)
                {
                    if (s.visual != null) s.visual.transform.position = s.pos + new Vector3(0f, Mathf.Sin(t * 3.6f + i) * 0.05f, 0f);
                    if (d2 <= 1.65f * 1.65f) OpenChest(s);
                }
            }
        }

        public void CompleteShrine(ValleyShrine s)
        {
            if (s == null || s.used) return;
            s.used = true;
            ShrinesCompleted++;
            if (s.ringGo != null) s.ringGo.SetActive(false);
            if (s.spriteR != null) PixelSprites.SetCell(s.spriteR, 1, 1, 4, 2, false, new Color(0.55f, 0.55f, 0.62f, 1f));
            if (g.Player != null) g.Player.Hp = Mathf.Min(g.Run.MaxHp, g.Player.Hp + 2);
            g.Run.AddGold(25);
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, s.pos + Vector3.up * 0.9f, Cfg.Hex("74f4ff"), 2.2f, 0.65f);
            g.Sfx("chest", 0.9f);
            g.Toast(Loc.T("t_shrine_done"));
            g.Run.TriggerBonusDraft("draft_shrine", true);
        }

        public void ActivateMagnet(ValleyShrine s)
        {
            if (s == null || s.used) return;
            s.used = true;
            if (s.visual != null) s.visual.SetActive(false);
            PixelVfxSystem.Play(VfxKind.DashBurst, s.pos + Vector3.up * 0.9f, Cfg.Hex("54e6ff"), 2.2f, 0.55f);
            if (g.XpOrbs != null) g.XpOrbs.TriggerGlobalMagnet();
        }

        public void OpenChest(ValleyShrine s)
        {
            if (s == null || s.used) return;
            s.used = true;
            ChestsOpened++;
            if (s.visual != null) s.visual.SetActive(false);
            if (g.Player != null) g.Player.Hp = Mathf.Min(g.Run.MaxHp, g.Player.Hp + 1);
            g.Run.AddGold(35);
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, s.pos + Vector3.up * 0.6f, Cfg.Hex("ffe068"), 2.0f, 0.6f);
            g.Sfx("chest", 0.95f);
            g.Toast(Loc.T("t_chest_loot"));
            g.Run.TriggerBonusDraft("draft_chest", true);
        }

        static Texture2D MakeRingTex()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = (d >= 27.5f && d <= 30.8f) ? new Color(1f, 1f, 1f, 0.92f)
                        : (d < 27.5f && d > 24f) ? new Color(1f, 1f, 1f, 0.16f)
                        : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
