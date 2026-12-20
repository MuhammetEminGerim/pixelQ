using UnityEngine;

namespace Filiz
{
    public enum FishPhase { Idle, Waiting, Reeling }

    /// <summary>LIFE-03: Relaxing pond fishing system integrated with PondFishSystem hotspots, weather/time species, and chill timing bar.</summary>
    public class FishingSystem : MonoBehaviour
    {
        public static FishingSystem I { get; private set; }

        GameBootstrap g;
        FishPhase phase = FishPhase.Idle;
        Vector3 bobberPos;
        GameObject bobberGo;
        float waitTimer, reelPos, reelDir, greenMin, greenMax, progress;
        bool hotspotBoost;
        string hookedFishId;
        public int TotalCaught;

        public FishPhase Phase { get { return phase; } }
        public bool IsFishing { get { return phase != FishPhase.Idle; } }

        public void Init(GameBootstrap game)
        {
            I = this;
            g = game;
            BuildBobber();
        }

        void BuildBobber()
        {
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Bobber" };
            string[] art = {
                "..oooo..",
                ".orrrro.",
                ".orrrro.",
                ".owwwwo.",
                ".owwwwo.",
                "..oooo..",
                "...oo...",
                "........"
            };
            Color32 o = new Color32(27, 24, 40, 255), r = new Color32(236, 76, 62, 255), w = new Color32(248, 246, 238, 255);
            var px = new Color32[64];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    char c = art[y][x];
                    if (c == 'o') px[(7 - y) * 8 + x] = o;
                    else if (c == 'r') px[(7 - y) * 8 + x] = r;
                    else if (c == 'w') px[(7 - y) * 8 + x] = w;
                }
            tex.SetPixels32(px); tex.Apply();

            bobberGo = new GameObject("FishBobber");
            bobberGo.transform.SetParent(transform, false);
            bobberGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            bobberGo.AddComponent<MeshFilter>().sharedMesh = PixelSprites.UnitSpriteQuad;
            var mr = bobberGo.AddComponent<MeshRenderer>();
            Material m = new Material(MatLib.SpriteBlend(tex)) { name = "BobberMat", renderQueue = 3030 };
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            bobberGo.SetActive(false);
        }

        public bool TryCastAt(Vector3 waterPoint)
        {
            if (g == null || phase != FishPhase.Idle) return false;
            if (!g.HasRod)
            {
                g.Toast(Loc.T("f_need_rod"));
                g.Sfx("click", 0.5f);
                return false;
            }
            Vector2Int wc = Cfg.CellOf(waterPoint);
            if (!g.Grid.InPlay(wc.x, wc.y) || g.Grid.terrain[g.Grid.Idx(wc.x, wc.y)] != Terrain.Water) return false;
            float dist = Vector2.Distance(new Vector2(g.Player.Pos.x, g.Player.Pos.z), new Vector2(waterPoint.x, waterPoint.z));
            if (dist > 4.6f) { g.Toast(Loc.T("f_far")); return false; }

            bobberPos = new Vector3(waterPoint.x, 0.04f, waterPoint.z);
            Vector3 fp;
            hotspotBoost = g.PondFish != null && g.PondFish.TryGetActiveFishSpot(bobberPos, 3.2f, out fp);
            waitTimer = hotspotBoost ? Random.Range(0.75f, 1.35f) : Random.Range(1.2f, 2.2f);
            hookedFishId = RollFish(hotspotBoost);
            phase = FishPhase.Waiting;
            if (bobberGo != null) { bobberGo.transform.position = bobberPos; bobberGo.SetActive(true); }
            g.Player.CancelAuto();
            g.Player.CancelBuild();
            Vector3 d = bobberPos - g.Player.Pos;
            if (d.sqrMagnitude > 0.01f) g.Player.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            g.Sfx("water", 0.85f);
            PixelVfxSystem.Play(VfxKind.WaterSplash, bobberPos + Vector3.up * 0.1f, Color.white, 1.0f, 0.36f);
            return true;
        }

        public bool TryCastNearestWater(Vector3 playerPos)
        {
            Vector2Int pc = Cfg.CellOf(playerPos);
            Vector3 best = Vector3.zero;
            float bestD = 99f;
            for (int dz = -3; dz <= 3; dz++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int ix = pc.x + dx, iz = pc.y + dz;
                    if (!g.Grid.InPlay(ix, iz) || g.Grid.terrain[g.Grid.Idx(ix, iz)] != Terrain.Water) continue;
                    Vector3 cc = Cfg.CellCenter(ix, iz);
                    float d = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(cc.x, cc.z));
                    if (d < bestD && d <= 3.6f) { bestD = d; best = cc; }
                }
            return bestD < 50f && TryCastAt(best);
        }

        string RollFish(bool hotspot)
        {
            bool rainy = g.Weather != null && (g.Weather.Current == WeatherKind.Rainy || g.Weather.Current == WeatherKind.Stormy);
            bool night = g.Clock != null && g.Clock.NightAmount > 0.45f;
            float r = Random.value;
            if (hotspot && r < 0.22f) return "fish_koi";
            if (night && r < 0.42f) return "fish_moon";
            if (rainy && r < 0.45f) return "fish_eel";
            if (r < 0.38f) return "fish_carp";
            if (r < 0.72f) return "fish_perch";
            return "fish_trout";
        }

        public void Cancel()
        {
            phase = FishPhase.Idle;
            if (bobberGo != null) bobberGo.SetActive(false);
        }

        public void DebugEnterReel(Vector3 waterPoint, string fishId = "fish_trout")
        {
            bobberPos = new Vector3(waterPoint.x, 0.04f, waterPoint.z);
            hookedFishId = fishId;
            if (bobberGo != null) { bobberGo.transform.position = bobberPos; bobberGo.SetActive(true); }
            StartReeling();
        }

        public string DebugCompleteCatch()
        {
            if (phase == FishPhase.Idle) hookedFishId = "fish_carp";
            string id = hookedFishId;
            CompleteCatch();
            return id;
        }

        void StartReeling()
        {
            phase = FishPhase.Reeling;
            reelPos = 0.15f;
            reelDir = 1f;
            float bonus = g.Collection != null ? g.Collection.FishingZoneBonus : 0f;
            float halfW = Mathf.Clamp(0.17f + bonus * 0.5f, 0.15f, 0.28f);
            float center = Random.Range(0.35f, 0.65f);
            greenMin = center - halfW;
            greenMax = center + halfW;
            progress = 0.35f;
            g.Sfx("harvest", 0.8f);
            PixelVfxSystem.Play(VfxKind.WaterSplash, bobberPos + Vector3.up * 0.12f, Color.white, 1.3f, 0.42f);
        }

        void CompleteCatch()
        {
            string id = string.IsNullOrEmpty(hookedFishId) ? "fish_carp" : hookedFishId;
            phase = FishPhase.Idle;
            if (bobberGo != null) bobberGo.SetActive(false);
            TotalCaught++;
            if (g.Economy != null) g.Economy.AddItem(id, 1);
            if (g.Collection != null) g.Collection.Discover(id);
            g.Sfx("grow", 0.95f);
            PhysicsDrops.Spawn(bobberPos, DropKind.Crop, 1, "+1", Cfg.Hex("7cdcf8"));
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, bobberPos + Vector3.up * 0.35f, Color.white, 1.3f, 0.45f);
            g.Toast(Loc.F("t_fish_caught", g.Economy != null ? g.Economy.ItemName(id) : id));
        }

        public void Tick(float dt)
        {
            if (phase == FishPhase.Idle || g == null) return;
            if (bobberGo != null && g.Cam != null)
            {
                float bob = phase == FishPhase.Reeling ? Mathf.Sin(Time.time * 18f) * 0.06f : Mathf.Sin(Time.time * 3.5f) * 0.03f;
                bobberGo.transform.position = bobberPos + new Vector3(0f, bob, 0f);
                bobberGo.transform.rotation = g.Cam.transform.rotation;
            }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { Cancel(); return; }

            if (phase == FishPhase.Waiting)
            {
                waitTimer -= dt;
                if (waitTimer <= 0f) StartReeling();
                return;
            }

            // Reeling phase: smooth chill oscillating marker — click or Space inside green zone!
            reelPos += reelDir * dt * 1.15f;
            if (reelPos >= 0.98f) { reelPos = 0.98f; reelDir = -1f; }
            if (reelPos <= 0.02f) { reelPos = 0.02f; reelDir = 1f; }
            progress = Mathf.Max(0.15f, progress - dt * 0.06f);

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || (Input.GetMouseButtonDown(0) && !g.PointerOverUI))
            {
                if (reelPos >= greenMin && reelPos <= greenMax)
                {
                    progress += 0.42f;
                    g.Sfx("harvest", 0.7f);
                    PixelVfxSystem.Play(VfxKind.WaterSplash, bobberPos + Vector3.up * 0.1f, Color.white, 1.1f, 0.32f);
                    if (progress >= 1f) CompleteCatch();
                }
                else
                {
                    progress = Mathf.Max(0.15f, progress - 0.12f);
                    g.Sfx("click", 0.45f);
                }
            }
        }

        public void DrawUI(GameUI ui, float vw, float vh)
        {
            if (phase == FishPhase.Idle || ui == null) return;
            float w = 640f, h = phase == FishPhase.Reeling ? 128f : 74f;
            float x = (vw - w) * 0.5f, y = vh - 266f;
            ui.DrawBox(new Rect(x, y, w, h), new Color(0.075f, 0.085f, 0.115f, 0.94f), Cfg.Hex("74d4f8"), 2.5f);
            ui.DrawIcon("fish", new Rect(x + 16f, y + 14f, 40f, 40f));

            if (phase == FishPhase.Waiting)
            {
                ui.DrawLabel(new Rect(x + 68f, y + 16f, w - 88f, 40f), Loc.T(hotspotBoost ? "fish_wait_hot" : "fish_wait"), 20, new Color(1f, 0.96f, 0.88f, 1f), TextAnchor.MiddleLeft, true);
                return;
            }

            ui.DrawLabel(new Rect(x + 68f, y + 10f, w - 88f, 30f), Loc.T("fish_reel"), 19, Cfg.Hex("ffe068"), TextAnchor.MiddleLeft, true);
            // Timing bar
            Rect bar = new Rect(x + 24f, y + 50f, w - 48f, 28f);
            ui.DrawBox(bar, new Color(0.04f, 0.05f, 0.07f, 0.95f), new Color(1f, 1f, 1f, 0.18f), 1.5f);
            Rect gz = new Rect(bar.x + bar.width * greenMin, bar.y + 3f, bar.width * (greenMax - greenMin), bar.height - 6f);
            ui.DrawBox(gz, new Color(0.28f, 0.72f, 0.36f, 0.95f), Cfg.Hex("a8f4b0"), 1.5f);
            float mx = bar.x + bar.width * reelPos;
            ui.DrawBox(new Rect(mx - 6f, bar.y - 4f, 12f, bar.height + 8f), new Color(1f, 0.96f, 0.84f, 1f), Cfg.Hex("1b1828"), 1.5f);

            // Catch progress fill bar below
            Rect pr = new Rect(x + 24f, y + 90f, w - 48f, 18f);
            ui.DrawBox(pr, new Color(0.04f, 0.05f, 0.07f, 0.9f), new Color(1f, 1f, 1f, 0.12f), 1f);
            ui.DrawBox(new Rect(pr.x + 2f, pr.y + 2f, (pr.width - 4f) * Mathf.Clamp01(progress), pr.height - 4f), Cfg.Hex("62c8f4"), Color.clear, 0f);
        }
    }
}
