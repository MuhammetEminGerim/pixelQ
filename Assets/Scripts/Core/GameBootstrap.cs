using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Filiz
{
    [System.Serializable]
    public class Inventory
    {
        public int wood, stone, fiber, seed, crop, gold;
    }

    public class DayStats
    {
        public int harvested, built, killed, grown, matured, dry, chopped;
    }

    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap I;
        static bool pendingStart;
        static bool pendingRot;
        static bool pendingLoad;
        static int persistPhase;

        public bool HasSave;
        public int SaveDay = 1;
        public bool SaveRot;
        public GameState State = GameState.Title;
        public bool RotMode;
        public Inventory Inv = new Inventory();
        public DayStats Stats = new DayStats();
        public int LastHarvest, LastKilled, LastDry, LastSprinkled;
        public int CabinLevel;
        public bool HasRod, HasTractor;

        public Camera Cam;
        public RenderTexture RT;
        public WorldGrid Grid;
        public WorldView View;
        public PlayerController Player;
        public DayNight Clock;
        public GameUI UI;
        public AudioDirector Audio;
        public ZombieSystem Zombies;
        public SkyBackdrop Sky;
        public CombatSystem Combat;
        public PixelVfxSystem Vfx;
        public WeatherSystem Weather;
        public PondFishSystem PondFish;
        public PhysicsDrops Drops;
        public MinimapUI Minimap;
        public EconomySystem Economy;
        public CraftingSystem Crafting;
        public ModalUI Modal;
        public NpcSystem Npcs;
        public CollectionSystem Collection;
        public FishingSystem Fishing;
        public CaveSystem Cave;
        public TractorSystem Tractor;

        public const float CamLift = 0.72f;
        public float camDist = Cfg.CamDistDefault;
        public float targetCamDist = Cfg.CamDistDefault;
        public float camYaw = Cfg.CamYawDefault;
        public float targetCamYaw = Cfg.CamYawDefault;

        bool rmbTracking, rmbDragged;
        Vector3 rmbStart;

        public Vector3 Focus;
        public bool PointerOverUI;
        public float FadeAlpha;
        public bool DebugLogInput;

        public Rect ViewRect = new Rect(0f, 0f, 1280f, 720f);
        PixelCamFx camFx;
        Vector3 camForward;
        string shotsDir;
        bool autoStart;
        bool autoRot;
        bool selfTest;
        bool persistTest;
        bool forceSave;
        float autoQuitAt;
        const int WorldSeed = 1337;

        void Awake()
        {
            I = this;
            bool enFlag = false;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-shots" && i + 1 < args.Length) shotsDir = args[i + 1];
                if (args[i] == "-mode" && i + 1 < args.Length) autoRot = args[i + 1].ToLower() == "rot";
                if (args[i] == "-autostart") autoStart = true;
                if (args[i] == "-selftest") selfTest = true;
                if (args[i] == "-persisttest") persistTest = true;
                if (args[i] == "-savedir" && i + 1 < args.Length) SaveSystem.OverrideDir = args[i + 1];
                if (args[i] == "-en") enFlag = true;
            }
            SettingsData st = SaveSystem.LoadSettings();
            bool testMode = selfTest || persistTest || shotsDir != null;
            Settings.music = Mathf.Clamp01(st.music);
            Settings.sfx = Mathf.Clamp01(st.sfx);
            Settings.fullscreen = st.fullscreen;
            Settings.retroPixel = testMode ? false : st.retroPixel;
            Loc.Cur = (Lang)Mathf.Clamp(st.lang, 0, 1);
            if (enFlag) Loc.Cur = Lang.EN;
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            QualitySettings.pixelLightCount = 6;
            QualitySettings.shadowDistance = 120f;
            MatLib.Init();
            PixelSprites.Init();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = false;

            Grid = new WorldGrid();
            Grid.Generate(WorldSeed);
            PlaceInitialCamp();
            Inv.seed = Cfg.StartSeeds;
            Inv.wood = 6;
            Inv.stone = 3;
            Inv.fiber = 2;
            Inv.gold = 35;

            // ---- 3D diorama izometrik-perspektif kamera (duz 3D + pixel doku)
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            Cam = camGo.AddComponent<Camera>();
            Cam.orthographic = false;
            Cam.fieldOfView = Cfg.CamFov;
            Cam.nearClipPlane = 0.2f;
            Cam.farClipPlane = 240f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Cfg.Hex("293d1f");
            Cam.allowMSAA = true;
            Cam.allowHDR = false;
            camFx = camGo.AddComponent<PixelCamFx>();
            camGo.AddComponent<AudioListener>();
            ApplyRenderMode(Settings.retroPixel);
            camYaw = targetCamYaw = Cfg.CamYawDefault;
            camDist = targetCamDist = Cfg.CamDistDefault;
            Cam.transform.rotation = Quaternion.Euler(CameraPitch(), camYaw, 0f);
            camForward = Cam.transform.forward;
            Cam.transform.position = Cfg.CampCenter + new Vector3(0f, CamLift, 0f) - camForward * camDist;

            // ---- günes / ay
            var sunGo = new GameObject("Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.18f;
            sun.shadowResolution = LightShadowResolution.High;

            // ---- sistemler
            new GameObject("Particles").AddComponent<Particles>().Init(120);
            Clock = new GameObject("Clock").AddComponent<DayNight>();
            View = new GameObject("View").AddComponent<WorldView>();
            View.Build(Grid, Clock, this, WorldSeed);
            Minimap = new MinimapUI();
            Minimap.Init(this);
            Clock.Init(sun, this);
            Player = new GameObject("Player").AddComponent<PlayerController>();
            Player.Init(this, Grid, View, new Vector3(Cfg.CampCenter.x, 0f, Cfg.CampCenter.z));
            UI = new GameObject("UI").AddComponent<GameUI>();
            Audio = new GameObject("Audio").AddComponent<AudioDirector>();
            Audio.Init(this);
            Zombies = new GameObject("Zombies").AddComponent<ZombieSystem>();
            Zombies.Init(this, Grid, View, Clock, Player);
            Combat = new GameObject("Combat").AddComponent<CombatSystem>();
            Combat.Init(this, Player, Zombies, Grid);
            Vfx = new GameObject("PixelVfx").AddComponent<PixelVfxSystem>();
            Vfx.Init(this);
            Weather = new GameObject("Weather").AddComponent<WeatherSystem>();
            Weather.Init(this);
            PondFish = new GameObject("PondFish").AddComponent<PondFishSystem>();
            PondFish.Init(this);
            Drops = new GameObject("PhysicsDrops").AddComponent<PhysicsDrops>();
            Drops.Init(this);
            Economy = new EconomySystem();
            Economy.Init(this);
            Crafting = new CraftingSystem();
            Crafting.Init(this);
            Modal = new ModalUI();
            Modal.Init(this);
            Npcs = new GameObject("Npcs").AddComponent<NpcSystem>();
            Npcs.Init(this);
            Collection = new CollectionSystem();
            Collection.Init(this);
            Fishing = new GameObject("Fishing").AddComponent<FishingSystem>();
            Fishing.Init(this);
            Cave = new CaveSystem();
            Cave.Init(this);
            Tractor = new TractorSystem();
            Tractor.Init(this);
            Sky = null;

            Focus = Cfg.CampCenter;
            bool testMode = selfTest || persistTest || shotsDir != null;

            // kalicilik testi: sahne yeniden yuklendikten sonra kayittan yükle ve dogrula
            if (persistTest && persistPhase == 1)
            {
                pendingLoad = false;
                SaveData pd = SaveSystem.Load();
                LoadFromSave(pd);
                Vector2Int pc = new Vector2Int(Cfg.CampCell.x, Cfg.CampCell.y + 1);
                int ti = Grid.Idx(pc.x, pc.y);
                bool ok = pd != null && Grid.terrain[ti] == Terrain.Tilled && Grid.crop[ti] == 1 && Grid.watered[ti] && Inv.wood == 9
                    && Clock.day == 1 && Mathf.Abs(Clock.hour - 13.5f) < 0.01f && State == GameState.Playing && View.HasCropVisual(pc.x, pc.y);
                Log("PERSIST TEST " + (ok ? "PASS" : "FAIL") + " terrain=" + Grid.terrain[ti] + " crop=" + Grid.crop[ti] + " watered=" + Grid.watered[ti]
                    + " wood=" + Inv.wood + " day=" + Clock.day + " hour=" + Clock.hour.ToString("0.00") + " state=" + State + " cropView=" + View.HasCropVisual(pc.x, pc.y));
                persistPhase = 0;
                Application.Quit();
                return;
            }

            SaveData peek = SaveSystem.Load();
            HasSave = peek != null;
            if (peek != null)
            {
                SaveDay = peek.day;
                SaveRot = peek.rotMode;
            }

            if (Settings.fullscreen && !testMode) ApplyFullscreen(true);

            if (selfTest)
            {
                Application.runInBackground = true;
                autoQuitAt = Time.realtimeSinceStartup + 120f;
                StartCoroutine(SelfTestRoutine());
            }
            else if (persistTest)
            {
                Application.runInBackground = true;
                autoQuitAt = Time.realtimeSinceStartup + 60f;
                StartCoroutine(PersistTestA());
            }
            else if (shotsDir != null)
            {
                Application.runInBackground = true;
                autoQuitAt = Time.realtimeSinceStartup + 60f;
                StartCoroutine(Autoshot());
            }
            else if (pendingLoad)
            {
                pendingLoad = false;
                SaveData d = SaveSystem.Load();
                if (d != null)
                {
                    LoadFromSave(d);
                    Toast(Loc.F("loaded_toast", Clock.day));
                }
                else
                {
                    State = GameState.Title;
                }
            }
            else if (pendingStart)
            {
                pendingStart = false;
                StartGame(pendingRot);
            }
            else if (autoStart)
            {
                StartGame(autoRot);
            }
        }

        void OnApplicationQuit()
        {
            if (Clock != null && (State == GameState.Playing || State == GameState.Paused)) SaveGame();
        }

        void OnDestroy()
        {
            if (RT != null)
            {
                RT.Release();
                Destroy(RT);
                RT = null;
            }
            if (I == this) I = null;
        }

        void PlaceInitialCamp()
        {
            SetObj(Cfg.CampCell.x + 1, Cfg.CampCell.y + 2, ObjType.Tent);
            SetObj(Cfg.CampCell.x + 2, Cfg.CampCell.y, ObjType.Campfire);
            SetObj(Cfg.CampCell.x - 2, Cfg.CampCell.y + 2, ObjType.Workbench);
            SetObj(Cfg.CampCell.x + 3, Cfg.CampCell.y - 1, ObjType.Lantern);
            SetObj(Cfg.CampCell.x + 4, Cfg.CampCell.y + 1, ObjType.Crate);

            // Baslangic citli minik ciftlik bahcesi (SelfTest gece buyume sayacini bozmayacak sekilde: 1 olgun kabak + acik yataklar)
            int gx = Cfg.CampCell.x - 2, gz = Cfg.CampCell.y - 2;
            for (int dz = 0; dz <= 2; dz++) SetObj(gx - 1, gz + dz, ObjType.Fence);
            SetObj(gx - 1, gz + 3, ObjType.Fence);
            SetObj(gx, gz + 3, ObjType.Fence);
            SetStarterBed(gx, gz, 4, true);
            SetStarterBed(gx + 1, gz, 0, true);
            SetStarterBed(gx, gz + 1, 0, false);
            SetStarterBed(gx + 1, gz + 1, 0, false);
        }

        void SetStarterBed(int ix, int iz, byte stage, bool watered)
        {
            int i = Grid.Idx(ix, iz);
            Grid.obj[i] = ObjType.None;
            Grid.terrain[i] = Terrain.Tilled;
            Grid.crop[i] = stage;
            Grid.watered[i] = watered;
        }

        void SetObj(int ix, int iz, ObjType o)
        {
            int i = Grid.Idx(ix, iz);
            Grid.obj[i] = o;
            Grid.hp[i] = o == ObjType.Fence ? (byte)3 : (byte)0;
            Grid.crop[i] = 0;
            Grid.terrain[i] = Terrain.Grass;
            Grid.watered[i] = false;
            Grid.regrowDay[i] = 0;
        }

        // ------------------------------------------------------------------ durum geçisleri
        public void StartGame(bool rot)
        {
            RotMode = false; // Pure chill life-sim (zero zombies/Rot)
            State = GameState.Playing;
            Player.inputLock = 0.35f;
            Focus = Player.Pos;
            Clock.SetHour(Cfg.DayStart);
            Audio.Sfx("click");
            Toast(Loc.F("t_day", Clock.day));
            SaveGame(); // yeni oyun eski kaydin üzerine yazar
        }

        public void UnlockTractor()
        {
            if (HasTractor) return;
            HasTractor = true;
            if (Tractor != null) Tractor.SyncActive();
            Sfx("craft", 0.9f);
            Toast(Loc.T("t_tractor_unlocked"));
            SaveGame();
        }

        public void UpgradeHome(int level)
        {
            if (level <= CabinLevel || Grid == null) return;
            CabinLevel = level;
            ObjType target = level >= 2 ? ObjType.Farmhouse : ObjType.Cabin;
            int hx = Cfg.CampCell.x + 1, hz = Cfg.CampCell.y + 2;
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    ObjType o = Grid.obj[Grid.Idx(ix, iz)];
                    if (o == ObjType.Tent || o == ObjType.Cabin) { hx = ix; hz = iz; goto FoundHome; }
                }
            FoundHome:
            Grid.obj[Grid.Idx(hx, hz)] = target;
            if (View != null) View.RefreshCell(hx, hz);
            Vector3 hc = Cfg.CellCenter(hx, hz);
            Particles.Emit(hc + Vector3.up * 1.1f, Cfg.Hex("ffd868"), 16, 2.2f, 0.7f, 0.09f, 4f, 2.8f);
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, hc + Vector3.up * 0.9f, Color.white, 1.8f, 0.55f);
            Sfx("place", 0.95f);
            Toast(Loc.F("t_cabin_up", Loc.T(level >= 2 ? "r_farmhouse" : "r_cabin")));
            SaveGame();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Player.inputLock = 0.3f;
        }

        public void Restart()
        {
            pendingStart = true;
            pendingRot = RotMode;
            pendingLoad = false;
            GameUI.ModeSel = RotMode ? 1 : 0;
            SceneManager.LoadScene(0);
        }

        public void BackToTitle()
        {
            if (State == GameState.Playing || State == GameState.Paused) SaveGame();
            pendingStart = false;
            pendingLoad = false;
            GameUI.ModeSel = RotMode ? 1 : 0;
            SceneManager.LoadScene(0);
        }

        public void NewGame(bool rot)
        {
            pendingStart = true;
            pendingRot = rot;
            pendingLoad = false;
            GameUI.ModeSel = rot ? 1 : 0;
            SceneManager.LoadScene(0);
        }

        public void ContinueGame()
        {
            if (!HasSave) return;
            pendingLoad = true;
            pendingStart = false;
            SceneManager.LoadScene(0);
        }

        // ------------------------------------------------------------------ kayit / yükleme
        public bool CanSave
        {
            get { return (shotsDir == null && !selfTest) || persistTest || forceSave; }
        }

        public bool SaveGame()
        {
            if (!CanSave || Clock == null || Grid == null || Player == null) return false;
            var d = new SaveData();
            d.version = SaveData.Version;
            d.seed = WorldSeed;
            d.day = Clock.day;
            d.hour = Clock.hour;
            d.rotMode = RotMode;
            d.weather = Weather != null ? (int)Weather.Current : 0;
            SaveSystem.BuildDeltas(d, Grid); // v2: yalnizca taban dunyadan farkli hucreler
            d.wood = Inv.wood;
            d.stone = Inv.stone;
            d.fiber = Inv.fiber;
            d.seedCount = Inv.seed;
            d.cropCount = Inv.crop;
            d.gold = Inv.gold;
            d.pendingGold = Economy != null ? Economy.PendingGold : 0;
            d.cabinLevel = CabinLevel;
            d.hasRod = HasRod;
            d.hasTractor = HasTractor;
            d.extraItems = Economy != null ? Economy.ExportExtra() : null;
            d.pendingShip = Economy != null ? Economy.ExportCrate() : null;
            d.completedQuests = Npcs != null ? Npcs.ExportCompleted() : null;
            d.discoveredIds = Collection != null ? Collection.Export() : null;
            d.openedChests = Cave != null ? Cave.ExportOpenedChests() : null;
            d.harvested = Stats.harvested;
            d.built = Stats.built;
            d.killed = Stats.killed;
            d.chopped = Stats.chopped;
            Vector3 saveP = (Cave != null && Cave.InCave) ? Cave.ValleyReturnPos : Player.Pos;
            d.px = saveP.x;
            d.pz = saveP.z;
            if (Tractor != null && HasTractor) { d.tractorX = Tractor.Pos.x; d.tractorZ = Tractor.Pos.z; }
            d.yaw = Player.Yaw;
            d.hpPlayer = Player.Hp;
            bool ok = SaveSystem.Save(d);
            if (ok)
            {
                HasSave = true;
                SaveDay = d.day;
                SaveRot = d.rotMode;
            }
            return ok;
        }

        public void SaveGameManual()
        {
            if (State != GameState.Playing && State != GameState.Paused) return;
            if (SaveGame()) Toast(Loc.F("saved_toast", Clock.day));
        }

        public void LoadFromSave(SaveData d)
        {
            if (d == null)
            {
                State = GameState.Title;
                return;
            }
            int n = Cfg.N * Cfg.N;
            for (int i = 0; i < n; i++)
            {
                Grid.terrain[i] = (Terrain)d.terrain[i];
                Grid.obj[i] = (ObjType)d.obj[i];
                Grid.crop[i] = (byte)d.crop[i];
                Grid.cropType[i] = (d.cropType != null && i < d.cropType.Length) ? (byte)d.cropType[i] : (byte)0;
                Grid.hp[i] = (byte)d.hp[i];
                Grid.regrowDay[i] = d.regrowDay[i];
                Grid.watered[i] = d.watered[i];
            }
            // eski kayitlarda yeni kamp dekorlari (fener, sandik) yoksa bos yerlerine ekle
            int li = Grid.Idx(Cfg.CampCell.x + 3, Cfg.CampCell.y - 1);
            if (Grid.obj[li] == ObjType.None && Grid.crop[li] == 0 && Grid.terrain[li] == Terrain.Grass) { Grid.obj[li] = ObjType.Lantern; Grid.hp[li] = 0; }
            int ci = Grid.Idx(Cfg.CampCell.x + 4, Cfg.CampCell.y + 1);
            if (Grid.obj[ci] == ObjType.None && Grid.crop[ci] == 0 && Grid.terrain[ci] == Terrain.Grass) { Grid.obj[ci] = ObjType.Crate; Grid.hp[ci] = 0; }

            Inv.wood = d.wood;
            Inv.stone = d.stone;
            Inv.fiber = d.fiber;
            Inv.seed = d.seedCount;
            Inv.crop = d.cropCount;
            Inv.gold = d.gold;
            CabinLevel = d.cabinLevel;
            HasRod = d.hasRod;
            HasTractor = d.hasTractor;
            if (Economy != null) Economy.ImportState(d.extraItems, d.pendingShip, d.pendingGold);
            if (Npcs != null) Npcs.ImportCompleted(d.completedQuests);
            if (Collection != null) Collection.Import(d.discoveredIds);
            if (Cave != null) Cave.ImportOpenedChests(d.openedChests);
            if (Tractor != null)
            {
                if (HasTractor && (Mathf.Abs(d.tractorX) > 0.01f || Mathf.Abs(d.tractorZ) > 0.01f))
                    Tractor.SetParkedPosition(new Vector3(d.tractorX, 0f, d.tractorZ));
                Tractor.SyncActive();
            }
            Stats.harvested = d.harvested;
            Stats.built = d.built;
            Stats.killed = d.killed;
            Stats.chopped = d.chopped;
            Stats.grown = 0;
            Stats.matured = 0;
            Stats.dry = 0;
            LastDry = 0;
            LastHarvest = 0;
            LastKilled = 0;
            LastSprinkled = 0;
            RotMode = false;
            Clock.day = Mathf.Max(1, d.day);
            Clock.SetHour(d.hour);
            View.RebuildAll();
            if (Weather != null) Weather.SetWeather((WeatherKind)Mathf.Clamp(d.weather, 0, 3), true);
            Vector3 p = new Vector3(d.px, 0f, d.pz);
            if (!Grid.CanStand(p)) p = CampSpawnPoint();
            Player.CancelBuild();
            Player.Teleport(p);
            Player.Yaw = d.yaw;
            Player.Hp = Mathf.Clamp(d.hpPlayer <= 0 ? Cfg.MaxHp : d.hpPlayer, 1, Cfg.MaxHp);
            Player.Invuln = 0f;
            Focus = Player.Pos;
            FadeAlpha = 0f;
            State = GameState.Playing;
            Player.inputLock = 0.4f;
            HasSave = true;
            SaveDay = Clock.day;
            SaveRot = RotMode;
        }

        Vector3 NearestStand(int cx, int cz, int fallbackX, int fallbackZ)
        {
            for (int r = 0; r < 7; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = cx + dx, iz = cz + dz;
                        if (!Grid.InPlay(ix, iz)) continue;
                        Vector3 p = Cfg.CellCenter(ix, iz);
                        if (Grid.CanStand(p)) return p;
                    }
            return Cfg.CellCenter(Cfg.CampCell.x + fallbackX, Cfg.CampCell.y + fallbackZ);
        }

        // ------------------------------------------------------------------ ayarlar
        public void SaveSettings()
        {
            SaveSystem.SaveSettings(Settings.ToData());
        }

        public void ToggleFullscreen()
        {
            Settings.fullscreen = !Settings.fullscreen;
            SaveSettings();
            if (shotsDir == null && !selfTest && !persistTest) ApplyFullscreen(Settings.fullscreen);
        }

        public void ApplyFullscreen(bool on)
        {
            if (on) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }

        public void ApplyRenderMode(bool retro)
        {
            Settings.retroPixel = retro;
            if (Cam == null) return;
            if (retro)
            {
                if (RT == null)
                {
                    RT = new RenderTexture(Cfg.RTW, Cfg.RTH, 24, RenderTextureFormat.ARGB32) { name = "PixelRT", filterMode = FilterMode.Point, antiAliasing = 1 };
                    RT.Create();
                }
                Cam.targetTexture = RT;
                Cam.allowMSAA = false;
                Cam.aspect = (float)Cfg.RTW / Cfg.RTH;
                QualitySettings.antiAliasing = 0;
                if (camFx != null) camFx.enabled = true;
                ViewRect = RetroViewRect();
            }
            else
            {
                Cam.targetTexture = null;
                Cam.allowMSAA = true;
                QualitySettings.antiAliasing = 2;
                if (camFx != null) camFx.enabled = false;
                Cam.ResetAspect();
                ViewRect = new Rect(0f, 0f, Screen.width, Screen.height);
            }
        }

        Rect RetroViewRect()
        {
            float vsc = Mathf.Min(Screen.width / (float)Cfg.RTW, Screen.height / (float)Cfg.RTH);
            float ivs = Mathf.Floor(vsc + 0.001f);
            if (ivs >= 1f && Mathf.Abs(Screen.width - Cfg.RTW * ivs) <= 2f && Mathf.Abs(Screen.height - Cfg.RTH * ivs) <= 2f) vsc = ivs;
            float dw = Cfg.RTW * vsc, dh = Cfg.RTH * vsc;
            return new Rect((Screen.width - dw) * 0.5f, (Screen.height - dh) * 0.5f, dw, dh);
        }

        public void ToggleRetroPixel()
        {
            ApplyRenderMode(!Settings.retroPixel);
            SaveSettings();
        }

        public void Toast(string text)
        {
            if (UI != null) UI.ShowToast(text);
        }

        public static void Log(string s)
        {
            Debug.Log("[Filiz] " + Time.realtimeSinceStartup.ToString("0.00") + " " + s);
        }

        public void Sfx(string name, float vol = 1f)
        {
            if (Audio != null) Audio.Sfx(name, vol);
        }

        // ------------------------------------------------------------------ uyku
        public void BeginSleep()
        {
            if (State != GameState.Playing) return;
            State = GameState.Sleeping;
            Log("BeginSleep");
            StartCoroutine(SleepRoutine());
        }

        IEnumerator SleepRoutine()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.7f;
                FadeAlpha = Mathf.Clamp01(t);
                yield return null;
            }
            FadeAlpha = 1f;
            Log("SleepRoutine morning");
            Clock.SleepToMorning();
            State = GameState.Summary;
            Log("Summary set");
            Sfx("sleep");
        }

        public void WakeUp()
        {
            if (State != GameState.Summary) return;
            Log("WakeUp");
            StartCoroutine(WakeRoutine());
        }

        IEnumerator WakeRoutine()
        {
            State = GameState.Sleeping;
            float t = 1f;
            while (t > 0f)
            {
                t -= Time.unscaledDeltaTime / 0.6f;
                FadeAlpha = Mathf.Clamp01(t);
                yield return null;
            }
            FadeAlpha = 0f;
            State = GameState.Playing;
            Log("Wake done");
            Player.inputLock = shotsDir != null ? 999f : 0.35f;
            Clock.Apply();
        }

        // ------------------------------------------------------------------ gün dönümü
        public void OnNewDay(bool fromSleep)
        {
            List<int> changed = new List<int>();
            DayResult r = Grid.NewDay(Clock.day, changed);
            Stats.grown = r.grown;
            Stats.matured = r.matured;
            Stats.dry = r.dry;
            LastHarvest = Stats.harvested;
            LastKilled = Stats.killed;
            LastDry = r.dry;
            LastSprinkled = r.sprinkled;
            if (Economy != null) Economy.ProcessOvernightShipping();
            Stats.harvested = 0;
            Stats.killed = 0;
            for (int k = 0; k < changed.Count; k++)
            {
                int i = changed[k];
                View.RefreshCell(i % Cfg.N, i / Cfg.N);
            }
            if (Weather != null) Weather.OnNewDay(WorldSeed, Clock.day);
            if (Cave != null) Cave.OnNewDay();
            if (r.grown + r.matured > 0) Sfx("grow");
            if (!fromSleep)
            {
                Toast(Loc.F("t_day", Clock.day));
                if (r.grown + r.matured > 0) Toast(Loc.T("summary_rest"));
            }
            SaveGame(); // her sabah otomatik kayit
        }

        public Vector3 CampSpawnPoint()
        {
            Vector2Int c = Cfg.CampCell;
            Vector3 cc = Cfg.CellCenter(c.x, c.y);
            if (Grid.CanStand(cc)) return cc;
            for (int r = 1; r < 6; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int ix = c.x + dx, iz = c.y + dz;
                        if (!Grid.InPlay(ix, iz)) continue;
                        Vector3 p = Cfg.CellCenter(ix, iz);
                        if (Grid.CanStand(p)) return p;
                    }
                }
            }
            return Cfg.CampCenter;
        }

        // ------------------------------------------------------------------ fare -> dünya
        public bool MouseToGround(out Vector3 point)
        {
            point = Vector3.zero;
            if (Cam == null) return false;
            if (Cam.targetTexture == null) return ScreenToGround(Input.mousePosition, out point);
            Vector3 m = Input.mousePosition;
            float cx = (m.x - ViewRect.x) / Mathf.Max(1f, ViewRect.width) * Cfg.RTW;
            float cy = (m.y - ViewRect.y) / Mathf.Max(1f, ViewRect.height) * Cfg.RTH;
            return ScreenToGround(new Vector2(cx, cy), out point);
        }

        /// <summary>rtPixel: retro RT pikseli (0..640/360) veya HD ekran pikseli (0..Screen.width/height).</summary>
        public bool ScreenToGround(Vector2 rtPixel, out Vector3 point)
        {
            point = Vector3.zero;
            if (Cam == null || Grid == null) return false;
            Ray r = Cam.ScreenPointToRay(new Vector3(rtPixel.x, rtPixel.y, 0f));
            Vector3 o = r.origin, dir = r.direction;
            if (dir.y > -1e-4f) return false;
            float maxT = 340f;
            float step = 0.35f;
            float t = 0f;
            if (o.y > 5.5f) t = (5.5f - o.y) / dir.y;
            if (t < 0f) t = 0f;
            Vector3 p = o + dir * t;
            float prevDiff = p.y - Grid.HeightAt(p.x, p.z);
            for (int i = 0; i < 900 && t < maxT; i++)
            {
                float nt = t + step;
                Vector3 q = o + dir * nt;
                float diff = q.y - Grid.HeightAt(q.x, q.z);
                if (diff <= 0f && prevDiff > 0f)
                {
                    float lo = t, hi = nt;
                    for (int k = 0; k < 12; k++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        Vector3 m = o + dir * mid;
                        if (m.y - Grid.HeightAt(m.x, m.z) > 0f) lo = mid; else hi = mid;
                    }
                    float ht = (lo + hi) * 0.5f;
                    point = o + dir * ht;
                    point.y = Grid.HeightAt(point.x, point.z);
                    return true;
                }
                if (q.y < -2f) break;
                prevDiff = diff; t = nt;
            }
            return false;
        }

        // ------------------------------------------------------------------ HD-2D kamera kontrolu
        public float CameraPitch()
        {
            float t = Mathf.InverseLerp(Cfg.ZoomMin, Cfg.ZoomMax, camDist);
            return Mathf.Lerp(Cfg.CamPitchClose, Cfg.CamPitchFar, t);
        }

        public void CycleCameraZoom()
        {
            if (targetCamDist < 13.8f) targetCamDist = 15.5f;
            else if (targetCamDist < 20.5f) targetCamDist = 24.0f;
            else targetCamDist = 11.5f;
        }

        public void AdjustZoom(float wheel)
        {
            targetCamDist = Mathf.Clamp(targetCamDist - wheel * 5.2f, Cfg.ZoomMin, Cfg.ZoomMax);
        }

        void HandleCameraRightClick()
        {
            if (State != GameState.Playing)
            {
                rmbTracking = rmbDragged = false;
                return;
            }
            if (Input.GetKeyDown(KeyCode.LeftBracket)) AdjustZoom(-0.6f);
            if (Input.GetKeyDown(KeyCode.RightBracket)) AdjustZoom(0.6f);

            if (Input.GetMouseButtonDown(1) && !PointerOverUI)
            {
                rmbTracking = true;
                rmbDragged = false;
                rmbStart = Input.mousePosition;
            }
            if (rmbTracking && Input.GetMouseButtonUp(1))
            {
                rmbTracking = rmbDragged = false;
                if (State == GameState.Playing && Player != null)
                {
                    Player.CancelBuild();
                    Player.CancelAuto();
                }
            }
        }

        // ------------------------------------------------------------------ güncelleme
        void Update()
        {
            if (Clock == null) return;
            float dt = Time.deltaTime;

            if ((shotsDir != null || selfTest) && Time.realtimeSinceStartup > autoQuitAt)
            {
                Application.Quit();
            }

            // hit-stop: 0.035s donma (Time.timeScale asla değiştirilmez)
            if (Combat != null && Combat.HitStop > 0f)
            {
                Combat.HitStop -= dt;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Log("ESC state=" + State);
                if (State == GameState.Playing)
                {
                    if (Tractor != null && Tractor.IsDriving) Tractor.Dismount();
                    else if (Fishing != null && Fishing.IsFishing) Fishing.Cancel();
                    else if (Modal != null && Modal.IsOpen) Modal.Close();
                    else if (Player.Build != BuildKind.None) Player.CancelBuild();
                    else
                    {
                        State = GameState.Paused;
                        SaveGame();
                    }
                }
                else if (State == GameState.Paused) ResumeGame();
            }
            if (State == GameState.Title && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                if (HasSave) UI.RequestContinue();
                else UI.RequestStart();
            }
            if (State == GameState.Summary && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))) { Log("Key wake"); UI.RequestWake(); }

            if (State == GameState.Playing)
            {
                if (Modal == null || !Modal.IsOpen) Clock.Tick(dt);
                if (Combat != null) Combat.Tick(dt);
                if (Vfx != null) Vfx.Tick(dt);
            }

            // yumuşak izometrik/perspektif kamera (döndürme + zoom)
            HandleCameraRightClick();
            targetCamDist = Mathf.Clamp(targetCamDist, Cfg.ZoomMin, Cfg.ZoomMax);
            camDist = Mathf.Lerp(camDist, targetCamDist, 1f - Mathf.Exp(-10f * dt));
            camYaw = Mathf.LerpAngle(camYaw, targetCamYaw, 1f - Mathf.Exp(-12f * dt));

            Vector3 target;
            if (State == GameState.Title)
            {
                float tt = Time.unscaledTime;
                target = Cfg.CampCenter + new Vector3(0.5f + Mathf.Sin(tt * 0.12f) * 1.4f, 0f, 0.4f + Mathf.Cos(tt * 0.1f) * 1.1f);
            }
            else target = Player.Pos;
            Focus = Vector3.Lerp(Focus, target, 1f - Mathf.Exp(-5f * dt));
            bool inCave = Cave != null && Cave.InCave;
            float lim = Cfg.N * 0.5f - 9f;
            Vector3 cf = inCave ? Focus : new Vector3(Mathf.Clamp(Focus.x, -lim, lim), Focus.y, Mathf.Clamp(Focus.z, -lim, lim));
            Vector3 lookTarget = cf + new Vector3(0f, CamLift, 0f);
            float pitch = CameraPitch();
            Quaternion camRot = Quaternion.Euler(pitch, camYaw, 0f);
            camForward = camRot * Vector3.forward;
            Cam.transform.rotation = camRot;
            Vector3 shake = Combat != null ? Combat.ShakeOffset : Vector3.zero;
            Cam.transform.position = lookTarget - camForward * camDist + shake;
            if (Weather != null)
            {
                if (Weather.gameObject.activeSelf == inCave) Weather.gameObject.SetActive(!inCave);
                if (!inCave) Weather.Tick(dt);
            }
            if (PondFish != null && !inCave) PondFish.Tick(dt);
            if (Npcs != null && !inCave) Npcs.Tick(dt);
            if (Fishing != null) Fishing.Tick(dt);
            if (Cave != null) Cave.Tick(dt);
            if (Tractor != null) Tractor.Tick(dt);
        }

        // ------------------------------------------------------------------ kalicilik testi (kaydet -> sahneyi yeniden yükle -> devam et)
        IEnumerator PersistTestA()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            StartGame(false);
            Player.inputLock = 999f;
            yield return new WaitForSecondsRealtime(0.5f);
            Vector2Int c = new Vector2Int(Cfg.CampCell.x, Cfg.CampCell.y + 1);
            int i = Grid.Idx(c.x, c.y);
            Grid.obj[i] = ObjType.None; Grid.crop[i] = 0; Grid.terrain[i] = Terrain.Grass; Grid.watered[i] = false;
            View.RefreshCell(c.x, c.y);
            Player.SelectTool((int)Tool.Hoe);
            Player.UseToolOn(c);
            yield return new WaitForSecondsRealtime(0.3f);
            Player.SelectTool((int)Tool.Seed);
            Player.UseToolOn(c);
            yield return new WaitForSecondsRealtime(0.3f);
            Player.SelectTool((int)Tool.Water);
            Player.UseToolOn(c);
            yield return new WaitForSecondsRealtime(0.3f);
            Inv.wood = 9;
            Clock.SetHour(13.5f);
            SaveGame();
            Log("PERSIST saved terrain=" + Grid.terrain[i] + " crop=" + Grid.crop[i] + " watered=" + Grid.watered[i] + " wood=" + Inv.wood + " hour=" + Clock.hour.ToString("0.00"));
            persistPhase = 1;
            pendingLoad = true;
            yield return null;
            SceneManager.LoadScene(0);
        }

        // ------------------------------------------------------------------ otomatik oynanis testi
        void Check(ref int pass, ref int fail, bool cond, string name)
        {
            if (cond) { pass++; Log("TEST PASS " + name); }
            else { fail++; Log("TEST FAIL " + name); }
        }

        bool FindStand(Vector2Int cell, out Vector2Int stand)
        {
            stand = cell;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int sx = cell.x + dx, sz = cell.y + dz;
                    if (!Grid.InPlay(sx, sz)) continue;
                    if (Grid.CanStand(Cfg.CellCenter(sx, sz))) { stand = new Vector2Int(sx, sz); return true; }
                }
            }
            return false;
        }

        Vector2Int FindObj(ObjType type, out bool found)
        {
            found = false;
            Vector2Int best = Vector2Int.zero;
            int bestD = int.MaxValue;
            int cx = Cfg.CampCell.x, cz = Cfg.CampCell.y;
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
            {
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    if (Grid.obj[Grid.Idx(ix, iz)] != type) continue;
                    int dx = ix - cx, dz = iz - cz;
                    int d = dx * dx + dz * dz;
                    if (d >= bestD) continue;
                    Vector2Int st;
                    if (!FindStand(new Vector2Int(ix, iz), out st)) continue;
                    bestD = d; best = new Vector2Int(ix, iz); found = true;
                }
            }
            return best;
        }

        IEnumerator SelfTestRoutine()
        {
            int pass = 0, fail = 0;
            yield return new WaitForSecondsRealtime(0.6f);
            StartGame(false);
            Player.inputLock = 999f;
            yield return new WaitForSecondsRealtime(0.6f);

            // ---- TASK-03C: varsayilan HD-Pixel + 7 piksel doku + render modu + Space-only dash
            Texture2D[] pts = { PixelTextures.Grass, PixelTextures.Soil, PixelTextures.Water, PixelTextures.Wood, PixelTextures.Foliage, PixelTextures.Stone, PixelTextures.Cloth, PixelTextures.Shingle, PixelTextures.Straw };
            bool pixOk = PixelTextures.Built && MatLib.Opaque != null && MatLib.OpaqueGrass != null && MatLib.OpaqueSoil != null && MatLib.OpaqueWater != null
                && MatLib.OpaqueWood != null && MatLib.OpaqueFoliage != null && MatLib.OpaqueStone != null && MatLib.OpaqueCloth != null
                && MatLib.OpaqueShingle != null && MatLib.OpaqueStraw != null;
            for (int pi = 0; pi < pts.Length && pixOk; pi++)
            {
                Texture2D pt = pts[pi];
                if (pt == null || pt.width != PixelTextures.Size || pt.height != PixelTextures.Size || pt.filterMode != FilterMode.Point || pt.wrapMode != TextureWrapMode.Repeat) pixOk = false;
            }
            Material[] pms = { MatLib.OpaqueGrass, MatLib.OpaqueSoil, MatLib.OpaqueWater, MatLib.OpaqueWood, MatLib.OpaqueFoliage, MatLib.OpaqueStone, MatLib.OpaqueCloth, MatLib.OpaqueShingle, MatLib.OpaqueStraw };
            for (int pi = 0; pi < pms.Length && pixOk; pi++)
            {
                Texture tx = pms[pi] != null ? pms[pi].GetTexture("_MainTex") : null;
                if (tx == null || tx.width != PixelTextures.Size || tx.height != PixelTextures.Size || tx.filterMode != FilterMode.Point || tx.wrapMode != TextureWrapMode.Repeat) pixOk = false;
            }
            Check(ref pass, ref fail, pixOk, "PixelTextures built 9x 32x32 Point+Repeat + MatLib textured materials");
            Check(ref pass, ref fail, !Settings.retroPixel && Cam.targetTexture == null && Cam.allowMSAA && QualitySettings.antiAliasing == 2
                && (camFx == null || !camFx.enabled) && Mathf.Abs(ViewRect.width - Screen.width) < 0.5f && Mathf.Abs(ViewRect.height - Screen.height) < 0.5f,
                "default render = crisp HD-Pixel (retro=false, RT=null, MSAA=2, PixelCamFx off, ViewRect=Screen)");

            // ekran -> zemin -> ekran turu (HD ekran pikseli)
            Vector3 vp = Cam.WorldToViewportPoint(new Vector3(Player.Pos.x, 0f, Player.Pos.z));
            Vector3 gp;
            bool ok = ScreenToGround(new Vector2(vp.x * Screen.width, vp.y * Screen.height), out gp);
            Check(ref pass, ref fail, ok && Vector3.Distance(gp, Player.Pos) < 0.12f, "screen-to-ground roundtrip (HD) gp=" + gp + " player=" + Player.Pos + " vp=" + vp);

            ApplyRenderMode(true);
            Vector3 vpR = Cam.WorldToViewportPoint(new Vector3(Player.Pos.x, 0f, Player.Pos.z));
            Vector3 gpR;
            bool retroOk = Cam.targetTexture == RT && RT != null && RT.width == Cfg.RTW && RT.height == Cfg.RTH && camFx != null && camFx.enabled
                && ScreenToGround(new Vector2(vpR.x * Cfg.RTW, vpR.y * Cfg.RTH), out gpR) && Vector3.Distance(gpR, Player.Pos) < 0.12f;
            ApplyRenderMode(false);
            Vector3 vpH = Cam.WorldToViewportPoint(new Vector3(Player.Pos.x, 0f, Player.Pos.z));
            Vector3 gpH;
            bool hdOk = Cam.targetTexture == null && Cam.allowMSAA && QualitySettings.antiAliasing == 2 && (camFx == null || !camFx.enabled)
                && ScreenToGround(new Vector2(vpH.x * Screen.width, vpH.y * Screen.height), out gpH) && Vector3.Distance(gpH, Player.Pos) < 0.12f;
            Check(ref pass, ref fail, retroOk && hdOk, "ApplyRenderMode toggles Retro RT <-> HD & ScreenToGround roundtrips both (retro=" + retroOk + " hd=" + hdOk + ")");
            Check(ref pass, ref fail, PlayerController.IsDashKey(KeyCode.Space) && !PlayerController.IsDashKey(KeyCode.Q) && !PlayerController.IsDashKey(KeyCode.LeftControl),
                "dash bound to Space only (Q & LeftControl unbound)");

            // ---- Yol 1: Concept-1 HD-2D perspektif kamera (yaw=0, genis zoom)
            float pitch = Mathf.DeltaAngle(0f, Cam.transform.eulerAngles.x);
            float yaw = Mathf.DeltaAngle(0f, Cam.transform.eulerAngles.y);
            Check(ref pass, ref fail, !Cam.orthographic && Mathf.Abs(Cam.fieldOfView - Cfg.CamFov) < 0.1f
                && pitch >= 40f && pitch <= 53f && Mathf.Abs(yaw - Cfg.CamYawDefault) < 0.5f && Mathf.Abs(Cfg.CamYawDefault) < 0.1f && Cfg.ZoomMax >= 29f
                && Mathf.Abs(Cam.nearClipPlane - 0.2f) < 0.001f && Mathf.Abs(Cam.farClipPlane - 240f) < 0.01f,
                "camera HD-2D perspective fov=" + Cam.fieldOfView.ToString("0.0") + " pitch=" + pitch.ToString("0.0") + " yaw=" + yaw.ToString("0.0") + " zoomMax=" + Cfg.ZoomMax);
            Color bgWant = Cfg.Hex("293d1f");
            float bgDiff = Mathf.Abs(Cam.backgroundColor.r - bgWant.r) + Mathf.Abs(Cam.backgroundColor.g - bgWant.g) + Mathf.Abs(Cam.backgroundColor.b - bgWant.b);
            Check(ref pass, ref fail, !RenderSettings.fog && Sky == null && bgDiff < 0.02f && Cam.clearFlags == CameraClearFlags.SolidColor,
                "HD-2D backdrop: no fog, bg=#293d1f (diff=" + bgDiff.ToString("0.000") + ")");
            Ray topRay = Cam.ViewportPointToRay(new Vector3(0.5f, 1f, 0f));
            Check(ref pass, ref fail, topRay.direction.y < -0.15f && topRay.direction.y > -0.92f,
                "HD-2D perspective rays aim cleanly at ground (topRayY=" + topRay.direction.y.ToString("0.000") + ")");

            // ---- PixelSprites + Sword-Free Cozy Farmer Card + Homestead Sheet + PhysicsDrops
            Texture2D[] sprites = { PixelSprites.Player, PixelSprites.Trees, PixelSprites.Nature, PixelSprites.Camp, PixelSprites.Flame,
                PixelSprites.Crops, PixelSprites.Decor, PixelSprites.Tiles, PixelSprites.PathAuto, PixelSprites.WaterAuto, PixelSprites.Shadow, PixelSprites.Homestead };
            bool sprOk = PixelSprites.AllLoaded;
            for (int si = 0; si < sprites.Length && sprOk; si++)
            {
                Texture2D stx = sprites[si];
                if (stx == null || stx.filterMode != FilterMode.Point || stx.wrapMode != TextureWrapMode.Clamp || stx.width < 16 || stx.height < 16) sprOk = false;
            }
            Check(ref pass, ref fail, sprOk && PixelTextures.FarmerFace != null && PixelTextures.FarmerFace.filterMode == FilterMode.Point,
                "PixelSprites (incl. homestead.png) + PixelTextures loaded Point+Clamp");
            Transform spT = Player.Visual != null ? Player.Visual.Find("PlayerSprite/Sprite") : null;
            Renderer spR = spT != null ? spT.GetComponent<Renderer>() : null;
            bool spriteCardOk = spR != null && spR.sharedMaterial != null && spR.sharedMaterial.shader.name == "Filiz/SpriteLit"
                && spR.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.TwoSided && PixelSprites.Player.width == 512 && PixelSprites.Player.height == 256
                && PixelSprites.Homestead != null && PixelSprites.Homestead.width == 512 && PixelSprites.Homestead.height == 256 && PhysicsDrops.I != null;
            Check(ref pass, ref fail, spriteCardOk, "Sword-free farmer card (512x256 4x2) + homestead sheet + PhysicsDrops ready");

            // ---- TASK-04A: acik 256x256 vadi (sifir cliff/ramp engeli) + chunk akis + sprite agac fade
            int waterCount = 0, pondWater = 0;
            Vector2Int waterCell = new Vector2Int(-1, -1);
            int[] hCount = new int[5];
            bool heightsFlat = true, rampsZero = true, openWalk = true;
            for (int viz = 0; viz < Cfg.N; viz++)
                for (int vix = 0; vix < Cfg.N; vix++)
                {
                    int gi = Grid.Idx(vix, viz);
                    int hh = Grid.height[gi];
                    if (hh >= 0 && hh < 5) hCount[hh]++;
                    if (hh != 1) heightsFlat = false;
                    if (Grid.rampDir[gi] != 0) rampsZero = false;
                    if (Grid.terrain[gi] == Terrain.Water) continue;
                    int rx = vix + 1, rz = viz;
                    if (rx < Cfg.N && Grid.terrain[Grid.Idx(rx, rz)] != Terrain.Water && !Grid.IsSolid(vix, viz) && !Grid.IsSolid(rx, rz))
                    {
                        Vector3 a = Cfg.CellCenter(vix, viz), b = Cfg.CellCenter(rx, rz);
                        a.y = Grid.HeightAt(a.x, a.z); b.y = Grid.HeightAt(b.x, b.z);
                        if (!Grid.CanStep(vix, viz, rx, rz) || !Grid.CanStep(rx, rz, vix, viz) || !Grid.CanMove(a, b, 0.3f) || !Grid.CanMove(b, a, 0.3f)) openWalk = false;
                    }
                }
            for (int viz = 0; viz < Cfg.N; viz++)
                for (int vix = 0; vix < Cfg.N; vix++)
                {
                    int gi = Grid.Idx(vix, viz);
                    if (Grid.terrain[gi] != Terrain.Water) continue;
                    waterCount++;
                    if (waterCell.x < 0) waterCell = new Vector2Int(vix, viz);
                    int ddx = vix - Cfg.CampCell.x - WorldBiomes.PondDX, ddz = viz - Cfg.CampCell.y - WorldBiomes.PondDZ;
                    if (ddx * ddx + ddz * ddz < 22f * 22f) pondWater++;
                }
            bool waterSolid = waterCell.x >= 0 && Grid.IsSolid(waterCell.x, waterCell.y);
            int monoOk = 0;
            for (int mk = 0; mk < WorldBiomes.MonolithCount; mk++) { Vector2Int mc = WorldBiomes.MonolithCells[mk]; if (Grid.InPlay(mc.x, mc.y) && Grid.IsSolid(mc.x, mc.y)) monoOk++; }
            Check(ref pass, ref fail, Cfg.N == 256 && Cfg.Border == 6 && waterCount > 120 && pondWater > 60 && waterSolid && monoOk == WorldBiomes.MonolithCount,
                "256x256 valley: N=" + Cfg.N + " border=" + Cfg.Border + " waterTiles=" + waterCount + " pond=" + pondWater + " waterSolid=" + waterSolid + " monoliths=" + monoOk);
            Vector2Int pcell = WorldBiomes.PondCenterCell;
            Vector3 pcw = Cfg.CellCenter(pcell.x, pcell.y);
            float pondY = Grid.HeightAt(pcw.x, pcw.z);
            Vector2Int ccell = WorldBiomes.CircleCenterCell;
            Vector3 ccw = Cfg.CellCenter(ccell.x, ccell.y);
            float summitY = Grid.HeightAt(ccw.x, ccw.z);
            float campY = Grid.HeightAt(Cfg.CampCenter.x, Cfg.CampCenter.z);
            Check(ref pass, ref fail, heightsFlat && rampsZero && hCount[1] == Cfg.N * Cfg.N && Mathf.Abs(campY) < 0.001f && Mathf.Abs(summitY) < 0.001f && Mathf.Abs(pondY) < 0.001f
                && Grid.terrain[Grid.Idx(pcell.x, pcell.y)] == Terrain.Water,
                "open flat walkable valley: height=1/ramp=0 everywhere (h1=" + hCount[1] + ") pondY=" + pondY.ToString("0.00"));
            Check(ref pass, ref fail, openWalk, "no cliff/ramp movement blocking across all land tiles (openWalk=" + openWalk + ")");
            // Regression test: exact 1-tile zig-zag grass bridge between two ponds + walking behind a tree trunk
            int bx0 = Cfg.CampCell.x + 20, bz0 = Cfg.CampCell.y + 20;
            Terrain[] svT = new Terrain[16]; ObjType[] svO = new ObjType[16];
            for (int dz = 0; dz < 4; dz++) for (int dx = 0; dx < 4; dx++) { int bi = Grid.Idx(bx0 + dx, bz0 + dz); svT[dz * 4 + dx] = Grid.terrain[bi]; svO[dz * 4 + dx] = Grid.obj[bi]; Grid.obj[bi] = ObjType.None; Grid.terrain[bi] = Terrain.Water; }
            Grid.terrain[Grid.Idx(bx0 + 0, bz0 + 1)] = Terrain.Grass;
            Grid.terrain[Grid.Idx(bx0 + 1, bz0 + 1)] = Terrain.Grass;
            Grid.terrain[Grid.Idx(bx0 + 1, bz0 + 2)] = Terrain.Grass;
            Grid.terrain[Grid.Idx(bx0 + 2, bz0 + 2)] = Terrain.Grass;
            Grid.terrain[Grid.Idx(bx0 + 3, bz0 + 2)] = Terrain.Grass;
            bool bridgeOk = Grid.CanStand(Cfg.CellCenter(bx0 + 0, bz0 + 1), 0.18f)
                && Grid.CanStand(Cfg.CellCenter(bx0 + 1, bz0 + 1), 0.18f)
                && Grid.CanMove(Cfg.CellCenter(bx0 + 1, bz0 + 1), Cfg.CellCenter(bx0 + 1, bz0 + 2), 0.18f)
                && Grid.CanStand(Cfg.CellCenter(bx0 + 1, bz0 + 2), 0.18f)
                && Grid.CanStand(Cfg.CellCenter(bx0 + 2, bz0 + 2), 0.18f)
                && Grid.CanMove(Cfg.CellCenter(bx0 + 1, bz0 + 1), (Cfg.CellCenter(bx0 + 1, bz0 + 1) + Cfg.CellCenter(bx0 + 2, bz0 + 2)) * 0.5f, 0.18f);
            Grid.terrain[Grid.Idx(bx0 + 2, bz0 + 0)] = Terrain.Grass;
            Grid.obj[Grid.Idx(bx0 + 2, bz0 + 0)] = ObjType.Tree;
            Vector3 treeC = Cfg.CellCenter(bx0 + 2, bz0 + 0);
            bool behindTreeOk = !Grid.BlocksPoint(treeC.x, treeC.z + 0.42f, false) && Grid.BlocksPoint(treeC.x, treeC.z, false);
            for (int dz = 0; dz < 4; dz++) for (int dx = 0; dx < 4; dx++) { int bi = Grid.Idx(bx0 + dx, bz0 + dz); Grid.terrain[bi] = svT[dz * 4 + dx]; Grid.obj[bi] = svO[dz * 4 + dx]; }
            Check(ref pass, ref fail, bridgeOk && behindTreeOk, "narrow 1-tile pond bridge & behind-tree walk ok (bridge=" + bridgeOk + " tree=" + behindTreeOk + ")");
            Check(ref pass, ref fail, View.Chunks != null && View.Chunks.TotalChunkCount == 256 && View.Chunks.ActiveCount == 49 && View.Chunks.LoadedCount >= 49
                && View.TreeFade != null && View.TreeFade.Ready
                && TreeOcclusionFade.ShouldFade(Vector3.zero, -Cam.transform.forward * 1.5f, Cam.transform.forward)
                && !TreeOcclusionFade.ShouldFade(Vector3.zero, Cam.transform.forward * 1.5f, Cam.transform.forward)
                && !TreeOcclusionFade.ShouldFade(Vector3.zero, Cam.transform.right * 2.5f - Cam.transform.forward * 1.5f, Cam.transform.forward),
                "chunk streaming + 3D view-ray tree fade ready: active=" + (View.Chunks != null ? View.Chunks.ActiveCount : -1) + " loaded=" + (View.Chunks != null ? View.Chunks.LoadedCount : -1));
            Check(ref pass, ref fail, Minimap != null && Minimap.Ready && Minimap.Texture != null && Minimap.Texture.width == MinimapUI.MapSize && Minimap.Texture.height == MinimapUI.MapSize
                && Minimap.Texture.width == 128 && Minimap.Texture.height == 128 && Minimap.Texture.filterMode == FilterMode.Point && Minimap.Texture.wrapMode == TextureWrapMode.Clamp,
                "MinimapUI ready: " + (Minimap != null && Minimap.Texture != null ? Minimap.Texture.width + "x" + Minimap.Texture.height + " point" : "null"));
            Check(ref pass, ref fail, PlayerController.DashKeyPrimary == KeyCode.Space && PlayerController.ToolUseKey == KeyCode.F,
                "keybinds: Space dash primary + F tool use");

            // yön eşlemesi: W ekranda yukarı, D ekranda sağa gitmeli (kameranin gerçek eksenlerine göre)
            Transform ct = Cam.transform;
            Vector3 sr3 = ct.right; sr3.y = 0f; sr3.Normalize();
            Vector3 su3 = ct.up; su3.y = 0f; su3.Normalize();
            Vector3 wDir = Player.InputToWorld(new Vector2(0f, 1f));
            Vector3 sDir = Player.InputToWorld(new Vector2(0f, -1f));
            Vector3 dDir = Player.InputToWorld(new Vector2(1f, 0f));
            Vector3 aDir = Player.InputToWorld(new Vector2(-1f, 0f));
            Vector2 wScr = new Vector2(Vector3.Dot(wDir, sr3), Vector3.Dot(wDir, su3));
            Vector2 sScr = new Vector2(Vector3.Dot(sDir, sr3), Vector3.Dot(sDir, su3));
            Vector2 dScr = new Vector2(Vector3.Dot(dDir, sr3), Vector3.Dot(dDir, su3));
            Vector2 aScr = new Vector2(Vector3.Dot(aDir, sr3), Vector3.Dot(aDir, su3));
            bool dirOk = wScr.y > 0.99f && Mathf.Abs(wScr.x) < 0.01f && sScr.y < -0.99f && Mathf.Abs(sScr.x) < 0.01f
                && dScr.x > 0.99f && Mathf.Abs(dScr.y) < 0.01f && aScr.x < -0.99f && Mathf.Abs(aScr.y) < 0.01f;
            Check(ref pass, ref fail, dirOk, "W=screen-up S=down A=left D=right (W:" + wScr + " S:" + sScr + " D:" + dScr + " A:" + aScr + ") camRightGround=" + sr3 + " camUpGround=" + su3);

            Check(ref pass, ref fail, Mathf.Abs(Mathf.DeltaAngle(Cam.transform.eulerAngles.y, Cfg.CamYawDefault)) < 1.0f && Mathf.Abs(Cam.transform.eulerAngles.x - CameraPitch()) < 0.5f,
                "camera HD-2D yaw=" + Cam.transform.eulerAngles.y.ToString("0.0") + " pitch=" + Cam.transform.eulerAngles.x.ToString("0.0"));
            float prevDist = targetCamDist;
            CycleCameraZoom();
            Check(ref pass, ref fail, Mathf.Abs(targetCamDist - prevDist) > 1.0f && targetCamDist >= Cfg.ZoomMin && targetCamDist <= Cfg.ZoomMax,
                "camera zoom cycle updates targetCamDist cleanly (" + prevDist.ToString("0.0") + " -> " + targetCamDist.ToString("0.0") + ")");
            targetCamDist = camDist = Cfg.CamDistDefault;

            // ---- tarim
            Vector2Int camp = Cfg.CampCell;
            Vector2Int c1 = new Vector2Int(camp.x, camp.y + 1), c2 = new Vector2Int(camp.x - 1, camp.y);
            int i1 = Grid.Idx(c1.x, c1.y), i2 = Grid.Idx(c2.x, c2.y);
            Grid.obj[i1] = ObjType.None; Grid.crop[i1] = 0; Grid.terrain[i1] = Terrain.Grass;
            Grid.obj[i2] = ObjType.None; Grid.crop[i2] = 0; Grid.terrain[i2] = Terrain.Grass;
            View.RefreshCell(c1.x, c1.y); View.RefreshCell(c2.x, c2.y);

            Player.SelectTool((int)Tool.Hoe);
            Player.UseToolOn(c1);
            Check(ref pass, ref fail, Grid.terrain[i1] == Terrain.Tilled, "hoe tills grass");
            yield return new WaitForSecondsRealtime(0.3f);
            int s0 = Inv.seed;
            Player.SelectTool((int)Tool.Seed);
            Player.UseToolOn(c1);
            Check(ref pass, ref fail, Grid.crop[i1] == 1 && Inv.seed == s0 - 1, "seed plants & consumes seed");
            yield return new WaitForSecondsRealtime(0.3f);
            Player.SelectTool((int)Tool.Water);
            Player.UseToolOn(c1);
            Check(ref pass, ref fail, Grid.watered[i1], "watering sets wet");
            yield return new WaitForSecondsRealtime(0.3f);
            Player.SelectTool((int)Tool.Hoe);
            Player.UseToolOn(c2);
            yield return new WaitForSecondsRealtime(0.3f);
            Player.SelectTool((int)Tool.Seed);
            Player.UseToolOn(c2);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(ref pass, ref fail, Grid.crop[i2] == 1 && !Grid.watered[i2], "second crop planted dry");

            // ---- gece / buyume
            Clock.SleepToMorning();
            Check(ref pass, ref fail, Grid.crop[i1] == 2 && !Grid.watered[i1], "watered crop grows a stage and dries");
            Check(ref pass, ref fail, Grid.crop[i2] == 1, "dry crop does not grow");
            Check(ref pass, ref fail, Stats.grown == 1 && Stats.dry == 1, "day stats grown=1 dry=1 (got " + Stats.grown + "," + Stats.dry + ")");

            // ---- hasat
            Grid.crop[i1] = 4;
            View.RefreshCell(c1.x, c1.y);
            Player.SelectTool((int)Tool.Gather);
            int cr0 = Inv.crop, s1 = Inv.seed;
            Player.UseToolOn(c1);
            Check(ref pass, ref fail, Grid.crop[i1] == 0 && Inv.crop == cr0 + 2 && Inv.seed == s1 + 1, "harvest yields 2 crop + 1 seed");
            yield return new WaitForSecondsRealtime(0.3f);

            // ---- agac
            bool found;
            Vector2Int tc = FindObj(ObjType.Tree, out found);
            Vector2Int st = new Vector2Int();
            if (found) FindStand(tc, out st);
            Check(ref pass, ref fail, found, "found choppable tree");
            if (found)
            {
                Player.Teleport(Cfg.CellCenter(st.x, st.y));
                Player.SelectTool((int)Tool.Axe);
                int w0 = Inv.wood;
                for (int h = 0; h < 3; h++) { Player.UseToolOn(tc); yield return new WaitForSecondsRealtime(0.31f); }
                Check(ref pass, ref fail, Grid.obj[Grid.Idx(tc.x, tc.y)] == ObjType.Stump && Inv.wood == w0 + 4, "chop tree: 3 hits -> stump, +4 wood (got +" + (Inv.wood - w0) + ")");
                // --- kaya
                Vector2Int rc = FindObj(ObjType.Rock, out found);
                if (found) FindStand(rc, out st);
                Check(ref pass, ref fail, found, "found breakable rock");
                if (found)
                {
                    Player.Teleport(Cfg.CellCenter(st.x, st.y));
                    int q0 = Inv.stone;
                    for (int h = 0; h < 3; h++) { Player.UseToolOn(rc); yield return new WaitForSecondsRealtime(0.31f); }
                    Check(ref pass, ref fail, Grid.obj[Grid.Idx(rc.x, rc.y)] == ObjType.RockSmall && Inv.stone == q0 + 4, "break rock: 3 hits -> pebble, +4 stone (got +" + (Inv.stone - q0) + ")");
                }
                // --- cali
                Vector2Int bsh = FindObj(ObjType.Bush, out found);
                if (found) FindStand(bsh, out st);
                Check(ref pass, ref fail, found, "found pickable bush");
                if (found)
                {
                    Player.Teleport(Cfg.CellCenter(st.x, st.y));
                    Player.SelectTool((int)Tool.Gather);
                    int f0 = Inv.fiber;
                    Player.UseToolOn(bsh);
                    Check(ref pass, ref fail, Grid.obj[Grid.Idx(bsh.x, bsh.y)] == ObjType.BushPicked && Inv.fiber == f0 + 2, "gather bush -> +2 fiber");
                    yield return new WaitForSecondsRealtime(0.31f);
                }
            }

            // ---- insa
            Player.Teleport(CampSpawnPoint());
            yield return new WaitForSecondsRealtime(0.15f);
            Inv.wood = 20; Inv.stone = 20; Inv.fiber = 20;
            Vector2Int pc1 = new Vector2Int(camp.x + 2, camp.y + 2), pc2 = new Vector2Int(camp.x + 1, camp.y + 2);
            int pi1 = Grid.Idx(pc1.x, pc1.y), pi2 = Grid.Idx(pc2.x, pc2.y);
            Grid.obj[pi1] = ObjType.None; Grid.crop[pi1] = 0; Grid.terrain[pi1] = Terrain.Grass; Grid.watered[pi1] = false;
            Grid.obj[pi2] = ObjType.None; Grid.crop[pi2] = 0; Grid.terrain[pi2] = Terrain.Grass; Grid.watered[pi2] = false;
            View.RefreshCell(pc1.x, pc1.y); View.RefreshCell(pc2.x, pc2.y);
            Player.StartBuild(BuildKind.Fence);
            bool canB = Player.CanBuild(pc1, BuildKind.Fence);
            Player.TryPlace(pc1);
            Check(ref pass, ref fail, canB && Grid.obj[pi1] == ObjType.Fence && Grid.hp[pi1] == 3 && Inv.wood == 18, "place fence: costs 2 wood, hp 3 (can=" + canB + " obj=" + Grid.obj[pi1] + " wood=" + Inv.wood + ")");
            yield return new WaitForSecondsRealtime(0.25f);
            int wBefore = Inv.wood;
            Player.TryPlace(pc1);
            Check(ref pass, ref fail, Inv.wood == wBefore && Grid.obj[pi1] == ObjType.Fence, "cannot build on occupied tile");
            Check(ref pass, ref fail, !Player.CanBuild(new Vector2Int(camp.x + 5, camp.y + 2), BuildKind.Fence), "cannot build out of reach");
            Player.SetBuild(BuildKind.Tent);
            Inv.wood = 0; Inv.stone = 0; Inv.fiber = 0;
            Check(ref pass, ref fail, !Player.CanBuild(pc2, BuildKind.Tent), "cannot build tent without resources");
            Player.TryPlace(pc2);
            Check(ref pass, ref fail, !Cfg.IsStructure(Grid.obj[Grid.Idx(pc2.x, pc2.y)]), "unaffordable placement does nothing");
            yield return new WaitForSecondsRealtime(0.25f);
            Inv.wood = 20; Inv.stone = 20; Inv.fiber = 20;
            Player.SetBuild(BuildKind.Campfire);
            Player.TryPlace(pc2);
            Check(ref pass, ref fail, Grid.obj[Grid.Idx(pc2.x, pc2.y)] == ObjType.Campfire && Inv.wood == 16 && Inv.stone == 18, "place campfire: costs 4 wood 2 stone");
            Player.CancelBuild();

            // ---- LIFE-01: Pure Chill Mode + Gold Economy + Shipping Crate + Workbench + Sprinkler + Cabin Upgrade
            Check(ref pass, ref fail, !RotMode && Economy != null && Crafting != null && Modal != null,
                "Pure chill life-sim active (RotMode=false) + Economy/Crafting/Modal ready");
            int gold0 = Inv.gold;
            Inv.crop += 3;
            int shipEarn = Economy.ShipItem("crop", 2);
            int sellEarn = Economy.SellNow("crop", 1);
            bool econShipOk = shipEarn == 32 && Economy.PendingGold == 32 && sellEarn == 16 && Inv.gold == gold0 + 16;
            Check(ref pass, ref fail, econShipOk, "Shipping Crate queues overnight gold & SellNow pays immediately (ship=" + shipEarn + " sell=" + sellEarn + ")");

            // Sprinkler 3x3 overnight auto-watering + overnight crate payout
            Vector2Int spC = new Vector2Int(camp.x + 3, camp.y + 3);
            Vector2Int spCrop = new Vector2Int(camp.x + 4, camp.y + 3);
            int spIdx = Grid.Idx(spC.x, spC.y), spCropIdx = Grid.Idx(spCrop.x, spCrop.y);
            Grid.obj[spIdx] = ObjType.Sprinkler; Grid.terrain[spIdx] = Terrain.Grass;
            Grid.obj[spCropIdx] = ObjType.None; Grid.terrain[spCropIdx] = Terrain.Tilled; Grid.crop[spCropIdx] = 1; Grid.watered[spCropIdx] = false;
            int gBeforeSleep = Inv.gold;
            Clock.SleepToMorning();
            Check(ref pass, ref fail, Inv.gold == gBeforeSleep + 32 && Economy.LastShippedGold == 32 && Economy.PendingGold == 0,
                "Overnight sleep pays out Shipping Crate gold (" + Economy.LastShippedGold + ")");
            Check(ref pass, ref fail, Grid.watered[spCropIdx] && LastSprinkled >= 1,
                "Sprinkler automatically waters surrounding 3x3 tilled tile overnight (sprinkled=" + LastSprinkled + ")");
            Grid.obj[spIdx] = ObjType.None; Grid.terrain[spCropIdx] = Terrain.Grass; Grid.crop[spCropIdx] = 0; Grid.watered[spCropIdx] = false;
            View.RefreshCell(spC.x, spC.y); View.RefreshCell(spCrop.x, spCrop.y);

            // Workbench Crafting: SeedPack + Cabin Upgrade (Tent -> Cabin)
            Inv.wood = 40; Inv.stone = 30; Inv.fiber = 20; Inv.gold = 100;
            int sdBefore = Inv.seed;
            bool seedCraft = Crafting.Craft(CraftingSystem.Recipes[3]);
            bool cabinCraft = Crafting.Craft(CraftingSystem.Recipes[0]);
            bool foundCabin = false;
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border && !foundCabin; iz++)
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border && !foundCabin; ix++)
                    if (Grid.obj[Grid.Idx(ix, iz)] == ObjType.Cabin) foundCabin = true;
            Check(ref pass, ref fail, seedCraft && Inv.seed == sdBefore + 4 && cabinCraft && CabinLevel == 1 && foundCabin,
                "Workbench crafts SeedPack (+4) & upgrades Tent -> Wooden Cabin (lvl=" + CabinLevel + ")");

            // dash: koridoru temizle, -z yönünde güvenli hızlı adım (Space)
            Player.Teleport(CampSpawnPoint());
            for (int dz = 1; dz <= 4; dz++)
            {
                Vector2Int dc = new Vector2Int(Cfg.CampCell.x, Cfg.CampCell.y - dz);
                int di = Grid.Idx(dc.x, dc.y);
                Grid.obj[di] = ObjType.None; Grid.crop[di] = 0; Grid.terrain[di] = Terrain.Grass; Grid.watered[di] = false;
                View.RefreshCell(dc.x, dc.y);
            }
            Player.Yaw = 180f;
            Vector3 dashFrom = Player.Pos;
            bool dashed = Combat.TryDash(Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward);
            bool dashCd = Combat.DashCooldown > 0f;
            float dashWait = 0f;
            while (dashWait < 0.25f) { dashWait += Time.deltaTime; yield return null; }
            float dashMoved = Vector3.Distance(Player.Pos, dashFrom);
            Check(ref pass, ref fail, dashed && dashCd && dashMoved > 2.2f,
                "TryDash moves player safely + cooldown (moved=" + dashMoved.ToString("0.0") + " cd=" + dashCd + ")");

            // ModalUI open/close roundtrip check
            Modal.Open(ModalKind.Workbench);
            bool mOpen = Modal.IsOpen && Modal.Active == ModalKind.Workbench;
            Modal.Open(ModalKind.Crate);
            bool mSwitch = Modal.IsOpen && Modal.Active == ModalKind.Crate;
            Modal.Close();
            Check(ref pass, ref fail, mOpen && mSwitch && !Modal.IsOpen, "ModalUI opens Workbench/Crate & closes cleanly");

            // LIFE-02: 3 Valley NPCs + Rod Gift + Merchant Shop + Quest Completion
            bool npcOk = Npcs != null && Npcs.Ready && PixelSprites.Npcs != null && PixelSprites.CropsMulti != null;
            Npcs.OpenDialog(Npcs.All[1]); // Deniz gifts Fishing Rod!
            bool gotRod = HasRod && Modal.Active == ModalKind.Npc;
            Modal.Close();
            Inv.gold = 200; Inv.crop = 5;
            bool boughtSeed = Npcs.BuyOffer(NpcSystem.MerchantOffers[1]); // Carrot seeds x3
            NpcQuest kq = Npcs.GetActiveQuest(Npcs.All[0]);
            int gBeforeQ = Inv.gold;
            bool qDone = kq != null && Npcs.CompleteQuest(kq) && Inv.gold == gBeforeQ + kq.rewardGold;
            Check(ref pass, ref fail, npcOk && gotRod && boughtSeed && Economy.GetCount("seed_carrot") >= 3 && qDone,
                "LIFE-02: 3 NPCs + Deniz Rod gift + Kerem Shop + Quest reward ok");

            // LIFE-03: Multi-Crop (5 crops), Pond Fishing, and Collection Book + Passive Bonus
            Vector2Int mc1 = new Vector2Int(camp.x + 1, camp.y - 3);
            int mci = Grid.Idx(mc1.x, mc1.y);
            Grid.obj[mci] = ObjType.None; Grid.terrain[mci] = Terrain.Tilled; Grid.crop[mci] = 0; Grid.cropType[mci] = 0; Grid.watered[mci] = false;
            Player.Teleport(Cfg.CellCenter(camp.x + 1, camp.y - 2));
            Player.SelectTool((int)Tool.Seed);
            Player.SelectedSeed = 1; // Carrot
            Player.UseToolOn(mc1);
            bool plantedCarrot = Grid.crop[mci] == 1 && Grid.cropType[mci] == 1;
            Grid.crop[mci] = 4; View.RefreshCell(mc1.x, mc1.y);
            Player.SelectTool((int)Tool.Gather);
            yield return new WaitForSecondsRealtime(0.28f);
            Player.UseToolOn(mc1);
            bool harvCarrot = Economy.GetCount("carrot") >= 2 && Collection.IsDiscovered("carrot");
            Grid.terrain[mci] = Terrain.Grass; Grid.crop[mci] = 0; Grid.cropType[mci] = 0; View.RefreshCell(mc1.x, mc1.y);
            Player.SelectedSeed = 0;
            // Fishing cast + catch + Collection bonus check
            Vector3 pondPt = Cfg.CellCenter(WorldBiomes.PondCenterCell.x, WorldBiomes.PondCenterCell.y);
            Fishing.DebugEnterReel(pondPt, "fish_koi");
            bool reelActive = Fishing.IsFishing && Fishing.Phase == FishPhase.Reeling;
            string caughtId = Fishing.DebugCompleteCatch();
            Collection.Discover("strawberry", true);
            Collection.Discover("corn", true);
            Collection.Discover("moonflower", true);
            Collection.Discover("ore_copper", true);
            bool colOk = Collection.IsDiscovered("fish_koi") && Collection.DiscoveredCount >= 4 && Economy.SellBonusMultiplier >= 1.09f;
            Check(ref pass, ref fail, plantedCarrot && harvCarrot && reelActive && caughtId == "fish_koi" && colOk,
                "LIFE-03: Multi-Crop (Carrot) + Pond Fishing (Koi) + Collection Book passive bonus ok");

            // LIFE-04: Explorable Crystal Cave (mine ore + exit) & 4 Hidden Valley Treasure Chests
            bool caveReady = Cave != null && Grid.obj[Grid.Idx(Cave.CaveCell.x, Cave.CaveCell.y)] == ObjType.CaveEntrance && Cave.Ores.Count >= 16 && Cave.Chests.Count == 4;
            Cave.EnterCave();
            bool enteredCave = Cave.InCave && Vector3.Distance(Player.Pos, CaveSystem.CaveOrigin) < 12f;
            CaveOreNode firstOre = Cave.Ores[0];
            while (firstOre.hp > 0) Cave.MineOre(firstOre);
            bool minedOre = firstOre.hp == 0 && Economy.GetCount(firstOre.itemId) >= 1 && Collection.IsDiscovered(firstOre.itemId);
            Cave.OnNewDay();
            bool respawnedOre = firstOre.hp == firstOre.maxHp;
            Cave.ExitCave();
            bool exitedCave = !Cave.InCave && Vector3.Distance(Player.Pos, Cave.ValleyReturnPos) < 0.5f;
            int gBeforeCh = Inv.gold;
            ValleyChest ch0 = Cave.Chests[0];
            bool openedCh = Cave.TryOpenChest(ch0) && ch0.opened && Inv.gold == gBeforeCh + ch0.goldReward && Collection.IsDiscovered(ch0.relicId);
            Check(ref pass, ref fail, caveReady && enteredCave && minedOre && respawnedOre && exitedCave && openedCh,
                "LIFE-04: Crystal Cave enter/mine/respawn/exit + Hidden Treasure Chest ok");

            // LIFE-05: Drivable Farm Tractor (3x1 Plow, Seeder/Waterer, Harvester) + Tractor sprite
            UnlockTractor();
            Vector2Int trBase = new Vector2Int(camp.x - 6, camp.y - 4);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 2; dx++)
                {
                    int ti2 = Grid.Idx(trBase.x + dx, trBase.y + dz);
                    Grid.obj[ti2] = ObjType.None; Grid.terrain[ti2] = Terrain.Grass; Grid.crop[ti2] = 0; Grid.watered[ti2] = false;
                    View.RefreshCell(trBase.x + dx, trBase.y + dz);
                }
            Tractor.SetParkedPosition(Cfg.CellCenter(trBase.x, trBase.y));
            bool trMount = PixelSprites.Tractor != null && Tractor.Spawned && Tractor.Mount() && Tractor.IsDriving;
            Tractor.SetMode(TractorMode.Plow);
            Tractor.DriveStep(new Vector3(1.0f, 0f, 0f)); // moves east -> plows 3x1 vertical strip!
            Vector2Int trCur = Cfg.CellOf(Tractor.Pos);
            bool trPlowed = Grid.terrain[Grid.Idx(trCur.x, trCur.y - 1)] == Terrain.Tilled
                && Grid.terrain[Grid.Idx(trCur.x, trCur.y)] == Terrain.Tilled
                && Grid.terrain[Grid.Idx(trCur.x, trCur.y + 1)] == Terrain.Tilled;
            Inv.seed += 5;
            Player.SelectedSeed = 0;
            Tractor.SetMode(TractorMode.SeedWater);
            int swWorked = Tractor.WorkStripAt(trCur);
            bool trSeedWater = swWorked == 3 && Grid.crop[Grid.Idx(trCur.x, trCur.y)] == 1 && Grid.watered[Grid.Idx(trCur.x, trCur.y)];
            for (int dz = -1; dz <= 1; dz++) { Grid.crop[Grid.Idx(trCur.x, trCur.y + dz)] = 4; View.RefreshCell(trCur.x, trCur.y + dz); }
            int cBeforeTr = Inv.crop;
            Tractor.SetMode(TractorMode.Harvest);
            int hvWorked = Tractor.WorkStripAt(trCur);
            bool trHarv = hvWorked == 3 && Inv.crop >= cBeforeTr + 6;
            Tractor.Dismount();
            bool trDismount = !Tractor.IsDriving && Player.Visual.gameObject.activeSelf;
            Check(ref pass, ref fail, trMount && trPlowed && trSeedWater && trHarv && trDismount,
                "LIFE-05: Farm Tractor mount + 3x1 Plow/SeedWater/Harvest + dismount ok");

            // hit-stop + shake sıfıra sönümlenmeli
            Combat.TriggerHitStop();
            Combat.AddTrauma(0.7f);
            float jw = 0f;
            while (jw < 0.6f) { jw += Time.deltaTime; yield return null; }
            bool hsOk = Combat.HitStop <= 0f;
            bool shakeOk = Combat.ShakeOffset.sqrMagnitude < 0.001f;
            Check(ref pass, ref fail, hsOk && shakeOk, "hitStop + shake decay to 0");

            // TASK-03: PixelVfx kutuphanesi + havuz yasam dongusu
            bool libOk = PixelVfxLibrary.Built;
            for (int vk = 0; vk < PixelVfxLibrary.KindCount; vk++)
            {
                VfxKind vkd = (VfxKind)vk;
                Texture2D[] fs = PixelVfxLibrary.Frames(vkd);
                int wantFr = PixelVfxLibrary.FrameCount(vkd), wantSz = PixelVfxLibrary.FrameSize(vkd);
                if (fs == null || fs.Length != wantFr) { libOk = false; continue; }
                for (int fi = 0; fi < fs.Length; fi++)
                {
                    Texture2D tx = fs[fi];
                    if (tx == null || tx.width != wantSz || tx.height != wantSz || tx.filterMode != FilterMode.Point || tx.wrapMode != TextureWrapMode.Clamp) { libOk = false; break; }
                }
            }
            Check(ref pass, ref fail, libOk, "PixelVfxLibrary built 7 VfxKind frame sets (Point+Clamp, 6/7 frames, 24/32px)");
            bool fxOk = PixelFxAsset.AllIds.Length == 12;
            int fxCount = 0;
            for (int fi = 0; fi < PixelFxAsset.AllIds.Length; fi++)
            {
                PixelFxAsset.Clip clip = PixelFxAsset.Get(PixelFxAsset.AllIds[fi]);
                if (clip == null || clip.tex == null || clip.frames <= 0 || clip.cols <= 0 || clip.rows <= 0
                    || clip.tex.filterMode != FilterMode.Point || clip.tex.wrapMode != TextureWrapMode.Clamp) { fxOk = false; continue; }
                fxCount++;
            }
            Check(ref pass, ref fail, fxOk && fxCount == 12, "PixelFxAsset loads all 12 pixelFX sheets (Point+Clamp, frames>0) count=" + fxCount);
            var slashClip = PixelFxAsset.Get("melee/sword-slash");
            Vector4 mst = PixelFxAsset.FrameST(slashClip, 0, -1f);
            Check(ref pass, ref fail, slashClip != null && Mathf.Abs(mst.x + 1f / slashClip.cols) < 0.001f && Mathf.Abs(mst.z - 1f / slashClip.cols) < 0.001f,
                "PixelFxAsset mirror UV slice clean (cols=" + (slashClip != null ? slashClip.cols : 0) + ")");
            Vector2Int wc = new Vector2Int(Cfg.CampCell.x + 4, Cfg.CampCell.y - 2);
            int widx = Grid.Idx(wc.x, wc.y);
            Terrain wTer = Grid.terrain[widx]; ObjType wObj = Grid.obj[widx]; byte wCrop = Grid.crop[widx]; bool wWat = Grid.watered[widx];
            Grid.obj[widx] = ObjType.None; Grid.terrain[widx] = Terrain.Tilled; Grid.crop[widx] = 0; Grid.watered[widx] = false;
            View.RefreshCell(wc.x, wc.y);
            bool wOk = Weather != null;
            if (wOk)
            {
                Weather.SetWeather(WeatherKind.Sunny, true); wOk &= Weather.Current == WeatherKind.Sunny;
                Weather.SetWeather(WeatherKind.Breezy, true); wOk &= Weather.Current == WeatherKind.Breezy;
                Weather.SetWeather(WeatherKind.Rainy, true); wOk &= Weather.Current == WeatherKind.Rainy && Grid.watered[widx];
                Weather.SetWeather(WeatherKind.Stormy, true); wOk &= Weather.Current == WeatherKind.Stormy;
                wOk &= Weather.RollDailyWeather(WorldSeed, 1) == WeatherKind.Sunny && Weather.RollDailyWeather(WorldSeed, 5) == Weather.RollDailyWeather(WorldSeed, 5);
                Weather.SetWeather(WeatherKind.Sunny, true);
            }
            Check(ref pass, ref fail, wOk, "WeatherSystem cycles Sunny->Breezy->Rainy(auto-water)->Stormy + deterministic roll");
            Check(ref pass, ref fail, PondFish != null && PondFish.Ready && PondFish.Capacity == 6 && PondFish.ForceJumpNear(Cfg.CellCenter(WorldBiomes.PondCenterCell.x, WorldBiomes.PondCenterCell.y)),
                "PondFishSystem ready & jumps/ripples on deep pond water");
            Grid.terrain[widx] = wTer; Grid.obj[widx] = wObj; Grid.crop[widx] = wCrop; Grid.watered[widx] = wWat;
            View.RefreshCell(wc.x, wc.y);
            int vBefore = Vfx != null ? Vfx.ActiveCount : -1;
            PixelVfxSystem.Play(VfxKind.HitSpark, Player.Pos + Vector3.up, Color.white, 1.2f, 0.14f);
            PixelVfxSystem.Play(VfxKind.WaterSplash, Player.Pos + Vector3.up, Color.white, 1.2f, 0.14f);
            PixelVfxSystem.PlaySlash(Player.Pos + Vector3.up * 0.65f, 45f, false, false);
            int vActive = Vfx != null ? Vfx.ActiveCount : 0;
            float vWait = 0f;
            while (vWait < 1.2f && Vfx != null && Vfx.ActiveCount > 0) { vWait += Time.deltaTime; yield return null; }
            int vAfter = Vfx != null ? Vfx.ActiveCount : -1;
            Check(ref pass, ref fail, Vfx != null && Vfx.Capacity == PixelVfxSystem.PoolSize && vActive - vBefore >= 3 && vAfter == 0,
                "PixelVfxSystem pooled Play/PlaySlash activates + recycles to 0 (pool=" + (Vfx != null ? Vfx.Capacity : 0) + " spawned=" + (vActive - vBefore) + " after=" + vAfter + ")");

            // zoom kıskaçları (perspective camDist 8.5..30.0) + varsayılan 15.5
            AdjustZoom(100f);
            bool zMin = Mathf.Abs(targetCamDist - Cfg.ZoomMin) < 0.001f && Mathf.Abs(Cfg.ZoomMin - 8.5f) < 0.001f;
            AdjustZoom(-100f);
            bool zMax = Mathf.Abs(targetCamDist - Cfg.ZoomMax) < 0.001f && Mathf.Abs(Cfg.ZoomMax - 30.0f) < 0.001f;
            targetCamDist = Cfg.CamDistDefault;
            camDist = Cfg.CamDistDefault;
            yield return new WaitForSecondsRealtime(0.1f);
            Check(ref pass, ref fail, zMin && zMax && Mathf.Abs(camDist - Cfg.CamDistDefault) < 0.05f,
                "AdjustZoom clamps camDist 8.5..30.0 & default 15.5 (min=" + zMin + " max=" + zMax + " dist=" + camDist.ToString("0.0") + ")");

            // ---- kayit / ayarlar
            SaveSystem.OverrideDir = Path.Combine(Application.persistentDataPath, "filiz_selftest_tmp");
            forceSave = true;
            Vector2Int uc = new Vector2Int(Cfg.CampCell.x, Cfg.CampCell.y + 1);
            int ui = Grid.Idx(uc.x, uc.y);
            Grid.obj[ui] = ObjType.None; Grid.terrain[ui] = Terrain.Tilled; Grid.crop[ui] = 2; Grid.watered[ui] = true; Grid.regrowDay[ui] = 0;
            View.RefreshCell(uc.x, uc.y);
            Inv.wood = 7; Inv.seed = 3; Inv.stone = 4; Inv.fiber = 5; Inv.crop = 6; Inv.gold = 245; CabinLevel = 1;
            Stats.built = 2; Stats.harvested = 3; Stats.killed = 0; Stats.chopped = 4;
            Clock.day = 5; Clock.SetHour(14.25f);
            RotMode = false;
            if (Weather != null) Weather.SetWeather(WeatherKind.Rainy, true);
            bool saved = SaveGame();
            string rawSave = File.Exists(SaveSystem.SavePath) ? File.ReadAllText(SaveSystem.SavePath) : "";
            var rawData = string.IsNullOrEmpty(rawSave) ? null : JsonUtility.FromJson<SaveData>(rawSave);
            bool deltaSmall = rawData != null && (rawData.terrain == null || rawData.terrain.Length == 0) && rawData.deltas != null && rawData.deltas.Length > 0 && rawData.deltas.Length < 400 && rawSave.Length < 12000;
            // boz
            Grid.terrain[ui] = Terrain.Grass; Grid.crop[ui] = 0; Grid.watered[ui] = false; View.RefreshCell(uc.x, uc.y);
            Inv.wood = 0; Inv.seed = 0; Inv.crop = 0; Inv.gold = 0; CabinLevel = 0; Clock.day = 1; Clock.SetHour(9f);
            SaveData ld = SaveSystem.Load();
            LoadFromSave(ld);
            Check(ref pass, ref fail, saved && ld != null && Grid.terrain[ui] == Terrain.Tilled && Grid.crop[ui] == 2 && Grid.watered[ui]
                && Inv.wood == 7 && Inv.seed == 3 && Inv.stone == 4 && Inv.fiber == 5 && Inv.crop == 6 && Inv.gold == 245 && CabinLevel == 1,
                "save/load restores grid, inventory, gold & cabinLevel");
            Check(ref pass, ref fail, ld != null && ld.weather == (int)WeatherKind.Rainy && Weather != null && Weather.Current == WeatherKind.Rainy, "save/load preserves weather");
            if (Weather != null) Weather.SetWeather(WeatherKind.Sunny, true);
            Check(ref pass, ref fail, deltaSmall, "v2 save is delta-only & compact (bytes=" + rawSave.Length + " deltas=" + (rawData != null && rawData.deltas != null ? rawData.deltas.Length : -1) + ")");
            Check(ref pass, ref fail, Clock.day == 5 && Mathf.Abs(Clock.hour - 14.25f) < 0.01f && !RotMode && Stats.built == 2 && Stats.harvested == 3 && State == GameState.Playing, "save/load restores clock, chill mode & stats");
            Check(ref pass, ref fail, View.HasCropVisual(uc.x, uc.y), "save/load rebuilds crop visuals");
            Settings.music = 0.33f; Settings.sfx = 0.44f; Settings.fullscreen = true; Settings.retroPixel = true; Loc.Cur = Lang.EN;
            SaveSettings();
            Settings.music = 1f; Settings.sfx = 1f; Settings.fullscreen = false; Settings.retroPixel = false; Loc.Cur = Lang.TR;
            SettingsData s2 = SaveSystem.LoadSettings();
            Check(ref pass, ref fail, Mathf.Abs(s2.music - 0.33f) < 0.001f && Mathf.Abs(s2.sfx - 0.44f) < 0.001f && s2.fullscreen && s2.lang == (int)Lang.EN && s2.retroPixel, "settings roundtrip (volume, fullscreen, language, retroPixel)");
            Settings.music = 0.8f; Settings.sfx = 0.85f; Settings.fullscreen = false; Settings.retroPixel = false; Loc.Cur = Lang.TR;
            ApplyRenderMode(false);
            int oldN = SaveSystem.LegacyN, on = oldN * oldN;
            var oldSave = new SaveData
            {
                version = 1, seed = WorldSeed, day = 3, hour = 10f, rotMode = false,
                terrain = new int[on], obj = new int[on], crop = new int[on], hp = new int[on], regrowDay = new int[on], watered = new bool[on],
                wood = 5, stone = 2, fiber = 1, seedCount = 4, cropCount = 2, px = 0.5f, pz = 0.5f, hpPlayer = 5
            };
            int oldI = 23 * oldN + 22;
            oldSave.terrain[oldI] = (int)Terrain.Tilled; oldSave.obj[oldI] = (int)ObjType.Campfire; oldSave.crop[oldI] = 1;
            oldSave.hp[oldI] = 7; oldSave.regrowDay[oldI] = 3; oldSave.watered[oldI] = true;
            SaveSystem.Save(oldSave);
            SaveData mig = SaveSystem.Load();
            int mIdx = Grid.Idx(22 + SaveSystem.LegacyOffset, 23 + SaveSystem.LegacyOffset);
            bool migOk = mig != null && mig.terrain != null && mig.terrain.Length == Cfg.N * Cfg.N && mig.watered.Length == Cfg.N * Cfg.N
                && mig.terrain[mIdx] == (int)Terrain.Tilled && mig.obj[mIdx] == (int)ObjType.Campfire && mig.crop[mIdx] == 1
                && mig.hp[mIdx] == 7 && mig.regrowDay[mIdx] == 3 && mig.watered[mIdx] && mig.wood == 5;
            Check(ref pass, ref fail, migOk, "legacy 44x44 save migrates centered into 256x256 (+" + SaveSystem.LegacyOffset + ")");
            int n96 = SaveSystem.LegacyN96, on96 = n96 * n96;
            var old96 = new SaveData
            {
                version = 1, seed = WorldSeed, day = 4, hour = 11f, rotMode = true,
                terrain = new int[on96], obj = new int[on96], crop = new int[on96], hp = new int[on96], regrowDay = new int[on96], watered = new bool[on96],
                wood = 8, stone = 3, fiber = 2, seedCount = 5, cropCount = 3, px = 0.5f, pz = 0.5f, hpPlayer = 4
            };
            int o96 = 47 * n96 + 48;
            old96.terrain[o96] = (int)Terrain.Tilled; old96.crop[o96] = 2; old96.watered[o96] = true; old96.hp[o96] = 5; old96.regrowDay[o96] = 2;
            SaveSystem.Save(old96);
            SaveData mig96 = SaveSystem.Load();
            int off96 = (Cfg.N - n96) / 2;
            int m96 = Grid.Idx(48 + off96, 47 + off96);
            bool mig96Ok = mig96 != null && mig96.terrain != null && mig96.terrain.Length == Cfg.N * Cfg.N
                && mig96.terrain[m96] == (int)Terrain.Tilled && mig96.crop[m96] == 2 && mig96.watered[m96] && mig96.hp[m96] == 5 && mig96.regrowDay[m96] == 2 && mig96.wood == 8;
            Check(ref pass, ref fail, mig96Ok, "legacy 96x96 save migrates centered into 256x256 (+" + off96 + ")");
            View.RebuildAll();
            try { if (Directory.Exists(SaveSystem.OverrideDir)) Directory.Delete(SaveSystem.OverrideDir, true); } catch (System.Exception) { }
            SaveSystem.OverrideDir = null;
            forceSave = false;

            RotMode = false;
            Clock.SetHour(10f);

            // ---- yol bulma + tıkla-yürü ve uygula
            Player.Teleport(CampSpawnPoint());
            Player.CancelAuto();
            Player.Hp = Cfg.MaxHp;
            yield return new WaitForSecondsRealtime(0.25f);
            var hoverTmp = new List<Vector2Int>();
            Vector2Int tcell = FindObj(ObjType.Tree, out found);
            bool pathOk = found && Player.PlanPathTo(tcell, hoverTmp, false) && hoverTmp.Count > 0;
            Vector2Int last = hoverTmp.Count > 0 ? hoverTmp[hoverTmp.Count - 1] : Vector2Int.zero;
            bool adjOk = pathOk && Grid.IsSolid(tcell.x, tcell.y) && Mathf.Abs(last.x - tcell.x) <= 1 && Mathf.Abs(last.y - tcell.y) <= 1 && !(last.x == tcell.x && last.y == tcell.y);
            Check(ref pass, ref fail, adjOk, "A* finds path to tile next to solid tree (len=" + hoverTmp.Count + " last=" + last + " tree=" + tcell + ")");
            Check(ref pass, ref fail, !Player.PlanPathTo(new Vector2Int(1, 1), hoverTmp, false), "no path to outside/border tile");
            Vector2Int walkTarget = new Vector2Int(Cfg.CampCell.x - 3, Cfg.CampCell.y - 1);
            int wi = Grid.Idx(walkTarget.x, walkTarget.y);
            Grid.obj[wi] = ObjType.None; Grid.crop[wi] = 0; Grid.terrain[wi] = Terrain.Grass; Grid.watered[wi] = false;
            View.RefreshCell(walkTarget.x, walkTarget.y);
            Player.SelectTool((int)Tool.Hoe);
            float wdist = Vector3.Distance(Player.Pos, Cfg.CellCenter(walkTarget.x, walkTarget.y));
            bool started = Player.StartAuto(walkTarget, false);
            float waited = 0f;
            while (waited < 5f && Grid.terrain[wi] != Terrain.Tilled) { waited += Time.deltaTime; yield return null; }
            Check(ref pass, ref fail, started && wdist > Cfg.Reach && Grid.terrain[wi] == Terrain.Tilled, "click-to-walk: walks " + wdist.ToString("0.0") + " units and hoes far tile in " + waited.ToString("0.00") + "s");
            // Shift+tık tarzı: sadece yürü, alet uygulanmasın
            Vector2Int walkOnly = new Vector2Int(Cfg.CampCell.x - 2, Cfg.CampCell.y - 2);
            int woI = Grid.Idx(walkOnly.x, walkOnly.y);
            Grid.obj[woI] = ObjType.None; Grid.crop[woI] = 0; Grid.terrain[woI] = Terrain.Grass;
            View.RefreshCell(walkOnly.x, walkOnly.y);
            Player.CancelAuto();
            float w2 = 0f;
            bool started2 = Player.StartAuto(walkOnly, false, true);
            while (w2 < 4f && (Player.AutoWalking || Vector3.Distance(Player.Pos, Cfg.CellCenter(walkOnly.x, walkOnly.y)) > 0.3f)) { w2 += Time.deltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.25f);
            Check(ref pass, ref fail, started2 && Grid.terrain[woI] == Terrain.Grass && Vector3.Distance(Player.Pos, Cfg.CellCenter(walkOnly.x, walkOnly.y)) < 0.3f, "shift-click walks to tile without using tool");

            Log("SELFTEST DONE pass=" + pass + " fail=" + fail);
            yield return new WaitForSecondsRealtime(0.2f);
            Application.Quit();
        }

        // ------------------------------------------------------------------ otomatik ekran görüntüsü turu
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(shotsDir, name);
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
        }

        void AutoFarm(int ix, int iz, int stage, bool watered)
        {
            int i = Grid.Idx(ix, iz);
            Grid.terrain[i] = Terrain.Tilled;
            Grid.crop[i] = (byte)stage;
            Grid.watered[i] = watered;
            View.RefreshCell(ix, iz);
        }

        void AutoPlace(int ix, int iz, ObjType o)
        {
            SetObj(ix, iz, o);
            View.RefreshCell(ix, iz);
        }

        IEnumerator Autoshot()
        {
            Directory.CreateDirectory(shotsDir);
            DebugLogInput = true;
            yield return new WaitForSecondsRealtime(2.0f);
            yield return Shot("01_title.png");

            StartGame(false);
            Player.inputLock = 999f;
            Log("Autoshot started game");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return Shot("02_morning.png");

            // çiftlik düzeni (kamp merkezine göre)
            Vector2Int camp = Cfg.CampCell;
            AutoFarm(camp.x - 1, camp.y, 4, false);
            AutoFarm(camp.x - 1, camp.y + 1, 3, true);
            AutoFarm(camp.x - 2, camp.y, 2, true);
            AutoFarm(camp.x - 2, camp.y + 1, 1, false);
            Grid.terrain[Grid.Idx(camp.x, camp.y + 1)] = Terrain.Tilled;
            Grid.watered[Grid.Idx(camp.x, camp.y + 1)] = true;
            View.RefreshCell(camp.x, camp.y + 1);
            AutoPlace(camp.x - 3, camp.y + 2, ObjType.Fence);
            Inv.wood = 5;
            Inv.stone = 2;
            Inv.fiber = 4;
            Inv.seed = 6;
            Inv.crop = 4;
            Player.SelectTool(3);
            Player.AutoHover = true;
            Player.AutoHoverCell = new Vector2Int(camp.x - 1, camp.y);
            yield return new WaitForSecondsRealtime(1.0f);
            PixelVfxSystem.Play(VfxKind.WaterSplash, Cfg.CellCenter(camp.x - 2, camp.y + 1) + Vector3.up * 0.5f, Color.white, 1.6f, 0.62f);
            PixelVfxSystem.Play(VfxKind.HarvestSparkle, Cfg.CellCenter(camp.x - 1, camp.y) + Vector3.up * 0.62f, Color.white, 1.8f, 0.62f);
            yield return new WaitForSecondsRealtime(0.24f);
            yield return Shot("03_farm.png");

            Clock.SetHour(18.8f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("04_dusk.png");

            Player.AutoHover = false;
            Clock.SetHour(22f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("05_night.png");

            // LIFE-01/03: Gelismis huzurlu ciftlik (Ahsap Kulube + Fiskiye + Coklu Ekinler + Dekor + Modallar)
            Clock.SetHour(16.2f);
            UpgradeHome(1);
            AutoPlace(camp.x - 1, camp.y - 1, ObjType.Sprinkler);
            AutoPlace(camp.x + 1, camp.y - 2, ObjType.Planter);
            AutoPlace(camp.x + 3, camp.y + 2, ObjType.Bench);
            AutoPlace(camp.x + 5, camp.y - 1, ObjType.Well);
            // Showcase multi-crops (Carrot, Strawberry, Corn, Moonflower) right in starter garden!
            int g1 = Grid.Idx(camp.x - 2, camp.y - 1); Grid.terrain[g1] = Terrain.Tilled; Grid.crop[g1] = 4; Grid.cropType[g1] = 1; Grid.obj[g1] = ObjType.None; View.RefreshCell(camp.x - 2, camp.y - 1);
            int g2 = Grid.Idx(camp.x - 1, camp.y - 2); Grid.terrain[g2] = Terrain.Tilled; Grid.crop[g2] = 4; Grid.cropType[g2] = 2; Grid.obj[g2] = ObjType.None; View.RefreshCell(camp.x - 1, camp.y - 2);
            int g3 = Grid.Idx(camp.x - 2, camp.y + 1); Grid.terrain[g3] = Terrain.Tilled; Grid.crop[g3] = 4; Grid.cropType[g3] = 3; Grid.obj[g3] = ObjType.None; View.RefreshCell(camp.x - 2, camp.y + 1);
            int g4 = Grid.Idx(camp.x - 1, camp.y + 1); Grid.terrain[g4] = Terrain.Tilled; Grid.crop[g4] = 4; Grid.cropType[g4] = 4; Grid.obj[g4] = ObjType.None; View.RefreshCell(camp.x - 1, camp.y + 1);
            Inv.gold = 125;
            Player.Teleport(CampSpawnPoint());
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("06_homestead.png");

            // Tezgah, Satis Sandigi, NPC & Koleksiyon Defteri modallari
            Modal.Open(ModalKind.Workbench);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("15_workbench.png");
            Economy.ShipItem("crop", 2);
            Modal.Open(ModalKind.Crate);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("16_crate.png");
            if (Npcs != null && Npcs.All.Count > 0)
            {
                Npcs.OpenDialog(Npcs.All[0]);
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Shot("17_npc_shop.png");
            }
            Collection.Discover("crop", true); Collection.Discover("carrot", true); Collection.Discover("strawberry", true);
            Collection.Discover("fish_carp", true); Collection.Discover("fish_koi", true); Collection.Discover("ore_copper", true);
            Modal.Open(ModalKind.Collection);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Shot("18_collection.png");
            Modal.Close();

            // insa modu
            Player.SetBuild(BuildKind.Sprinkler);
            Player.AutoHover = true;
            Player.AutoHoverCell = new Vector2Int(camp.x - 2, camp.y + 2);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Shot("07_build.png");

            Player.CancelBuild();
            Player.AutoHover = false;
            Stats.harvested = 4;
            BeginSleep();
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("08_summary.png");

            WakeUp();
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("09_wake.png");

            // duraklat + ayarlar ekrani
            State = GameState.Paused;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("10_pause.png");

            // TASK-03B: biyom / golet / kadim tas halkasi dogrulama cekimleri
            State = GameState.Playing;
            Player.inputLock = 999f;
            Player.CancelBuild();
            Player.AutoHover = false;
            RotMode = false;
            Clock.SetHour(10.5f);
            Vector2Int pond = WorldBiomes.PondCenterCell;
            int shoreZ = pond.y;
            while (shoreZ > Cfg.Border && Grid.IsSolid(pond.x, shoreZ)) shoreZ--;
            Vector3 spot = Cfg.CellCenter(pond.x, shoreZ);
            float saveDist = targetCamDist;
            targetCamDist = camDist = 8.5f;
            Player.Teleport(spot); Focus = Player.Pos;
            yield return new WaitForSecondsRealtime(0.95f);
            if (PondFish != null) PondFish.ForceJumpNear(Cfg.CellCenter(pond.x - 1, shoreZ + 3));
            if (Fishing != null) Fishing.DebugEnterReel(Cfg.CellCenter(pond.x + 1, shoreZ + 2), "fish_trout");
            yield return new WaitForSecondsRealtime(0.28f);
            yield return Shot("11_pond.png");
            if (Fishing != null) Fishing.Cancel();
            // 12: kadim tas halkasi (2D sprite monolitler, acik duzluk)
            Vector2Int circle = WorldBiomes.CircleCenterCell;
            Vector3 rp = NearestStand(circle.x - 3, circle.y - 3, 0, 0);
            targetCamDist = camDist = 9.5f;
            Player.Teleport(rp); Focus = Player.Pos;
            yield return new WaitForSecondsRealtime(1.3f);
            yield return Shot("12_stone_circle.png");
            targetCamDist = camDist = saveDist;
            spot = NearestStand(Cfg.CampCell.x + WorldBiomes.FlowerDX - 7, Cfg.CampCell.y + WorldBiomes.FlowerDZ - 7, 0, 0);
            Player.Teleport(spot); Focus = Player.Pos;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("13_wildflower.png");

            // TASK-04B: 14_rain — yagmur + gun batimi kampi (otomatik sulanan ekinler + ates)
            Clock.SetHour(17.6f);
            Player.Teleport(CampSpawnPoint());
            Focus = Player.Pos;
            targetCamDist = camDist = saveDist;
            AutoFarm(camp.x - 1, camp.y, 4, false);
            AutoFarm(camp.x - 1, camp.y + 1, 3, false);
            AutoFarm(camp.x - 2, camp.y, 2, false);
            AutoFarm(camp.x - 2, camp.y + 1, 1, false);
            if (Weather != null) Weather.SetWeather(WeatherKind.Rainy, true);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("14_rain.png");

            // LIFE-04: 19_cave — Kristal Magara ici (cevherler, ametist pariltisi, kazim efekti)
            if (Weather != null) Weather.SetWeather(WeatherKind.Sunny, true);
            if (Cave != null)
            {
                Cave.EnterCave();
                targetCamDist = camDist = 14.5f;
                Player.Teleport(CaveSystem.CaveOrigin + new Vector3(0f, 0f, -0.4f));
                Focus = Player.Pos;
                yield return new WaitForSecondsRealtime(0.9f);
                if (Cave.Ores.Count > 14)
                    PixelVfxSystem.Play(VfxKind.ChopBurst, Cave.Ores[14].pos + Vector3.up * 0.5f, Cfg.Hex("d890ff"), 1.3f, 0.5f);
                yield return new WaitForSecondsRealtime(0.18f);
                yield return Shot("19_cave.png");
                Cave.ExitCave();
            }

            // LIFE-05: 20_tractor — Ciftlik Traktoru ile 3x1 tarla surme & hasat!
            if (Tractor != null)
            {
                Clock.SetHour(14.5f);
                UnlockTractor();
                Vector2Int tBase = new Vector2Int(camp.x - 7, camp.y - 3);
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 3; dx++)
                    {
                        int gi2 = Grid.Idx(tBase.x + dx, tBase.y + dz);
                        Grid.obj[gi2] = ObjType.None;
                        Grid.terrain[gi2] = dx <= 1 ? Terrain.Tilled : Terrain.Grass;
                        Grid.watered[gi2] = dx <= 1;
                        Grid.crop[gi2] = (byte)(dx == 0 ? 4 : (dx == 1 ? 2 : 0));
                        Grid.cropType[gi2] = (byte)(dz == -1 ? 1 : (dz == 0 ? 2 : 3));
                        View.RefreshCell(tBase.x + dx, tBase.y + dz);
                    }
                Tractor.SetParkedPosition(Cfg.CellCenter(tBase.x + 1, tBase.y));
                Tractor.Mount();
                Tractor.SetMode(TractorMode.Plow);
                Tractor.DriveStep(new Vector3(0.95f, 0f, 0f));
                targetCamDist = camDist = 14.5f;
                Focus = Tractor.Pos;
                yield return new WaitForSecondsRealtime(0.85f);
                yield return Shot("20_tractor.png");
                Tractor.Dismount();
            }

            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }
    }
}
