using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class BattleCrate
    {
        public Vector3 pos;
        public bool broken;
        public GameObject visual;
    }

    /// <summary>Dedicated Roguelite Sanctuary Plaza landmarks (6 runic monoliths, glowing torches) + destructible loot crates.</summary>
    public class ArenaProps : MonoBehaviour
    {
        GameBootstrap g;
        Transform plazaRoot, cratesRoot;
        public readonly List<BattleCrate> Crates = new List<BattleCrate>(16);
        public int BrokenCount { get; private set; }

        public void Init(GameBootstrap game)
        {
            g = game;
            BuildSanctuaryLandmarks();
            ResetCrates();
        }

        void BuildSanctuaryLandmarks()
        {
            plazaRoot = new GameObject("SanctuaryPlaza").transform;
            plazaRoot.SetParent(transform, false);

            // 6 Ancient Runic Stone Monoliths framing the outer rim of the central combat arena (radius ~10.8m)
            for (int k = 0; k < 6; k++)
            {
                float ang = (30f + k * 60f) * Mathf.Deg2Rad;
                Vector3 mp = Cfg.CampCenter + new Vector3(Mathf.Cos(ang) * 10.6f, 0f, Mathf.Sin(ang) * 10.6f);
                if (PixelSprites.Monsters != null)
                {
                    GameObject mo = PixelSprites.CreateCard("ArenaMonolith_" + k, plazaRoot, PixelSprites.Monsters, 1, 1, 4, 2, 1.75f, 2.35f, true, true, 0.72f, true);
                    mo.transform.position = mp;
                    Transform sp = mo.transform.Find("Sprite");
                    if (sp != null)
                        PixelSprites.SetCell(sp.GetComponent<Renderer>(), 1, 1, 4, 2, false, new Color(0.88f, 0.92f, 0.98f, 1f), new Color(0.08f, 0.18f, 0.24f, 0f));
                }
            }

            // 4 warm arcane-gold point lights at the corners of the Sanctuary Plaza
            Vector3[] lightOffsets = {
                new Vector3(-5.2f, 2.2f, 4.2f), new Vector3(5.2f, 2.2f, 4.2f),
                new Vector3(-5.2f, 2.2f, -4.2f), new Vector3(5.2f, 2.2f, -4.2f)
            };
            for (int i = 0; i < lightOffsets.Length; i++)
            {
                var lgo = new GameObject("ArenaTorchLight_" + i);
                lgo.transform.SetParent(plazaRoot, false);
                lgo.transform.position = Cfg.CampCenter + lightOffsets[i];
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = Cfg.Hex("ffb866");
                l.range = 10.5f;
                l.intensity = 1.45f;
                l.shadows = LightShadows.None;
            }
        }

        public void ResetCrates()
        {
            if (cratesRoot != null) Destroy(cratesRoot.gameObject);
            cratesRoot = new GameObject("BattleCrates").transform;
            cratesRoot.SetParent(transform, false);
            Crates.Clear();
            BrokenCount = 0;

            if (g == null || g.Grid == null) return;
            Vector2Int[] offsets = {
                new Vector2Int(-7, 2), new Vector2Int(7, 2), new Vector2Int(-6, -6), new Vector2Int(6, -6),
                new Vector2Int(13, 13), new Vector2Int(-13, 13), new Vector2Int(14, -12), new Vector2Int(-14, -12),
                new Vector2Int(0, -14), new Vector2Int(0, 15), new Vector2Int(20, 4), new Vector2Int(-20, -4),
                new Vector2Int(24, 22), new Vector2Int(-24, 22), new Vector2Int(-24, -22), new Vector2Int(22, -24)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int c = FindOpen(Cfg.CampCell + offsets[i]);
                Vector3 wp = Cfg.CellCenter(c.x, c.y);
                GameObject vis = PixelSprites.CreateCard("BattleCrate_" + i, cratesRoot, PixelSprites.Camp, 3, 0, 4, 2, 1.18f, 1.14f, true, true, 0.65f, true);
                vis.transform.position = wp;
                Transform sp = vis.transform.Find("Sprite");
                if (sp != null)
                    PixelSprites.SetCell(sp.GetComponent<Renderer>(), 3, 0, 4, 2, false, Cfg.Hex("ffe4b8"), new Color(0.18f, 0.12f, 0.04f, 1f));
                Crates.Add(new BattleCrate { pos = wp, visual = vis });
            }
        }

        Vector2Int FindOpen(Vector2Int near)
        {
            for (int r = 0; r <= 6; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = near.x + dx, iz = near.y + dz;
                        if (!g.Grid.InPlay(ix, iz)) continue;
                        int gi = g.Grid.Idx(ix, iz);
                        if (g.Grid.terrain[gi] != Terrain.Water && g.Grid.obj[gi] == ObjType.None)
                            return new Vector2Int(ix, iz);
                    }
            return near;
        }

        public int SmashInRadius(Vector3 center, float radius)
        {
            int smashed = 0;
            float r2 = (radius + 0.55f) * (radius + 0.55f);
            for (int i = 0; i < Crates.Count; i++)
            {
                BattleCrate cr = Crates[i];
                if (cr.broken) continue;
                float dx = cr.pos.x - center.x, dz = cr.pos.z - center.z;
                if (dx * dx + dz * dz > r2) continue;
                cr.broken = true;
                BrokenCount++;
                smashed++;
                if (cr.visual != null) cr.visual.SetActive(false);
                Particles.Emit(cr.pos + Vector3.up * 0.4f, Cfg.Hex("d49a52"), 10, 2.2f, 0.45f, 0.09f, 7f, 2.4f);
                PixelVfxSystem.Play(VfxKind.ChopBurst, cr.pos + Vector3.up * 0.45f, Cfg.Hex("ffe088"), 1.25f, 0.34f);
                if (g != null)
                {
                    g.Sfx("chop", 0.7f);
                    if (g.XpOrbs != null)
                    {
                        if (Random.value < 0.35f) g.XpOrbs.SpawnHeart(cr.pos);
                        else g.XpOrbs.SpawnGold(cr.pos, Random.Range(4, 9));
                    }
                }
            }
            return smashed;
        }
    }
}
