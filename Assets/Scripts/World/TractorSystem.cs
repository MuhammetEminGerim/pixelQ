using UnityEngine;

namespace Filiz
{
    public enum TractorMode : byte { Plow = 0, SeedWater = 1, Harvest = 2 }

    /// <summary>LIFE-05: Drivable cozy Farm Tractor with switchable 3x1 Plow, Seeder/Waterer & Harvester attachments.</summary>
    public class TractorSystem
    {
        GameBootstrap g;
        GameObject root;
        Renderer spriteR;
        Vector2Int lastWorkCell = new Vector2Int(-999, -999);
        Vector2Int moveAxis = Vector2Int.right;
        float exhaustTimer, purrTimer;
        bool flipX;

        public Vector3 Pos { get; private set; }
        public bool IsDriving { get; private set; }
        public TractorMode Mode { get; private set; }
        public bool Spawned { get { return root != null && root.activeSelf; } }
        public int TotalWorkedTiles { get; private set; }

        public void Init(GameBootstrap game)
        {
            g = game;
            Pos = DefaultParkPos();
            BuildVisual();
            SyncActive();
        }

        public Vector3 DefaultParkPos()
        {
            Vector2Int c = new Vector2Int(Cfg.CampCell.x - 5, Cfg.CampCell.y - 3);
            if (g != null && g.Grid != null)
            {
                for (int r = 0; r <= 4; r++)
                    for (int dz = -r; dz <= r; dz++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int ix = c.x + dx, iz = c.y + dz;
                            if (g.Grid.InPlay(ix, iz) && g.Grid.CanStand(Cfg.CellCenter(ix, iz)))
                                return Cfg.CellCenter(ix, iz);
                        }
            }
            return Cfg.CellCenter(c.x, c.y);
        }

        void BuildVisual()
        {
            if (PixelSprites.Tractor == null) return;
            root = PixelSprites.CreateCard("FarmTractor", null, PixelSprites.Tractor, 0, 0, 2, 1, 2.45f, 2.45f, true, true, 0.88f, true);
            root.transform.position = Pos;
            Transform sp = root.transform.Find("Sprite");
            if (sp != null) spriteR = sp.GetComponent<Renderer>();
        }

        public void SyncActive()
        {
            bool show = g != null && g.HasTractor && (g.Cave == null || !g.Cave.InCave);
            if (root != null) root.SetActive(show);
        }

        public void SetParkedPosition(Vector3 p)
        {
            if (g != null && g.Grid != null && !g.Grid.CanStand(p)) p = DefaultParkPos();
            Pos = new Vector3(p.x, 0f, p.z);
            if (root != null) root.transform.position = Pos;
        }

        public bool IsNear(Vector3 p, float dist = 2.65f)
        {
            if (!Spawned) return false;
            float dx = p.x - Pos.x, dz = p.z - Pos.z;
            return dx * dx + dz * dz <= dist * dist;
        }

        public void SetMode(TractorMode m)
        {
            Mode = m;
            lastWorkCell = new Vector2Int(-999, -999);
            if (g != null) g.Sfx("click", 0.65f);
        }

        public bool Mount()
        {
            if (IsDriving || !Spawned || g == null || g.Player == null) return false;
            if (g.Cave != null && g.Cave.InCave) return false;
            IsDriving = true;
            g.Player.CancelAuto();
            g.Player.CancelBuild();
            if (g.Fishing != null) g.Fishing.Cancel();
            if (g.Player.Visual != null) g.Player.Visual.gameObject.SetActive(false);
            g.Player.Teleport(Pos);
            lastWorkCell = new Vector2Int(-999, -999);
            RefreshSprite();
            g.Sfx("tractor", 0.85f);
            g.Toast(Loc.T("t_tractor_mount"));
            return true;
        }

        public void Dismount()
        {
            if (!IsDriving || g == null || g.Player == null) return;
            IsDriving = false;
            if (g.Player.Visual != null) g.Player.Visual.gameObject.SetActive(true);
            Vector3 exitP = Pos + new Vector3(0f, 0f, -1.25f);
            if (g.Grid != null && !g.Grid.CanStand(exitP)) exitP = Pos;
            g.Player.Teleport(exitP);
            RefreshSprite();
            g.Sfx("click", 0.6f);
        }

        void RefreshSprite()
        {
            if (spriteR != null)
                PixelSprites.SetCell(spriteR, IsDriving ? 1 : 0, 0, 2, 1, flipX, Color.white);
        }

        public void Tick(float dt)
        {
            SyncActive();
            if (!Spawned || g == null || g.State != GameState.Playing) return;
            if (!IsDriving) return;
            if (g.Modal != null && g.Modal.IsOpen) return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) SetMode(TractorMode.Plow);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetMode(TractorMode.SeedWater);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetMode(TractorMode.Harvest);
            if (Input.GetKeyDown(KeyCode.R) && g.Player != null) g.Player.CycleSeed();
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(1)) { Dismount(); return; }

            float h = 0f, v = 0f;
            if (g.Player == null || g.Player.inputLock <= 0f)
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            }
            Vector2 inp = new Vector2(h, v);
            bool moving = inp.sqrMagnitude > 0.01f;
            if (moving)
            {
                inp.Normalize();
                float spd = 6.2f * (g.Collection != null ? g.Collection.SpeedMultiplier : 1f);
                DriveStep(new Vector3(inp.x, 0f, inp.y) * spd * dt);
            }

            // Gentle vintage engine bounce + exhaust smoke puff
            float bob = Mathf.Sin(Time.time * (moving ? 22f : 11f)) * (moving ? 0.032f : 0.012f);
            if (root != null) root.transform.position = Pos + new Vector3(0f, bob, 0f);
            exhaustTimer -= dt;
            if (exhaustTimer <= 0f)
            {
                exhaustTimer = moving ? 0.16f : 0.55f;
                float ex = flipX ? -0.42f : 0.42f;
                Particles.Emit(Pos + new Vector3(ex, 1.38f, 0.1f), new Color(0.82f, 0.84f, 0.88f, 0.7f), moving ? 2 : 1, 0.35f, 0.55f, 0.10f, -1.2f, 0.6f);
            }
            if (moving)
            {
                purrTimer -= dt;
                if (purrTimer <= 0f) { purrTimer = 0.42f; g.Sfx("tractor", 0.35f); }
            }
        }

        public void DriveStep(Vector3 delta)
        {
            if (g == null || g.Grid == null) return;
            const float r = 0.30f;
            Vector3 nx = new Vector3(Pos.x + delta.x, 0f, Pos.z);
            if (g.Grid.CanMove(Pos, nx, r)) Pos = nx;
            Vector3 nz = new Vector3(Pos.x, 0f, Pos.z + delta.z);
            if (g.Grid.CanMove(Pos, nz, r)) Pos = nz;

            if (Mathf.Abs(delta.x) > 0.001f)
            {
                bool wantFlip = delta.x < 0f;
                if (wantFlip != flipX) { flipX = wantFlip; RefreshSprite(); }
            }
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.z) && Mathf.Abs(delta.x) > 0.001f)
                moveAxis = delta.x >= 0f ? Vector2Int.right : Vector2Int.left;
            else if (Mathf.Abs(delta.z) > 0.001f)
                moveAxis = delta.z >= 0f ? Vector2Int.up : Vector2Int.down;

            if (root != null) root.transform.position = Pos;
            if (g.Player != null) g.Player.Pos = Pos;

            Vector2Int cell = Cfg.CellOf(Pos);
            if (cell != lastWorkCell)
            {
                lastWorkCell = cell;
                WorkStripAt(cell);
            }
        }

        /// <summary>Applies the active 3x1 attachment perpendicular to tractor heading.</summary>
        public int WorkStripAt(Vector2Int center)
        {
            if (g == null || g.Grid == null || g.View == null) return 0;
            Vector2Int perp = moveAxis.x != 0 ? new Vector2Int(0, 1) : new Vector2Int(1, 0);
            int worked = 0;
            for (int k = -1; k <= 1; k++)
            {
                int ix = center.x + perp.x * k;
                int iz = center.y + perp.y * k;
                if (!g.Grid.InPlay(ix, iz)) continue;
                if (WorkCell(ix, iz)) worked++;
            }
            TotalWorkedTiles += worked;
            return worked;
        }

        bool WorkCell(int ix, int iz)
        {
            WorldGrid grid = g.Grid;
            int i = grid.Idx(ix, iz);
            ObjType o = grid.obj[i];
            Vector3 cc = Cfg.CellCenter(ix, iz);

            if (Mode == TractorMode.Plow)
            {
                if (grid.terrain[i] != Terrain.Grass || o != ObjType.None || grid.crop[i] > 0) return false;
                grid.terrain[i] = Terrain.Tilled;
                grid.watered[i] = false;
                g.View.RefreshCell(ix, iz);
                Particles.Emit(cc + Vector3.up * 0.14f, Cfg.Hex("8a6a45"), 4, 1.1f, 0.38f, 0.08f, 5.5f, 1.8f);
                g.Sfx("till", 0.55f);
                return true;
            }
            if (Mode == TractorMode.SeedWater)
            {
                if (grid.terrain[i] != Terrain.Tilled || o != ObjType.None) return false;
                bool did = false;
                if (grid.crop[i] == 0 && g.Economy != null && g.Player != null)
                {
                    int st = g.Player.SelectedSeed;
                    if (g.Economy.GetCount(EconomySystem.SeedIdOf(st)) <= 0)
                    {
                        for (int s = 0; s < 5; s++)
                            if (g.Economy.GetCount(EconomySystem.SeedIdOf(s)) > 0) { st = s; g.Player.SelectedSeed = s; break; }
                    }
                    string sId = EconomySystem.SeedIdOf(st);
                    if (g.Economy.GetCount(sId) > 0)
                    {
                        g.Economy.AddItem(sId, -1);
                        grid.crop[i] = 1;
                        grid.cropType[i] = (byte)st;
                        did = true;
                        g.Sfx("plant", 0.5f);
                    }
                }
                if (grid.crop[i] < 4 && !grid.watered[i])
                {
                    grid.watered[i] = true;
                    did = true;
                    PixelVfxSystem.Play(VfxKind.WaterSplash, cc + Vector3.up * 0.25f, Color.white, 0.95f, 0.35f);
                    g.Sfx("water", 0.45f);
                }
                if (did) g.View.RefreshCell(ix, iz);
                return did;
            }
            if (Mode == TractorMode.Harvest)
            {
                if (grid.crop[i] != 4) return false;
                int ct = grid.cropType[i];
                string cId = EconomySystem.CropIdOf(ct);
                string sdId = EconomySystem.SeedIdOf(ct);
                if (g.Economy != null) { g.Economy.AddItem(cId, 2); g.Economy.AddItem(sdId, 1); }
                g.Stats.harvested += 2;
                grid.crop[i] = 0;
                grid.cropType[i] = 0;
                grid.watered[i] = false;
                g.View.RefreshCell(ix, iz);
                PhysicsDrops.Spawn(cc, DropKind.Crop, 2, "+2", Cfg.Hex("ffba42"));
                PixelVfxSystem.Play(VfxKind.HarvestSparkle, cc + Vector3.up * 0.35f, Color.white, 1.15f, 0.4f);
                g.Sfx("harvest", 0.65f);
                return true;
            }
            return false;
        }

        public void DrawUI(GameUI ui, float vw, float vh)
        {
            if (!IsDriving || ui == null) return;
            float w = 640f, h = 84f;
            float x = (vw - w) * 0.5f, y = vh - 228f;
            ui.DrawBox(new Rect(x, y, w, h), new Color(0.08f, 0.075f, 0.105f, 0.94f), Cfg.Hex("f0b85a"), 2.5f);
            ui.DrawLabel(new Rect(x + 14f, y + 6f, 290f, 24f), Loc.T("tr_bar_title"), 18, Cfg.Hex("ffd878"), TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + 310f, y + 6f, 316f, 24f), Loc.T("tr_bar_hint"), 16, new Color(0.84f, 0.86f, 0.90f, 0.85f), TextAnchor.MiddleRight);

            float bw = 152f, gap = 8f, bx = x + 14f, by = y + 36f;
            string[] keys = { "tr_m_plow", "tr_m_seed", "tr_m_harv" };
            for (int m = 0; m < 3; m++)
            {
                bool active = (int)Mode == m;
                Rect r = new Rect(bx + m * (bw + gap), by, bw, 36f);
                Color bg = active ? new Color(0.34f, 0.25f, 0.12f, 0.98f) : new Color(0.16f, 0.15f, 0.20f, 0.92f);
                Color tc = active ? Cfg.Hex("ffe078") : new Color(0.92f, 0.92f, 0.95f, 1f);
                if (ui.DrawBtn(r, Loc.T(keys[m]), 16, bg, tc, active)) SetMode((TractorMode)m);
            }
            Rect ex = new Rect(x + w - 122f, by, 108f, 36f);
            if (ui.DrawBtn(ex, Loc.T("tr_dismount"), 16, new Color(0.26f, 0.16f, 0.16f, 0.95f), new Color(1f, 0.88f, 0.84f, 1f)))
                Dismount();
        }
    }
}
