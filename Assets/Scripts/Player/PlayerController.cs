using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class PlayerController : MonoBehaviour
    {
        public WorldGrid Grid;
        public WorldView View;
        public GameBootstrap Game;

        public Vector3 Pos;
        public float Yaw = -140f;
        public int SelectedTool = 0;
        public BuildKind Build = BuildKind.None;
        public Vector2Int HoverCell;
        public Vector3 HoverPoint;
        public bool HasHover;
        public bool AutoHover;
        public Vector2Int AutoHoverCell;
        public int Hp = Cfg.MaxHp;
        public float Invuln;
        public float inputLock;
        public float Flash;
        public const KeyCode DashKeyPrimary = KeyCode.Space;
        public const KeyCode ToolUseKey = KeyCode.F;

        public static bool IsDashKey(KeyCode k)
        {
            return k == DashKeyPrimary;
        }

        Transform visual;
        Renderer playerSpriteR;
        bool playerFlipX;
        float swing, walkPhase, actionCd, failCd, interactCd, stepTimer;
        Vector3 swingDir = Vector3.forward;
        float moveVelX;

        public void TriggerSwing(Vector3 dir)
        {
            swing = 1f;
            if (dir.sqrMagnitude > 0.001f) { dir.y = 0f; swingDir = dir.normalized; }
        }

        // otomatik yürüme (tıkla-git) ve yol bulma (A*)
        readonly List<Vector2Int> path = new List<Vector2Int>();
        readonly List<Vector2Int> hoverPath = new List<Vector2Int>();
        int pathIdx;
        bool autoWalking, hasPending, pendingMoveOnly, pendingAttack;
        Vector2Int pendingCell;
        float stuckTimer;
        int hoverCheckKey = -1;
        bool hoverReachOk;
        float[] pfG;
        int[] pfCame;
        bool[] pfClosed, pfOpen;
        List<int> pfOpenList;
        static readonly int[] DX8 = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DZ8 = { 0, 0, 1, -1, 1, -1, 1, -1 };
        float knockTimer;
        Vector3 knockVel;
        bool moving;

        Transform frame;
        Renderer frameR;
        GameObject ghost;
        BuildKind ghostKind = BuildKind.None;
        Renderer[] ghostR;

        static Color H(string s) { return Cfg.Hex(s); }

        // ------------------------------------------------------------------ kurulum
        float GroundY(float x, float z) { return Grid != null ? Grid.HeightAt(x, z) : 0f; }

        public void Init(GameBootstrap game, WorldGrid grid, WorldView view, Vector3 spawn)
        {
            Game = game;
            Grid = grid;
            View = view;
            spawn.y = GroundY(spawn.x, spawn.z);
            Pos = spawn;
            transform.position = spawn;
            Mega = new MegabonkMovement();
            Mega.Init(Game, this);
            BuildVisual();
            BuildFrame();
            UpdateToolVisual();
        }

        /// <summary>Dash squash/stretch ve görsel efektler için karakterin gövdesi.</summary>
        public Transform Visual { get { return visual; } }
        public MegabonkMovement Mega;
        Transform playerShadowTr;
        bool useActionSheet;

        Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            var g = new GameObject(n);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            return g.transform;
        }

        void BuildVisual()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            useActionSheet = PixelSprites.PlayerAction != null;
            Texture2D tex = useActionSheet ? PixelSprites.PlayerAction : PixelSprites.Player;
            int rows = useActionSheet ? 4 : 3;
            int initCol = useActionSheet ? 3 : 0;
            int initRow = useActionSheet ? 2 : 1;
            GameObject card = PixelSprites.CreateCard("PlayerSprite", visual, tex, initCol, initRow, 4, rows, 2.08f, 2.08f, true, true, 0.56f, true);
            Transform sh = card.transform.Find("Shadow");
            if (sh != null)
            {
                sh.SetParent(transform, false); // Anchor shadow directly to player ground root so jumping lifts body above shadow!
                sh.localPosition = new Vector3(0f, 0.018f, 0.03f);
                playerShadowTr = sh;
            }
            Transform sp = card.transform.Find("Sprite");
            playerSpriteR = sp != null ? sp.GetComponent<Renderer>() : card.GetComponentInChildren<Renderer>();
            PixelSprites.SetCell(playerSpriteR, initCol, initRow, 4, rows, false, Color.white);
        }

        void BuildFrame()
        {
            // White corner-bracket tile reticle [ ] like Farm to Fortune
            var fb = new MeshKit.Builder();
            Color wc = Color.white;
            float e = 0.45f, arm = 0.22f, th = 0.055f, h = 0.03f, y = 0.10f;
            int[] sx = { -1, 1, 1, -1 }, sz = { -1, -1, 1, 1 };
            for (int k = 0; k < 4; k++)
            {
                fb.Box(new Vector3(sx[k] * (e - arm * 0.5f), y, sz[k] * e), new Vector3(arm, h, th), wc);
                fb.Box(new Vector3(sx[k] * e, y, sz[k] * (e - arm * 0.5f)), new Vector3(th, h, arm), wc);
            }
            GameObject fg = MeshKit.MeshObject("SelFrame", null, fb.Build("SelFrame"), Vector3.zero, MatLib.Unlit, Color.white, Color.white * 0.35f, false);
            frame = fg.transform;
            frameR = fg.GetComponent<Renderer>();
            fg.SetActive(false);
        }

        void UpdateToolVisual()
        {
            // Concept-1 sprite uses clean pose sheet without separate 3D box tools.
        }

        // ------------------------------------------------------------------ döngü
        void Update()
        {
            float dt = Time.deltaTime;
            bool playing = Game != null && Game.State == GameState.Playing;
            bool draftPaused = playing && Game.Run != null && Game.Run.IsPausedByUI;
            if (draftPaused)
            {
                if (Game.Run.DraftOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1)) Game.Run.PickCard(0);
                    else if (Input.GetKeyDown(KeyCode.Alpha2)) Game.Run.PickCard(1);
                    else if (Input.GetKeyDown(KeyCode.Alpha3)) Game.Run.PickCard(2);
                    else if (Input.GetKeyDown(KeyCode.R)) Game.Run.RerollDraft();
                }
                moving = false;
                if (frame != null && frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
                if (ghost != null && ghost.activeSelf) ghost.SetActive(false);
                return;
            }
            if (playing && Game.Combat != null && Game.Combat.HitStop > 0f)
            {
                // hit-stop: dünyayı 0.035s dondur (UI/coroutine'ler etkilenmez)
                return;
            }
            if (!playing)
            {
                moving = false;
                if (frame != null && frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
                if (ghost != null && ghost.activeSelf) ghost.SetActive(false);
                UpdateAnim(dt);
                return;
            }
            if (actionCd > 0f) actionCd -= dt;
            if (failCd > 0f) failCd -= dt;
            if (interactCd > 0f) interactCd -= dt;
            if (Invuln > 0f) Invuln -= dt;
            if (Flash > 0f) Flash -= dt * 2.2f;
            if (inputLock > 0f) inputLock -= dt;

            HandleMovement(dt);
            UpdateHover();
            HandleInput();
            UpdateFrameAndGhost();
            UpdateAnim(dt);
        }

        /// <summary>WASD/ok tuşu ham hareket vektörü (x=sag, y=ileri).</summary>
        public Vector2 ReadMoveInput()
        {
            Vector2 inp = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) inp.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) inp.y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) inp.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) inp.x -= 1f;
            return inp;
        }

        /// <summary>Girdi vektörünü (x=sag/sol, y=ileri/geri) kameranin gerçek sağ ve yukarı eksenlerinin zemin izdüşümüne çevirir.</summary>
        public Vector3 InputToWorld(Vector2 inp)
        {
            if (inp.sqrMagnitude < 0.0001f) return Vector3.zero;
            Transform ct = Game.Cam.transform;
            // ileri yönü: kameranin ileri ekseninin zemine izdüsümü (dik bakista yedek: ct.up)
            Vector3 f = ct.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.0004f)
            {
                f = ct.up;
                f.y = 0f;
            }
            f.Normalize();
            Vector3 r = ct.right;
            r.y = 0f;
            r.Normalize();
            return (r * inp.x + f * inp.y).normalized;
        }

        void HandleMovement(float dt)
        {
            Vector2 inp = ReadMoveInput();
            bool hasInput = inp.sqrMagnitude > 0.01f;
            if (hasInput) CancelAuto();

            bool arena = Game != null && Game.Run != null && Game.Run.Active && Mega != null;
            if (arena)
            {
                Vector3 wish = hasInput ? InputToWorld(inp) : Vector3.zero;
                Mega.Tick(dt, inp, wish);
                float sp = Mega.Speed;
                moving = sp > 0.45f;
                if (moving)
                {
                    Vector3 md = Mega.HorizVel / Mathf.Max(0.01f, sp);
                    moveVelX = Game.Cam != null ? Vector3.Dot(md, Game.Cam.transform.right) : md.x;
                    walkPhase += dt * sp * 1.95f;
                    float targetYaw = Mathf.Atan2(md.x, md.z) * Mathf.Rad2Deg;
                    Yaw = Mathf.MoveTowardsAngle(Yaw, targetYaw, 960f * dt);
                    if (Mega.Grounded && !Mega.Sliding)
                    {
                        stepTimer -= dt * (sp / Cfg.WalkSpeed);
                        if (stepTimer <= 0f)
                        {
                            stepTimer = 0.20f;
                            Particles.Emit(Pos + new Vector3(0f, 0.04f, 0f), H("c4aa7e"), 2, 0.45f, 0.25f, 0.065f, 1.4f, 0.9f);
                        }
                    }
                }
                if (knockTimer > 0f)
                {
                    knockTimer -= dt;
                    Vector3 kd = knockVel * dt;
                    TryMove(kd.x, 0f);
                    TryMove(0f, kd.z);
                    knockVel = Vector3.Lerp(knockVel, Vector3.zero, dt * 5f);
                }
                transform.position = Pos;
                return;
            }

            moving = false;
            if (hasInput)
            {
                Vector3 mv = InputToWorld(inp);
                float runMul = 1f;
                float baseSpd = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? Cfg.SprintSpeed : Cfg.WalkSpeed;
                float speed = baseSpd * runMul;
                Vector3 delta = mv * speed * dt;
                TryMove(delta.x, 0f);
                TryMove(0f, delta.z);
                WalkAnim(dt, speed, mv);
            }
            else if (autoWalking)
            {
                FollowPath(dt);
            }
            if (knockTimer > 0f)
            {
                knockTimer -= dt;
                Vector3 kd = knockVel * dt;
                TryMove(kd.x, 0f);
                TryMove(0f, kd.z);
                knockVel = Vector3.Lerp(knockVel, Vector3.zero, dt * 5f);
            }
            transform.position = Pos;
        }

        void WalkAnim(float dt, float speed, Vector3 dir)
        {
            moving = true;
            moveVelX = dir.x;
            walkPhase += dt * speed * 2.15f;
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Yaw = Mathf.MoveTowardsAngle(Yaw, targetYaw, 820f * dt);
            stepTimer -= dt * (speed / Cfg.WalkSpeed);
            if (stepTimer <= 0f)
            {
                stepTimer = 0.22f;
                Vector3 back = Quaternion.Euler(0f, Yaw, 0f) * Vector3.back * 0.14f;
                Particles.Emit(Pos + back + new Vector3(0f, 0.04f, 0f), H("c4aa7e"), 2, 0.35f, 0.28f, 0.065f, 1.1f, 0.9f);
            }
        }

        // ------------------------------------------------------------------ tıkla-git (A* / ızgara)
        public bool AutoWalking { get { return autoWalking || hasPending; } }

        public void CancelAuto()
        {
            autoWalking = false;
            hasPending = false;
            pendingMoveOnly = false;
            pendingAttack = false;
            path.Clear();
            stuckTimer = 0f;
        }

        static float PfHeur(int x, int z, int tx, int tz)
        {
            int dx = Mathf.Abs(x - tx), dz = Mathf.Abs(z - tz);
            return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
        }

        /// <summary>Hedef hücreye eylem menzilinde durabileceğim en kısa yolu bulur (8 yön, köşe kesme yok).</summary>
        public bool PlanPathTo(Vector2Int target, List<Vector2Int> outPath, bool strictGoal = false)
        {
            outPath.Clear();
            if (!Grid.InPlay(target.x, target.y)) return false;
            int n = Cfg.N * Cfg.N;
            if (pfG == null)
            {
                pfG = new float[n];
                pfCame = new int[n];
                pfClosed = new bool[n];
                pfOpen = new bool[n];
                pfOpenList = new List<int>(256);
            }
            for (int i = 0; i < n; i++) { pfG[i] = float.MaxValue; pfCame[i] = -1; pfClosed[i] = false; pfOpen[i] = false; }
            pfOpenList.Clear();
            Vector2Int sc = Cfg.CellOf(Pos);
            if (!Grid.InPlay(sc.x, sc.y)) return false;
            int start = Grid.Idx(sc.x, sc.y);
            pfG[start] = 0f;
            pfOpenList.Add(start);
            pfOpen[start] = true;
            bool targetWalkable = !Grid.IsSolid(target.x, target.y);
            bool strict = strictGoal && targetWalkable;
            int goalIdx = -1;
            const int maxVisited = 1400;
            int visited = 0;
            while (pfOpenList.Count > 0)
            {
                if (++visited > maxVisited) break;
                int bi = 0;
                float bf = float.MaxValue;
                for (int k = 0; k < pfOpenList.Count; k++)
                {
                    int ci = pfOpenList[k];
                    float f = pfG[ci] + PfHeur(ci % Cfg.N, ci / Cfg.N, target.x, target.y);
                    if (f < bf) { bf = f; bi = k; }
                }
                int cur = pfOpenList[bi];
                pfOpenList[bi] = pfOpenList[pfOpenList.Count - 1];
                pfOpenList.RemoveAt(pfOpenList.Count - 1);
                pfOpen[cur] = false;
                if (pfClosed[cur]) continue;
                pfClosed[cur] = true;
                int cx = cur % Cfg.N, cz = cur / Cfg.N;
                bool same = cx == target.x && cz == target.y;
                bool isGoal = strict ? same : (same ? targetWalkable : (Mathf.Abs(cx - target.x) <= 1 && Mathf.Abs(cz - target.y) <= 1));
                if (isGoal) { goalIdx = cur; break; }
                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + DX8[d], nz = cz + DZ8[d];
                    if (!Grid.InPlay(nx, nz) || Grid.IsSolid(nx, nz)) continue;
                    if (!Grid.CanStep(cx, cz, nx, nz)) continue; // cliff / ramp kurali
                    if (d >= 4)
                    {
                        bool sideA = Grid.CanStep(cx, cz, cx + DX8[d], cz);
                        bool sideB = Grid.CanStep(cx, cz, cx, cz + DZ8[d]);
                        if (!sideA || !sideB)
                        {
                            // Allow diagonal squeeze across narrow rounded pond banks if neither side is a solid building/object
                            bool blockObjA = Grid.obj[Grid.Idx(cx + DX8[d], cz)] != ObjType.None && Grid.IsSolid(cx + DX8[d], cz);
                            bool blockObjB = Grid.obj[Grid.Idx(cx, cz + DZ8[d])] != ObjType.None && Grid.IsSolid(cx, cz + DZ8[d]);
                            if (blockObjA || blockObjB) continue;
                            Vector3 mid = (Cfg.CellCenter(cx, cz) + Cfg.CellCenter(nx, nz)) * 0.5f;
                            if (Grid.IsWaterAtPoint(mid.x, mid.z)) continue;
                        }
                    }
                    int ni = Grid.Idx(nx, nz);
                    if (pfClosed[ni]) continue;
                    float ng = pfG[cur] + (d >= 4 ? 1.4142f : 1f);
                    if (ng < pfG[ni])
                    {
                        pfG[ni] = ng;
                        pfCame[ni] = cur;
                        if (!pfOpen[ni]) { pfOpenList.Add(ni); pfOpen[ni] = true; }
                    }
                }
            }
            if (goalIdx < 0) return false;
            var rev = new List<int>(16);
            int c = goalIdx;
            while (c != -1) { rev.Add(c); c = pfCame[c]; }
            for (int k = rev.Count - 1; k >= 0; k--) outPath.Add(new Vector2Int(rev[k] % Cfg.N, rev[k] / Cfg.N));
            return true;
        }

        public bool StartAuto(Vector2Int cell, bool attack, bool moveOnly = false)
        {
            if (!Grid.InBounds(cell.x, cell.y)) return false;
            if (!PlanPathTo(cell, path, moveOnly))
            {
                Fail("f_no_path");
                return false;
            }
            pathIdx = 0;
            if (path.Count > 0 && path[0] == Cfg.CellOf(Pos)) pathIdx = 1;
            pendingCell = cell;
            pendingAttack = attack && !moveOnly;
            pendingMoveOnly = moveOnly;
            hasPending = !moveOnly;
            stuckTimer = 0f;
            autoWalking = pathIdx < path.Count;
            if (!autoWalking && hasPending) ArriveAtPending();
            return true;
        }

        void FollowPath(float dt)
        {
            if (pathIdx >= path.Count) { autoWalking = false; if (hasPending) ArriveAtPending(); return; }
            Vector3 wp = Cfg.CellCenter(path[pathIdx].x, path[pathIdx].y);
            Vector3 d = wp - Pos;
            d.y = 0f;
            if (d.magnitude < 0.16f)
            {
                pathIdx++;
                if (pathIdx >= path.Count)
                {
                    autoWalking = false;
                    if (hasPending) ArriveAtPending();
                }
                return;
            }
            Vector3 dir = d.normalized;
            float speed = Cfg.WalkSpeed;
            Vector3 before = Pos;
            Vector3 delta = dir * speed * dt;
            TryMove(delta.x, 0f);
            TryMove(0f, delta.z);
            if ((Pos - before).sqrMagnitude < 1e-7f)
            {
                stuckTimer += dt;
                if (stuckTimer > 0.45f)
                {
                    stuckTimer = 0f;
                    if (PlanPathTo(pendingCell, path, pendingMoveOnly && !hasPending))
                    {
                        pathIdx = 0;
                        if (path.Count > 0 && path[0] == Cfg.CellOf(Pos)) pathIdx = 1;
                        if (pathIdx >= path.Count) { autoWalking = false; if (hasPending) ArriveAtPending(); }
                    }
                    else CancelAuto();
                }
            }
            else stuckTimer = 0f;
            WalkAnim(dt, speed, dir);
        }

        void ArriveAtPending()
        {
            if (!hasPending) { CancelAuto(); return; }
            hasPending = false;
            Vector2Int cell = pendingCell;
            bool atk = pendingAttack;
            pendingAttack = false;
            pendingMoveOnly = false;
            actionCd = 0f;
            if (atk && Game.Zombies != null && Game.Zombies.TryHitAt(Cfg.CellCenter(cell.x, cell.y), Pos))
            {
                swing = 1f;
                actionCd = 0.25f;
                return;
            }
            UseToolOn(cell);
        }

        void TryMove(float dx, float dz)
        {
            const float r = 0.18f;
            Vector3 p = Pos;
            p.x += dx;
            p.z += dz;
            if (Grid.CanMove(Pos, p, r))
            {
                p.y = GroundY(p.x, p.z);
                Pos = p;
                return;
            }
            // Smooth corner-slide around narrow tree trunks and rounded pond banks
            float mag = Mathf.Abs(dx) + Mathf.Abs(dz);
            if (mag < 0.0005f) return;
            float slide = mag * 1.0f;
            if (Mathf.Abs(dx) > 0.0001f && Mathf.Abs(dz) <= 0.0001f)
            {
                Vector3 up = new Vector3(p.x, Pos.y, Pos.z + slide);
                Vector3 dn = new Vector3(p.x, Pos.y, Pos.z - slide);
                bool canUp = Grid.CanMove(Pos, up, r), canDn = Grid.CanMove(Pos, dn, r);
                if (canUp && !canDn) { up.y = GroundY(up.x, up.z); Pos = up; }
                else if (canDn && !canUp) { dn.y = GroundY(dn.x, dn.z); Pos = dn; }
            }
            else if (Mathf.Abs(dz) > 0.0001f && Mathf.Abs(dx) <= 0.0001f)
            {
                Vector3 rt = new Vector3(Pos.x + slide, Pos.y, p.z);
                Vector3 lt = new Vector3(Pos.x - slide, Pos.y, p.z);
                bool canRt = Grid.CanMove(Pos, rt, r), canLt = Grid.CanMove(Pos, lt, r);
                if (canRt && !canLt) { rt.y = GroundY(rt.x, rt.z); Pos = rt; }
                else if (canLt && !canRt) { lt.y = GroundY(lt.x, lt.z); Pos = lt; }
            }
        }

        /// <summary>Güvenli çarpışmalı yer değiştirme (Dash gibi dış sistemler için).</summary>
        public void MoveBy(Vector3 delta)
        {
            TryMove(delta.x, 0f);
            TryMove(0f, delta.z);
        }

        static bool RayAabb(Vector3 ro, Vector3 rd, Vector3 c, Vector3 he, out float tHit)
        {
            tHit = 0f;
            float tmin = 0f, tmax = 1000f;
            for (int a = 0; a < 3; a++)
            {
                float o = ro[a], d = rd[a];
                float mn = c[a] - he[a], mx = c[a] + he[a];
                if (Mathf.Abs(d) < 1e-6f)
                {
                    if (o < mn || o > mx) return false;
                    continue;
                }
                float t1 = (mn - o) / d, t2 = (mx - o) / d;
                if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                if (t1 > tmin) tmin = t1;
                if (t2 < tmax) tmax = t2;
                if (tmin > tmax) return false;
            }
            tHit = tmin;
            return true;
        }

        /// <summary>Nesnelerin yaklasik kaplama kutusu (yarim boyutlar, merkez zeminden half.y yukarida).</summary>
        static bool ObjBox(ObjType o, out Vector3 half)
        {
            switch (o)
            {
                case ObjType.Tree: half = new Vector3(0.64f, 1.7f, 0.64f); return true;
                case ObjType.Stump: half = new Vector3(0.3f, 0.26f, 0.3f); return true;
                case ObjType.Rock: half = new Vector3(0.46f, 0.5f, 0.46f); return true;
                case ObjType.RockSmall: half = new Vector3(0.24f, 0.16f, 0.24f); return true;
                case ObjType.Bush: half = new Vector3(0.46f, 0.4f, 0.46f); return true;
                case ObjType.BushPicked: half = new Vector3(0.36f, 0.24f, 0.36f); return true;
                case ObjType.Fence: half = new Vector3(0.5f, 0.42f, 0.2f); return true;
                case ObjType.Campfire: half = new Vector3(0.5f, 0.42f, 0.5f); return true;
                case ObjType.Tent: half = new Vector3(1.05f, 0.6f, 0.86f); return true;
                case ObjType.Workbench: half = new Vector3(0.64f, 0.5f, 0.42f); return true;
                case ObjType.Lantern: half = new Vector3(0.24f, 0.62f, 0.24f); return true;
                case ObjType.Crate: half = new Vector3(0.4f, 0.48f, 0.4f); return true;
            }
            half = Vector3.zero;
            return false;
        }

        void UpdateHover()
        {
            if (AutoHover)
            {
                HasHover = true;
                HoverCell = AutoHoverCell;
                HoverPoint = Cfg.CellCenter(HoverCell.x, HoverCell.y);
                HoverPoint.y = GroundY(HoverPoint.x, HoverPoint.z);
                return;
            }
            // isin: HD'de dogrudan ekran pikseli, Retro'da RT pikseli -> kamera isini
            Vector3 m = Input.mousePosition;
            float px, py;
            if (Game.Cam.targetTexture == null)
            {
                px = m.x; py = m.y;
            }
            else
            {
                px = (m.x - Game.ViewRect.x) / Mathf.Max(1f, Game.ViewRect.width) * Cfg.RTW;
                py = (m.y - Game.ViewRect.y) / Mathf.Max(1f, Game.ViewRect.height) * Cfg.RTH;
                // fare dünya görüntüsünün (letterbox) dışındaysa hedefleme yapma
                if (px < 0f || py < 0f || px > Cfg.RTW || py > Cfg.RTH) { HasHover = false; return; }
            }
            Ray ray = Game.Cam.ScreenPointToRay(new Vector3(px, py, 0f));
            if (ray.direction.y > -0.006f) { HasHover = false; return; } // ufuk ve üstü: gök (hedef yok)
            Vector3 gp;
            if (!Game.ScreenToGround(new Vector2(px, py), out gp)) { HasHover = false; return; }
            Vector2Int gc = Cfg.CellOf(gp);
            Vector2Int best = gc;
            float bestT = new Vector3(gp.x - ray.origin.x, gp.y - ray.origin.y, gp.z - ray.origin.z).magnitude;
            // Önce zemine değil, nesnelerin gövdelerine/kütlelerine çarpan isini tercih et (ağacın tepesine tıklayınca ağaç seçilsin).
            // Egik kamerada nesnenin tepesi, zemin isinini kameraya dogru (negatif x/z) çok geride kesebilir; bu yüzden pencere genis.
            for (int dz = -8; dz <= 8; dz++)
            {
                for (int dx = -8; dx <= 8; dx++)
                {
                    int ix = gc.x + dx, iz = gc.y + dz;
                    if (!Grid.InPlay(ix, iz)) continue;
                    Vector3 half;
                    if (!ObjBox(Grid.obj[Grid.Idx(ix, iz)], out half)) continue;
                    Vector3 c = Cfg.CellCenter(ix, iz);
                    c.y = GroundY(c.x, c.z) + half.y;
                    float th;
                    if (RayAabb(ray.origin, ray.direction, c, half, out th) && th > 0f && th < bestT)
                    {
                        bestT = th;
                        best = new Vector2Int(ix, iz);
                    }
                }
            }
            HoverCell = best;
            HoverPoint = gp;
            HasHover = Grid.InBounds(best.x, best.y);
        }

        /// <summary>Fare altındaki hücre şu anki alet için menzilde mi?</summary>
        public bool IsHoverInReach()
        {
            return HasHover && WithinReach(HoverCell, Cfg.Reach);
        }

        /// <summary>Menzil dışındaki hedefe yürüyüp ulaşılabilir mi? (fare hücresi değişince yeniden hesaplanır)</summary>
        public bool HoverReachable()
        {
            if (!HasHover) return false;
            Vector2Int pc = Cfg.CellOf(Pos);
            int key = (HoverCell.x * 100 + HoverCell.y) * 100000 + pc.x * 100 + pc.y;
            if (key != hoverCheckKey)
            {
                hoverCheckKey = key;
                hoverReachOk = Grid.InPlay(HoverCell.x, HoverCell.y) && PlanPathTo(HoverCell, hoverPath, false);
            }
            return hoverReachOk;
        }

        void HandleInput()
        {
            // Tekerlek: Shift+Teker = alet değiştir, düz Teker = kamera zoom
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(wheel) > 0.01f && !Game.PointerOverUI)
            {
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (shift) { if (Build == BuildKind.None) SelectTool((SelectedTool + (wheel > 0f ? 4 : 1)) % 5); }
                else Game.AdjustZoom(wheel);
            }

            bool arena = Game.Run != null && Game.Run.Active;
            if (arena)
            {
                if (Input.GetKeyDown(KeyCode.T)) { Game.Run.AutoAttack = !Game.Run.AutoAttack; Game.Sfx("click", 0.6f); }
                if (inputLock > 0f) return;
                // Optional quick dash on Q (Space is now full Megabonk Jump / Double-Jump / Slide-Hop!)
                if (Input.GetKeyDown(KeyCode.Q))
                {
                    if (Game.Combat != null && Game.Combat.TryDash(InputToWorld(ReadMoveInput()))) { CancelAuto(); return; }
                }
                if (!Game.PointerOverUI && (Input.GetMouseButtonDown(0) || Input.GetMouseButton(0)))
                {
                    Vector3 aimPt = HoverPoint;
                    if (Game.CursorLocked && Game.Cam != null)
                    {
                        Vector3 cf = Game.Cam.transform.forward; cf.y = 0f;
                        if (cf.sqrMagnitude < 0.001f) cf = Vector3.forward; else cf.Normalize();
                        aimPt = Pos + cf * 2.5f;
                    }
                    if ((Game.CursorLocked || HasHover) && Game.Combat != null && Game.Combat.CleaveAttack(aimPt) >= 0) swing = 1f;
                }
                return;
            }

            if (Build == BuildKind.None)
            {
                for (int k = 0; k < 5; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k)) SelectTool(k);
                if (Input.GetKeyDown(KeyCode.B))
                {
                    StartBuild(BuildKind.Fence);
                    return;
                }
            }
            else
            {
                for (int k = 0; k < 4; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k)) SetBuild(Cfg.BuildAt(k));
                if (Input.GetKeyDown(KeyCode.B)) { CancelBuild(); return; }
            }

            if (inputLock > 0f) return;

            // Dash: yalnizca Space — Q / LeftControl serbest
            if (Input.GetKeyDown(DashKeyPrimary))
            {
                if (Game.Combat != null && Game.Combat.TryDash(InputToWorld(ReadMoveInput())))
                {
                    CancelAuto();
                    return;
                }
            }

            if (Input.GetKeyDown(KeyCode.E)) { CancelAuto(); TryInteractNearest(); return; }

            if (Input.GetKeyDown(ToolUseKey) && Build == BuildKind.None)
            {
                CancelAuto();
                UseToolInFront();
                return;
            }

            if (Game.PointerOverUI || !HasHover) return;

            if (Build == BuildKind.None)
            {
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Input.GetMouseButtonDown(0))
                {
                    bool onZombie = Game.Zombies != null && Game.Zombies.IsZombieNear(HoverPoint);
                    if (onZombie && WithinReach(HoverCell, Cfg.Reach))
                    {
                        CancelAuto();
                        swing = 1f;
                        actionCd = 0.3f;
                        if (Game.Combat != null) Game.Combat.CleaveAttack(HoverPoint);
                        return;
                    }
                    bool reach = WithinReach(HoverCell, Cfg.Reach);
                    // Shift + tık: sadece oraya yürü. Uzaktaki kareye tık: yürü ve aleti uygula (zombide: vur).
                    if (shift || !reach)
                    {
                        StartAuto(HoverCell, onZombie, shift);
                        return;
                    }
                    CancelAuto();
                    int hi = Grid.Idx(HoverCell.x, HoverCell.y);
                    bool openGrass = Grid.obj[hi] == ObjType.None && Grid.crop[hi] == 0;
                    if (Game.RotMode && SelectedTool == (int)Tool.Axe && openGrass)
                    {
                        swing = 1f; actionCd = 0.3f;
                        if (Game.Combat != null) Game.Combat.CleaveAttack(HoverPoint);
                        return;
                    }
                    UseToolOn(HoverCell);
                    return;
                }
                if (Input.GetMouseButton(0) && !HoverIsZombie())
                {
                    int hi = Grid.Idx(HoverCell.x, HoverCell.y);
                    bool openGrass = Grid.obj[hi] == ObjType.None && Grid.crop[hi] == 0;
                    if (Game.RotMode && SelectedTool == (int)Tool.Axe && openGrass)
                    {
                        if (Game.Combat != null) { swing = 1f; Game.Combat.CleaveAttack(HoverPoint); }
                    }
                    else if (WithinReach(HoverCell, Cfg.Reach))
                    {
                        UseToolOn(HoverCell);
                    }
                }
            }
            else
            {
                if (Input.GetMouseButton(0)) TryPlace(HoverCell);
            }
        }

        bool HoverIsZombie()
        {
            return Game.Zombies != null && Game.Zombies.IsZombieNear(HoverPoint);
        }

        /// <summary>F tusu: karakterin baktigi hucredeki hedefe aleti uygular / Rot'a vurur.</summary>
        public bool UseToolInFront()
        {
            if (Game == null || Grid == null) return false;
            Vector3 f = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector2Int c = Cfg.CellOf(Pos + f * 0.95f);
            c.x = Mathf.Clamp(c.x, 0, Cfg.N - 1);
            c.y = Mathf.Clamp(c.y, 0, Cfg.N - 1);
            Vector3 cc = Cfg.CellCenter(c.x, c.y);
            if (Game.Zombies != null && Game.Zombies.TryHitAt(cc, Pos)) { swing = 1f; actionCd = 0.25f; return true; }
            UseToolOn(c);
            return true;
        }

        // ------------------------------------------------------------------ seçim / insa
        /// <summary>Karakter boştayken fareyle gösterilen yöne dönüp bakar (hedefle bağ kurar).</summary>
        void FaceHoverIfIdle()
        {
            if (moving) return;
            Vector3 d = Cfg.CellCenter(HoverCell.x, HoverCell.y) - new Vector3(Pos.x, 0f, Pos.z);
            if (d.sqrMagnitude < 0.02f) return;
            float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Yaw = Mathf.MoveTowardsAngle(Yaw, ty, 480f * Time.deltaTime);
        }

        public void SelectTool(int k)
        {
            SelectedTool = Mathf.Clamp(k, 0, 4);
            UpdateToolVisual();
            if (Build != BuildKind.None) CancelBuild();
        }

        public void StartBuild(BuildKind k)
        {
            CancelAuto();
            Build = k;
            EnsureGhost(k);
        }

        public void SetBuild(BuildKind k)
        {
            CancelAuto();
            Build = k;
            EnsureGhost(k);
        }

        public void CancelBuild()
        {
            Build = BuildKind.None;
            if (ghost != null) { Destroy(ghost); ghost = null; }
            ghostKind = BuildKind.None;
        }

        void EnsureGhost(BuildKind k)
        {
            if (ghost != null) Destroy(ghost);
            ghostKind = k;
            ghost = Props.Create(Props.BuildToObj(k), 3, MatLib.Ghost, new Color(0.72f, 1f, 0.8f, 0.6f));
            if (ghost != null)
            {
                ghost.name = "Ghost";
                ghostR = ghost.GetComponentsInChildren<Renderer>();
            }
        }

        bool WithinReach(Vector2Int cell, float reach)
        {
            Vector3 cc = Cfg.CellCenter(cell.x, cell.y);
            float dx = cc.x - Pos.x, dz = cc.z - Pos.z;
            return dx * dx + dz * dz <= reach * reach;
        }

        public bool CanBuild(Vector2Int c, BuildKind k)
        {
            if (k == BuildKind.None || !Grid.InPlay(c.x, c.y)) return false;
            if (WorldBiomes.IsMonolithCell(c.x, c.y)) return false;
            int i = Grid.Idx(c.x, c.y);
            if (Grid.obj[i] != ObjType.None || Grid.crop[i] > 0 || Grid.terrain[i] != Terrain.Grass) return false;
            if (Cfg.CellOf(Pos) == c) return false;
            if (!WithinReach(c, Cfg.BuildReach)) return false;
            return Game.Inv.wood >= Cfg.WoodCost(k) && Game.Inv.stone >= Cfg.StoneCost(k) && Game.Inv.fiber >= Cfg.FiberCost(k);
        }

        public void TryPlace(Vector2Int cell)
        {
            if (actionCd > 0f) return;
            if (Game != null && Game.DebugLogInput) GameBootstrap.Log("TryPlace " + cell + " down=" + Input.GetMouseButtonDown(0) + " held=" + Input.GetMouseButton(0));
            if (Build == BuildKind.None) return;
            if (CanBuild(cell, Build))
            {
                BuildKind k = Build;
                Game.Inv.wood -= Cfg.WoodCost(k);
                Game.Inv.stone -= Cfg.StoneCost(k);
                Game.Inv.fiber -= Cfg.FiberCost(k);
                int i = Grid.Idx(cell.x, cell.y);
                Grid.obj[i] = Props.BuildToObj(k);
                Grid.hp[i] = (byte)(k == BuildKind.Fence ? 3 : 0);
                View.RefreshCell(cell.x, cell.y);
                Game.Stats.built++;
                Game.Sfx("place");
                Game.Toast(Loc.F("t_placed", Loc.T("b_" + Cfg.BuildIndex(k))));
                Vector3 pc = Cfg.CellCenter(cell.x, cell.y);
                pc.y = GroundY(pc.x, pc.z);
                Particles.Emit(pc + Vector3.up * 0.2f, H("f2ead8"), 8, 1.6f, 0.4f, 0.08f, 5f, 2.4f);
                actionCd = 0.14f;
                SwingAt(pc);
            }
            else
            {
                bool afford = Game.Inv.wood >= Cfg.WoodCost(Build) && Game.Inv.stone >= Cfg.StoneCost(Build) && Game.Inv.fiber >= Cfg.FiberCost(Build);
                Fail(afford ? "f_blocked" : "f_no_resource");
            }
        }

        void UpdateFrameAndGhost()
        {
            // otomatik yürürken hedef kareyi nabız gibi parlat
            if (autoWalking && Build == BuildKind.None)
            {
                if (ghost != null && ghost.activeSelf) ghost.SetActive(false);
                frame.gameObject.SetActive(true);
                frame.position = Cfg.CellCenter(pendingCell.x, pendingCell.y);
                frame.position = new Vector3(frame.position.x, GroundY(frame.position.x, frame.position.z) + 0.03f, frame.position.z);
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 9f);
                MatLib.Set(frameR, Color.Lerp(H("5aa8c8"), H("b8ecff"), pulse));
                return;
            }
            if (!HasHover || (Game != null && Game.Run != null && Game.Run.Active))
            {
                if (frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
                if (ghost != null && ghost.activeSelf) ghost.SetActive(false);
                return;
            }
            if (Build == BuildKind.None)
            {
                if (ghost != null && ghost.activeSelf) ghost.SetActive(false);
                int i = Grid.Idx(HoverCell.x, HoverCell.y);
                ObjType o = Grid.obj[i];
                bool inPlay = Grid.InPlay(HoverCell.x, HoverCell.y);
                bool reach = inPlay && WithinReach(HoverCell, Cfg.Reach);
                // Çerçeve yalnızca anlamlı hedeflerde görünür:
                //  - menzildeki her kare (anında uygulanır),
                //  - menzil dışındaki nesne / ekin / sürülmüş toprak (tıklayınca yürüyüp uygular).
                // Boş çayırın üzerinde fareyle serbestçe gezen bir kare YOKTUR; oraya tıklayınca karakter yürür
                // ve hedef karesi sadece yürürken görünür.
                bool marked = reach || o != ObjType.None || Grid.crop[i] > 0 || Grid.terrain[i] == Terrain.Tilled;
                if (!marked)
                {
                    if (frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
                    FaceHoverIfIdle();
                    return;
                }
                frame.gameObject.SetActive(true);
                Vector3 cc = Cfg.CellCenter(HoverCell.x, HoverCell.y);
                cc.y = GroundY(cc.x, cc.z) + 0.03f;
                frame.position = cc;
                Color c;
                if (!reach)
                {
                    // uzaktaki hedef: gök mavisi nabız = tıkla, yürüyüp uygular
                    c = Color.Lerp(H("6fb8d8"), H("a8e4f8"), 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
                }
                else if (Cfg.IsInteractable(o) || o == ObjType.Bush) c = H("a8f0b0");
                else if (Grid.crop[i] == 4) c = H("ffd76a");
                else c = H("f2f0d8");
                MatLib.Set(frameR, c);
                FaceHoverIfIdle();
            }
            else
            {
                if (frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
                if (ghost == null || ghostKind != Build) EnsureGhost(Build);
                ghost.SetActive(true);
                Vector3 gpgh = Cfg.CellCenter(HoverCell.x, HoverCell.y);
                gpgh.y = GroundY(gpgh.x, gpgh.z);
                ghost.transform.position = gpgh;
                bool ok = CanBuild(HoverCell, Build);
                Color tint = ok ? new Color(0.72f, 1f, 0.8f, 0.6f) : new Color(1f, 0.42f, 0.38f, 0.5f);
                for (int k = 0; k < ghostR.Length; k++) MatLib.Set(ghostR[k], tint);
            }
        }

        // ------------------------------------------------------------------ araç kullanimi
        public void UseToolOn(Vector2Int cell)
        {
            if (actionCd > 0f) return;
            if (Game != null && Game.DebugLogInput) GameBootstrap.Log("UseToolOn " + cell + " tool=" + SelectedTool + " down=" + Input.GetMouseButtonDown(0) + " held=" + Input.GetMouseButton(0) + " F=" + Input.GetKeyDown(ToolUseKey));
            if (!Grid.InPlay(cell.x, cell.y)) return;
            int ix = cell.x, iz = cell.y;
            int i = Grid.Idx(ix, iz);
            ObjType o = Grid.obj[i];
            Vector3 cc = Cfg.CellCenter(ix, iz);
            cc.y = GroundY(cc.x, cc.z);
            float dx = cc.x - Pos.x, dz = cc.z - Pos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);

            if (Cfg.IsInteractable(o))
            {
                if (dist <= Cfg.Reach + 0.7f) Interact(cell);
                return;
            }
            if (dist > Cfg.Reach) { Fail("f_far"); return; }
            if (WorldBiomes.IsMonolithCell(ix, iz)) { Fail("f_tool_none"); return; }

            Tool t = (Tool)SelectedTool;
            SwingAt(cc);
            actionCd = 0.24f;

            switch (t)
            {
                case Tool.Hoe:
                    if (Grid.terrain[i] == Terrain.Tilled) return;
                    if (Grid.terrain[i] != Terrain.Grass) { Fail("f_need_grass"); return; }
                    if (o != ObjType.None || Grid.crop[i] > 0) { Fail("f_tool_none"); return; }
                    Grid.terrain[i] = Terrain.Tilled;
                    Grid.watered[i] = false;
                    View.RefreshCell(ix, iz);
                    Game.Sfx("till");
                    Particles.Emit(cc + Vector3.up * 0.12f, H("8a6a45"), 6, 1.3f, 0.45f, 0.085f, 6f, 2.2f);
                    PixelVfxSystem.Play(VfxKind.ChopBurst, cc + Vector3.up * 0.22f, new Color(1f, 0.92f, 0.78f, 1f), 0.95f, 0.32f);
                    break;

                case Tool.Seed:
                    if (Grid.terrain[i] != Terrain.Tilled || Grid.crop[i] > 0) { Fail("f_need_soil"); return; }
                    if (Game.Inv.seed <= 0) { Fail("f_seed_empty"); return; }
                    Game.Inv.seed--;
                    Grid.crop[i] = 1;
                    Grid.watered[i] = false;
                    View.RefreshCell(ix, iz);
                    if (View != null && View.Chunks != null) PhysicsDrops.Wobble(View.Chunks.GetCellVisual(ix, iz), Pos, 0.85f);
                    Game.Sfx("plant");
                    Particles.Emit(cc + Vector3.up * 0.1f, H("8fce5a"), 4, 0.8f, 0.4f, 0.07f, 5f, 1.8f);
                    PixelVfxSystem.Play(VfxKind.HarvestSparkle, cc + Vector3.up * 0.32f, new Color(0.85f, 1f, 0.8f, 1f), 0.85f, 0.36f);
                    break;

                case Tool.Water:
                    if (Grid.terrain[i] != Terrain.Tilled) { Fail("f_need_tilled"); return; }
                    if (Grid.crop[i] == 4) { Fail("f_mature_water"); return; }
                    if (Grid.watered[i]) { Fail("f_already_water"); return; }
                    Grid.watered[i] = true;
                    View.RefreshCell(ix, iz);
                    if (View != null && View.Chunks != null) PhysicsDrops.Wobble(View.Chunks.GetCellVisual(ix, iz), Pos, 0.7f);
                    Game.Sfx("water");
                    Particles.Emit(cc + Vector3.up * 0.3f, H("7fc4f0"), 7, 0.7f, 0.5f, 0.075f, 9f, 1.2f);
                    PixelVfxSystem.Play(VfxKind.WaterSplash, cc + Vector3.up * 0.35f, Color.white, 1.2f, 0.42f);
                    break;

                case Tool.Gather:
                    if (Grid.crop[i] == 4)
                    {
                        Game.Inv.crop += 2;
                        Game.Inv.seed += 1;
                        Game.Stats.harvested += 2;
                        Grid.crop[i] = 0;
                        Grid.watered[i] = false;
                        View.RefreshCell(ix, iz);
                        Game.Sfx("harvest");
                        Particles.Emit(cc + Vector3.up * 0.3f, H("ffb23c"), 9, 1.8f, 0.55f, 0.085f, 6f, 2.8f);
                        PixelVfxSystem.Play(VfxKind.HarvestSparkle, cc + Vector3.up * 0.42f, Color.white, 1.25f, 0.44f);
                        PhysicsDrops.Spawn(cc, DropKind.Crop, 2, "+2", H("ffba42"));
                        PhysicsDrops.Spawn(cc, DropKind.Seed, 1);
                        Game.Toast(Loc.F("t_harvest", 2, 1));
                    }
                    else if (Grid.crop[i] >= 1) Fail("f_not_ready");
                    else if (o == ObjType.Bush)
                    {
                        Game.Inv.fiber += 2;
                        Grid.obj[i] = ObjType.BushPicked;
                        Grid.regrowDay[i] = Game.Clock.day + 2;
                        View.RefreshCell(ix, iz);
                        if (View != null && View.Chunks != null) PhysicsDrops.Wobble(View.Chunks.GetCellVisual(ix, iz), Pos, 1.1f);
                        Game.Sfx("harvest", 0.8f);
                        Particles.Emit(cc + Vector3.up * 0.3f, H("8fce5a"), 6, 1.4f, 0.45f, 0.08f, 6f, 2.2f);
                        PixelVfxSystem.Play(VfxKind.HarvestSparkle, cc + Vector3.up * 0.35f, new Color(0.8f, 1f, 0.82f, 1f), 1.05f, 0.4f);
                        PhysicsDrops.Spawn(cc, DropKind.Berry, 2, "+2", H("ff7078"));
                        Game.Toast(Loc.F("t_fiber", 2));
                    }
                    else if (o == ObjType.BushPicked) Fail("f_bush_wait");
                    else if (o == ObjType.Tree || o == ObjType.Rock || o == ObjType.Tree) Fail("f_tool_none");
                    break;

                case Tool.Axe:
                    if (o == ObjType.Tree)
                    {
                        Grid.hp[i]--;
                        Game.Inv.wood += 1;
                        Game.Stats.chopped++;
                        Game.Sfx("chop");
                        Particles.Emit(cc + Vector3.up * 0.8f, H("b8834f"), 6, 1.6f, 0.45f, 0.085f, 7f, 2.4f);
                        PixelVfxSystem.Play(VfxKind.ChopBurst, cc + Vector3.up * 0.85f, new Color(1f, 0.93f, 0.8f, 1f), 1.2f, 0.34f);
                        PhysicsDrops.Spawn(cc, DropKind.Wood, 1, "+1", H("e2b074"));
                        if (Grid.hp[i] == 0)
                        {
                            Grid.obj[i] = ObjType.Stump;
                            Grid.regrowDay[i] = Game.Clock.day + 3;
                            Game.Inv.wood += 1;
                            View.RefreshCell(ix, iz);
                            Particles.Emit(cc + Vector3.up * 1.2f, H("4a8a45"), 10, 2.2f, 0.6f, 0.09f, 6f, 2.6f);
                            PixelVfxSystem.Play(VfxKind.ChopBurst, cc + Vector3.up * 0.95f, new Color(1f, 0.96f, 0.86f, 1f), 1.45f, 0.42f);
                            PhysicsDrops.Spawn(cc, DropKind.Wood, 2);
                            Game.Toast(Loc.T("t_tree_down"));
                        }
                        else
                        {
                            if (View != null && View.Chunks != null) PhysicsDrops.Wobble(View.Chunks.GetCellVisual(ix, iz), Pos, 0.95f);
                            Game.Toast(Loc.F("t_wood", 1));
                        }
                    }
                    else if (o == ObjType.Rock)
                    {
                        Grid.hp[i]--;
                        Game.Inv.stone += 1;
                        Game.Sfx("chop");
                        Particles.Emit(cc + Vector3.up * 0.4f, H("a2a8b0"), 6, 1.7f, 0.45f, 0.085f, 7f, 2.4f);
                        PixelVfxSystem.Play(VfxKind.ChopBurst, cc + Vector3.up * 0.5f, new Color(0.92f, 0.96f, 1f, 1f), 1.1f, 0.34f);
                        PhysicsDrops.Spawn(cc, DropKind.Stone, 1, "+1", H("cbd2da"));
                        if (Grid.hp[i] == 0)
                        {
                            Grid.obj[i] = ObjType.RockSmall;
                            Grid.regrowDay[i] = Game.Clock.day + 4;
                            Game.Inv.stone += 1;
                            View.RefreshCell(ix, iz);
                            PhysicsDrops.Spawn(cc, DropKind.Stone, 2);
                            Game.Toast(Loc.T("t_rock_down"));
                        }
                        else
                        {
                            if (View != null && View.Chunks != null) PhysicsDrops.Wobble(View.Chunks.GetCellVisual(ix, iz), Pos, 0.8f);
                            Game.Toast(Loc.F("t_stone", 1));
                        }
                    }
                    else Fail("f_tool_none");
                    break;
            }
        }

        void SwingAt(Vector3 target)
        {
            Vector3 d = target - new Vector3(Pos.x, 0f, Pos.z);
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            swing = 1f;
        }

        void Fail(string key)
        {
            if (failCd > 0f) return;
            failCd = 1.1f;
            Game.Toast(Loc.T(key));
            Game.Sfx("click", 0.45f);
        }

        // ------------------------------------------------------------------ etkilesim
        public void Interact(Vector2Int cell)
        {
            if (interactCd > 0f) return;
            interactCd = 0.8f;
            int i = Grid.Idx(cell.x, cell.y);
            ObjType o = Grid.obj[i];
            Vector3 cc = Cfg.CellCenter(cell.x, cell.y);
            cc.y = GroundY(cc.x, cc.z);
            if (o == ObjType.Tent)
            {
                SwingAt(cc);
                Game.BeginSleep();
            }
            else if (o == ObjType.Campfire)
            {
                Game.Toast(Loc.T("m_campfire"));
                Game.Sfx("place", 0.6f);
                Particles.Emit(cc + Vector3.up * 0.5f, H("ffb23c"), 5, 0.6f, 0.8f, 0.07f, -1.5f, 1.8f);
                if (Game.RotMode && Hp < Cfg.MaxHp) Hp = Mathf.Min(Cfg.MaxHp, Hp + 1);
            }
            else if (o == ObjType.Workbench)
            {
                Game.Toast(Loc.T("m_workbench"));
                Game.Sfx("click", 0.6f);
            }
        }

        void TryInteractNearest()
        {
            Vector2Int pc = Cfg.CellOf(Pos);
            float best = 1.95f;
            Vector2Int bc = pc;
            bool found = false;
            for (int dz = -2; dz <= 2; dz++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int ix = pc.x + dx, iz = pc.y + dz;
                    if (!Grid.InPlay(ix, iz)) continue;
                    ObjType o = Grid.obj[Grid.Idx(ix, iz)];
                    if (!Cfg.IsInteractable(o)) continue;
                    Vector3 cc = Cfg.CellCenter(ix, iz);
                    float ddx = cc.x - Pos.x, ddz = cc.z - Pos.z;
                    float d = Mathf.Sqrt(ddx * ddx + ddz * ddz);
                    if (d < best) { best = d; bc = new Vector2Int(ix, iz); found = true; }
                }
            }
            if (found) Interact(bc);
        }

        // ------------------------------------------------------------------ hasar
        public void TakeHit(Vector3 fromDir)
        {
            if (Invuln > 0f) return;
            Invuln = 0.9f;
            Hp--;
            Flash = 1f;
            Game.Sfx("hurt");
            if (Game.Juice != null) Game.Juice.TriggerHurtFlash();
            if (Game.Combat != null) Game.Combat.AddTrauma(0.45f);
            if (Game.Run != null && Game.Run.Active && Game.Run.HasThorns && Game.Zombies != null)
            {
                Game.Zombies.DamageInRadius(Pos, 3.1f, Mathf.RoundToInt(4 * Game.Run.DamageMul), 10f, null);
                PixelVfxSystem.PlayClip("arcane/mana-burst", Pos + Vector3.up * 0.5f, Cfg.Hex("ff5a6c"), 2.1f, 0.34f);
            }
            if (Game.Combat != null && Game.Combat.Numbers != null) Game.Combat.Numbers.Spawn(Pos, "-1", H("ff5a4a"));
            Vector3 d = new Vector3(Pos.x - fromDir.x, 0f, Pos.z - fromDir.z);
            if (d.sqrMagnitude > 0.001f) d.Normalize();
            knockVel = d * 5.5f;
            knockTimer = 0.16f;
            Particles.Emit(Pos + Vector3.up * 0.7f, H("ff5a4a"), 6, 1.6f, 0.4f, 0.08f, 5f, 2f);
            if (Hp <= 0)
            {
                if (Game.Run != null && Game.Run.Active)
                {
                    Game.UI.ScreenFlash = 1f;
                    Game.Run.EndRun(false);
                    return;
                }
                Hp = Cfg.MaxHp;
                Teleport(Game.CampSpawnPoint());
                Game.Toast(Loc.T("m_ko"));
                Game.UI.ScreenFlash = 1f;
            }
        }

        public void Teleport(Vector3 p)
        {
            p.y = GroundY(p.x, p.z);
            Pos = p;
            transform.position = p;
            knockTimer = 0f;
            knockVel = Vector3.zero;
            if (Mega != null) Mega.Reset();
            if (View != null) View.EnsureChunksAround(p);
        }

        // ------------------------------------------------------------------ animasyon (16-Frame Megabonk Action Sheet!)
        void UpdateAnim(float dt)
        {
            swing = Mathf.Max(0f, swing - dt * 4.8f);
            bool hurt = Flash > 0f;
            bool dashing = Game != null && Game.Combat != null && Game.Combat.Dashing;
            Vector3 face = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            float sideDot = (Game != null && Game.Cam != null) ? Vector3.Dot(face, Game.Cam.transform.right) : face.x;
            if (sideDot < -0.06f) playerFlipX = true;
            else if (sideDot > 0.06f) playerFlipX = false;

            float jumpY = (Game != null && Game.Run != null && Game.Run.Active && Mega != null) ? Mega.HeightY : 0f;
            if (playerShadowTr != null)
            {
                float shS = Mathf.Clamp(1f - jumpY * 0.14f, 0.38f, 1f);
                playerShadowTr.localScale = new Vector3(2.08f * 0.82f * 0.56f * shS, 1f, 2.08f * 0.52f * 0.56f * shS);
            }

            int col, row;
            int rows = useActionSheet ? 4 : 3;
            Vector3 locPos = new Vector3(0f, jumpY, 0f);
            Vector3 locScale = Vector3.one;
            float tiltZ = 0f;

            if (useActionSheet)
            {
                HeroAnimPose pose = (Game != null && Game.Run != null && Game.Run.Active && Mega != null)
                    ? Mega.CurrentPose(hurt, swing > 0f)
                    : (hurt ? HeroAnimPose.Hurt : swing > 0f ? HeroAnimPose.Slash : moving ? HeroAnimPose.Run : HeroAnimPose.Idle);

                switch (pose)
                {
                    case HeroAnimPose.Run:
                        row = 0; col = Mathf.FloorToInt(walkPhase) & 3;
                        float hop = Mathf.Abs(Mathf.Sin(walkPhase * Mathf.PI * 0.5f));
                        locPos.y += hop * 0.06f;
                        tiltZ = -Mathf.Clamp(moveVelX, -1f, 1f) * 5.5f;
                        break;
                    case HeroAnimPose.JumpUp:
                        row = 1; col = 0;
                        locScale = new Vector3(0.94f, 1.10f, 1f);
                        break;
                    case HeroAnimPose.AirApex:
                        row = 1; col = 1;
                        break;
                    case HeroAnimPose.Fall:
                        row = 1; col = 2;
                        locScale = new Vector3(0.96f, 1.06f, 1f);
                        break;
                    case HeroAnimPose.Land:
                        row = 1; col = 3;
                        locScale = new Vector3(1.16f, 0.84f, 1f);
                        break;
                    case HeroAnimPose.Slide:
                        row = 2; col = 0;
                        locPos.y -= 0.08f;
                        locScale = new Vector3(1.08f, 0.94f, 1f);
                        break;
                    case HeroAnimPose.SlamDive:
                        row = 2; col = 1;
                        locScale = new Vector3(0.92f, 1.16f, 1f);
                        break;
                    case HeroAnimPose.Hurt:
                        row = 2; col = 2;
                        float sq = Mathf.Sin(Flash * Mathf.PI);
                        locScale = new Vector3(1f + sq * 0.16f, 1f - sq * 0.12f, 1f);
                        break;
                    case HeroAnimPose.Slash:
                        row = 3;
                        col = swing > 0.72f ? 0 : swing > 0.42f ? 1 : swing > 0.16f ? 2 : 3;
                        float punch = Mathf.Sin(swing * Mathf.PI);
                        locPos += new Vector3(swingDir.x * punch * 0.22f, punch * 0.04f, swingDir.z * punch * 0.22f);
                        locScale = new Vector3(1f + punch * 0.10f, 1f - punch * 0.05f, 1f);
                        break;
                    default: // Idle
                        row = 2; col = 3;
                        float br = Mathf.Sin(Time.time * 3.4f);
                        locScale = new Vector3(1f - br * 0.02f, 1f + br * 0.025f, 1f);
                        break;
                }
                if (dashing) locScale = new Vector3(1.16f, 0.88f, 1f);
            }
            else
            {
                if (hurt) { row = 2; col = 0; }
                else if (swing > 0f) { row = 1; col = swing > 0.52f ? 2 : 3; }
                else if (dashing) { row = 1; col = 1; }
                else if (moving) { row = 0; col = Mathf.FloorToInt(walkPhase) & 3; }
                else { row = 1; col = 0; }
            }

            visual.localPosition = locPos;
            visual.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            visual.localScale = locScale;
            Color em = hurt ? new Color(Flash * 0.65f, Flash * 0.22f, Flash * 0.18f, 0f)
                : (Mega != null && Mega.Slamming ? new Color(0.65f, 0.32f, 0.06f, 0f) : Color.black);
            Color heroTint = HeroCatalog.Current.spriteTint;
            PixelSprites.SetCell(playerSpriteR, col, row, 4, rows, playerFlipX, heroTint, em);
        }
    }
}
