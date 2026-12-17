using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class ZombieSystem : MonoBehaviour
    {
        public WorldGrid Grid;
        public WorldView View;
        public DayNight Clock;
        public GameBootstrap Game;
        public PlayerController Player;

        class Z
        {
            public Transform root, visual, armL, armR, legL, legR;
            public Renderer[] rends;
            public Color[] baseCols;
            public Vector3 pos;
            public float yaw, bobPhase, hurtT, blockedT, sidestepT, sidestepDir = 1f, atkCd, dieT, dieDur, phase;
            public int hp = 3;
            public bool burning;
            public Vector3 knockVel;
            public float knockT;
        }

        readonly List<Z> zs = new List<Z>();
        float spawnTimer = 5f;

        static Color H(string s) { return Cfg.Hex(s); }

        public void Init(GameBootstrap g, WorldGrid grid, WorldView view, DayNight clock, PlayerController player)
        {
            Game = g;
            Grid = grid;
            View = view;
            Clock = clock;
            Player = player;
        }

        public int Alive
        {
            get
            {
                int n = 0;
                for (int i = 0; i < zs.Count; i++) if (!zs[i].burning) n++;
                return n;
            }
        }

        public void Tick(float dt)
        {
            if (Game.State != GameState.Playing) return;
            bool night = Clock.IsNight;
            if (Game.RotMode && night)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    int maxAlive = Mathf.Min(4, 2 + (Clock.day - 1) / 2);
                    if (Alive < maxAlive) SpawnOne();
                    spawnTimer = Alive < 2 ? 10f : 18f;
                }
            }
            else
            {
                spawnTimer = 4f;
                if (!night || !Game.RotMode)
                {
                    for (int i = 0; i < zs.Count; i++)
                    {
                        if (!zs[i].burning)
                        {
                            zs[i].burning = true;
                            zs[i].dieT = zs[i].dieDur = 1.4f;
                        }
                    }
                }
            }
            for (int i = zs.Count - 1; i >= 0; i--) UpdateZ(zs[i], dt, i);
        }

        Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            var g = new GameObject(n);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            return g.transform;
        }

        public void SpawnOne()
        {
            Vector3 pp = Player.Pos;
            float lim = Cfg.N * 0.5f - Cfg.Border - 1.5f;
            for (int tries = 0; tries < 16; tries++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(11f, 15f);
                Vector3 p = new Vector3(pp.x + Mathf.Cos(a) * r, 0f, pp.z + Mathf.Sin(a) * r);
                p.x = Mathf.Clamp(p.x, -lim, lim);
                p.z = Mathf.Clamp(p.z, -lim, lim);
                Vector2Int c = Cfg.CellOf(p);
                if (!Grid.InPlay(c.x, c.y) || Grid.IsSolid(c.x, c.y)) continue;
                if (Grid.obj[Grid.Idx(c.x, c.y)] != ObjType.None) continue;
                p.y = Grid.HeightAt(p.x, p.z);
                SpawnAt(p);
                return;
            }
        }

        public void DebugSpawn(Vector3 p)
        {
            SpawnAt(p);
        }

        void SpawnAt(Vector3 p)
        {
            p.y = Grid.HeightAt(p.x, p.z);
            var z = new Z { pos = p, phase = Random.value * 10f, bobPhase = Random.value * 6f, atkCd = 0.6f, yaw = Random.value * 360f };
            z.root = new GameObject("Rot").transform;
            z.visual = new GameObject("Visual").transform;
            z.visual.SetParent(z.root, false);

            Color skin = H("8fbe66"), skinD = H("74a458"), cloth = H("6b5a8c"), pants = H("54526e"), dark = H("322c3c"), eye = H("ff5a44");
            z.legL = Pivot("LegL", z.visual, new Vector3(-0.11f, 0.38f, 0f));
            MeshKit.BoxObject("leg", z.legL, new Vector3(0f, -0.19f, 0f), new Vector3(0.15f, 0.38f, 0.17f), pants);
            z.legR = Pivot("LegR", z.visual, new Vector3(0.11f, 0.38f, 0f));
            MeshKit.BoxObject("leg", z.legR, new Vector3(0f, -0.19f, 0f), new Vector3(0.15f, 0.38f, 0.17f), pants);
            MeshKit.BoxObject("Body", z.visual, new Vector3(0f, 0.62f, 0f), new Vector3(0.44f, 0.46f, 0.3f), cloth);
            MeshKit.BoxObject("Patch", z.visual, new Vector3(0.08f, 0.6f, 0.152f), new Vector3(0.14f, 0.14f, 0.02f), skinD);
            z.armL = Pivot("ArmL", z.visual, new Vector3(-0.29f, 0.8f, 0f));
            MeshKit.BoxObject("arm", z.armL, new Vector3(0f, -0.14f, 0f), new Vector3(0.13f, 0.28f, 0.15f), cloth);
            MeshKit.BoxObject("hand", z.armL, new Vector3(0f, -0.32f, 0f), new Vector3(0.11f, 0.1f, 0.12f), skin);
            z.armR = Pivot("ArmR", z.visual, new Vector3(0.29f, 0.8f, 0f));
            MeshKit.BoxObject("arm", z.armR, new Vector3(0f, -0.14f, 0f), new Vector3(0.13f, 0.28f, 0.15f), cloth);
            MeshKit.BoxObject("hand", z.armR, new Vector3(0f, -0.32f, 0f), new Vector3(0.11f, 0.1f, 0.12f), skin);
            MeshKit.BoxObject("Head", z.visual, new Vector3(0f, 1.04f, 0f), new Vector3(0.38f, 0.34f, 0.36f), skin);
            MeshKit.BoxObject("EyeL", z.visual, new Vector3(-0.085f, 1.06f, 0.181f), new Vector3(0.06f, 0.06f, 0.02f), dark, 0f, eye);
            MeshKit.BoxObject("EyeR", z.visual, new Vector3(0.085f, 1.06f, 0.181f), new Vector3(0.06f, 0.06f, 0.02f), dark, 0f, eye);
            MeshKit.BoxObject("Hair", z.visual, new Vector3(0f, 1.24f, -0.02f), new Vector3(0.4f, 0.1f, 0.38f), dark, 8f);
            z.armL.localRotation = Quaternion.Euler(-78f, 0f, 6f);
            z.armR.localRotation = Quaternion.Euler(-78f, 0f, -6f);

            z.rends = z.root.GetComponentsInChildren<Renderer>();
            z.baseCols = new Color[z.rends.Length];
            var tmp = new MaterialPropertyBlock();
            for (int i = 0; i < z.rends.Length; i++)
            {
                z.rends[i].GetPropertyBlock(tmp);
                z.baseCols[i] = tmp.GetColor("_BaseColor");
            }
            z.root.position = p;
            z.root.rotation = Quaternion.Euler(0f, z.yaw, 0f);
            zs.Add(z);
        }

        void UpdateZ(Z z, float dt, int index)
        {
            if (z.burning)
            {
                z.dieT -= dt;
                float k = Mathf.Max(0f, z.dieT / z.dieDur);
                z.visual.localScale = new Vector3(0.6f + 0.4f * k, Mathf.Max(0.05f, k), 0.6f + 0.4f * k);
                z.visual.localPosition = new Vector3(0f, 0.1f * (1f - k), 0f);
                if (Random.value < dt * 14f) Particles.Emit(z.pos + Vector3.up * k, H("8a9a7a"), 1, 0.4f, 0.7f, 0.08f, -1.2f, 1.0f);
                if (z.dieT <= 0f)
                {
                    Destroy(z.root.gameObject);
                    zs.RemoveAt(index);
                }
                return;
            }

            z.hurtT -= dt;
            z.atkCd -= dt;
            if (z.hurtT > 0f)
            {
                float f = Mathf.Clamp01(z.hurtT * 4.5f);
                for (int i = 0; i < z.rends.Length; i++) MatLib.Set(z.rends[i], z.baseCols[i], Color.white * f);
            }
            else if (z.hurtT > -0.05f)
            {
                for (int i = 0; i < z.rends.Length; i++) MatLib.Set(z.rends[i], z.baseCols[i], null);
            }

            Vector3 pp = Player.Pos;
            float dx = pp.x - z.pos.x, dz = pp.z - z.pos.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            Vector3 target = d > 17f ? Cfg.CampCenter : pp;
            Vector3 to = new Vector3(target.x - z.pos.x, 0f, target.z - z.pos.z);
            Vector3 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
            if (z.sidestepT > 0f)
            {
                z.sidestepT -= dt;
                dir = Quaternion.Euler(0f, 65f * z.sidestepDir, 0f) * dir;
            }

            float sp = 1.0f + 0.05f * Mathf.Min(6, Clock.day - 1);
            if (d < 0.95f && z.atkCd <= 0f)
            {
                z.atkCd = 1.35f;
                Player.TakeHit(new Vector3(z.pos.x, 0f, z.pos.z));
            }

            Vector3 kbv = z.knockT > 0f ? z.knockVel : Vector3.zero;
            Vector3 want = z.pos + dir * sp * dt + kbv * dt;
            Vector3 np = z.pos;
            Vector3 tx = new Vector3(want.x, Grid.HeightAt(want.x, z.pos.z), z.pos.z);
            if (Grid.CanMove(z.pos, tx, 0.28f)) np = tx;
            Vector3 tz = new Vector3(np.x, Grid.HeightAt(np.x, want.z), want.z);
            if (Grid.CanMove(np, tz, 0.28f)) np = tz;
            float moved = Vector3.Distance(np, z.pos);
            z.pos = np;
            if (z.knockT > 0f)
            {
                z.knockT -= dt;
                z.knockVel = Vector3.Lerp(z.knockVel, Vector3.zero, dt * 6f);
            }

            if (moved < sp * dt * 0.4f && d > 1.0f)
            {
                z.blockedT += dt;
                if (z.blockedT > 0.3f && z.atkCd <= 0f)
                {
                    Vector2Int bc = Cfg.CellOf(z.pos + dir * 0.62f);
                    if (Grid.InBounds(bc.x, bc.y) && Grid.obj[Grid.Idx(bc.x, bc.y)] == ObjType.Fence)
                    {
                        z.atkCd = 1.2f;
                        int i = Grid.Idx(bc.x, bc.y);
                        if (Grid.hp[i] > 0) Grid.hp[i]--;
                        Game.Sfx("chop", 0.7f);
                        Vector3 fcp = Cfg.CellCenter(bc.x, bc.y);
                        fcp.y = Grid.HeightAt(fcp.x, fcp.z);
                        Particles.Emit(fcp + Vector3.up * 0.45f, H("b8834f"), 4, 1.3f, 0.4f, 0.08f, 7f, 2f);
                        if (Grid.hp[i] == 0)
                        {
                            Grid.obj[i] = ObjType.None;
                            View.RefreshCell(bc.x, bc.y);
                        }
                        z.blockedT = 0f;
                    }
                    else if (z.blockedT > 0.9f)
                    {
                        z.sidestepT = 0.7f;
                        z.sidestepDir = Random.value < 0.5f ? -1f : 1f;
                        z.blockedT = 0f;
                    }
                }
            }
            else z.blockedT = Mathf.Max(0f, z.blockedT - dt);

            z.bobPhase += dt * 2.6f * (moved > 0.0005f ? 1f : 0.4f);
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            z.yaw = Mathf.MoveTowardsAngle(z.yaw, targetYaw, 300f * dt);
            z.root.position = z.pos;
            z.root.rotation = Quaternion.Euler(0f, z.yaw, 0f);
            float sway = Mathf.Sin(z.bobPhase * 1.3f + z.phase);
            z.visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(z.bobPhase)) * 0.035f, 0f);
            z.visual.localRotation = Quaternion.Euler(0f, 0f, sway * 4f);
            float legA = Mathf.Sin(z.bobPhase) * 22f;
            z.legL.localRotation = Quaternion.Euler(legA, 0f, 0f);
            z.legR.localRotation = Quaternion.Euler(-legA, 0f, 0f);
            float armS = Mathf.Sin(z.bobPhase * 0.9f + 1f) * 7f;
            z.armL.localRotation = Quaternion.Euler(-78f + armS, 0f, 6f);
            z.armR.localRotation = Quaternion.Euler(-78f - armS, 0f, -6f);
        }

        /// <summary>Canli Rot konumlarini minimap icin kopyalar.</summary>
        public int CopyAlivePositions(Vector3[] buffer)
        {
            if (buffer == null) return 0;
            int n = 0;
            for (int i = 0; i < zs.Count && n < buffer.Length; i++)
            {
                if (zs[i].burning) continue;
                buffer[n++] = zs[i].pos;
            }
            return n;
        }

        /// <summary>Verilen zemin noktasinin yakınında (menzilden bağımsız) canlı bir Rot var mı?</summary>
        public bool IsZombieNear(Vector3 point, float radius = 0.8f)
        {
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - point.x, dz = z.pos.z - point.z;
                if (dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }

        public bool TryHitAt(Vector3 point, Vector3 playerPos)
        {
            if (Game.State != GameState.Playing) return false;
            Z best = null;
            float bd = 0.85f;
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - point.x, dz = z.pos.z - point.z;
                float dd = Mathf.Sqrt(dx * dx + dz * dz);
                if (dd < bd) { bd = dd; best = z; }
            }
            if (best == null) return false;
            float px = best.pos.x - playerPos.x, pz = best.pos.z - playerPos.z;
            if (Mathf.Sqrt(px * px + pz * pz) > Cfg.Reach + 0.45f) return false;
            Hit(best, playerPos);
            return true;
        }

        void Hit(Z z, Vector3 from)
        {
            int dmg = Game.Player.SelectedTool == (int)Tool.Axe ? 2 : 1;
            DamageZ(z, from, dmg, 5f);
        }

        /// <summary>Tek bir Rota hasar + kaygan savrulma + hit flash + ölüm uygular.</summary>
        void DamageZ(Z z, Vector3 from, int dmg, float knock)
        {
            z.hp -= dmg;
            z.hurtT = 0.22f;
            Vector3 kb = new Vector3(z.pos.x - from.x, 0f, z.pos.z - from.z);
            if (kb.sqrMagnitude > 0.0001f) kb = kb.normalized * knock;
            else kb = Vector3.forward * knock;
            z.knockVel = kb;
            z.knockT = 0.22f;
            Game.Sfx("hit");
            PixelVfxSystem.Play(VfxKind.HitSpark, z.pos + Vector3.up * 0.85f, new Color(1f, 0.86f, 0.46f, 1f), 1.3f, 0.28f);
            Particles.Emit(z.pos + Vector3.up * 0.8f, H("b6e26a"), 5, 1.6f, 0.4f, 0.08f, 6f, 2f);
            if (z.hp <= 0)
            {
                Game.Stats.killed++;
                Game.Toast(Loc.T("t_rot_kill"));
                PixelVfxSystem.Play(VfxKind.RotPop, z.pos + Vector3.up * 0.65f, Color.white, 1.45f, 0.46f);
                Particles.Emit(z.pos + Vector3.up * 0.6f, H("6a9850"), 12, 2.2f, 0.6f, 0.1f, 6f, 2.6f);
                Particles.Emit(z.pos + Vector3.up * 0.8f, H("ff8a3c"), 5, 1.4f, 0.5f, 0.08f, 5f, 2.2f);
                Destroy(z.root.gameObject);
                zs.Remove(z);
            }
        }

        /// <summary>Klev yayı: menzil + açı içindeki tüm Rotlara hasar verir, vurulan konumları doldurur.</summary>
        public int CleaveHits(Vector3 origin, Vector3 facing, float range, float arcDeg, int damage, List<Vector3> hitPositions)
        {
            hitPositions.Clear();
            if (Game.State != GameState.Playing) return 0;
            Vector3 f = facing;
            f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) f = Vector3.forward;
            f.Normalize();
            float half = arcDeg * 0.5f;
            int count = 0;
            for (int i = zs.Count - 1; i >= 0; i--)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - origin.x, dz = z.pos.z - origin.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > range) continue;
                Vector3 to = new Vector3(dx, 0f, dz);
                if (to.sqrMagnitude < 0.0001f) to = f; else to /= d;
                if (Vector3.Angle(f, to) > half) continue;
                DamageZ(z, origin, damage, 6.5f);
                hitPositions.Add(z.pos);
                count++;
            }
            return count;
        }
    }
}
