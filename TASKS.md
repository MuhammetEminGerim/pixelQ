# TASKS.md — Filiz Guided Development Roadmap

> **Rule for OpenCode / DeepSeek:** Only execute the specific `TASK-XX` requested by the user. Always read `AGENTS.md` first and run the mandatory verification pipeline before finishing.

---

## Phase 1 — Visual Leap & Clean Foundation

### [DONE] TASK-01: Fix HUD Overlap + Tilted 2.5D Sky Camera & Procedural Pixel Sky
**Goal:** Immediately fix the broken bottom-right HUD overlap and upgrade the flat top-down camera into a vibrant **tilted 2.5D perspective camera** where the **pixel sky, sun/moon, stars, drifting clouds, and distant silhouettes** are clearly visible at the top ~20–25% of the screen.

**Exact Requirements:**
1. **Fix HUD Overlap (`Assets/Scripts/UI/GameUI.cs`):**
   - In `DrawHud()`, the bottom-right control hints (`hx = vw - m - 840f` -> `x = 1054`) overlap hotbar slot 5 (`x = 666..1254`).
   - Redesign the bottom-right hint box so it lives cleanly within `x = 1290..1894` (width ≤ 604) with concise, readable 2-line hints (or compact pill panel matching `ColPanel`) so there is at least `36px` horizontal gap from the hotbar. Also ensure bottom-left panel `hi` ends before `x = 630` (width ≤ 590).
2. **Tilted 2.5D Perspective Camera (`Assets/Scripts/Core/GameBootstrap.cs` & `Assets/Scripts/Player/PlayerController.cs`):**
   - Switch `Cam` from `orthographic = true` to **perspective**:
     - `Cam.orthographic = false;`
     - `Cam.fieldOfView = 45f;` (half-FOV `22.5°`)
     - `Cam.nearClipPlane = 0.2f; Cam.farClipPlane = 150f;`
     - Camera pitch **`14.5°`**, yaw **`35f`** (or `45f` — keep diagonal isometric charm; verify top ray `14.5° - 22.5° = -8°` points UP into open sky so top ~20–25% of the frame shows sky + horizon!).
     - Camera target offset: `Vector3 lookTarget = cf + new Vector3(0f, 1.15f, 0f);`
     - Camera position: `Cam.transform.position = lookTarget - camForward * 14.5f;`
   - In `PlayerController.InputToWorld(Vector2 inp)`, compute ground-plane forward from `ct.forward` projected onto XZ (fallback to `ct.up` only if near-vertical) so WASD movement remains rock-solid at shallow camera pitch.
   - Verify `ScreenToGround` raycasting and clicking on trees/tiles/crops still works accurately (including all 27 `-SelfTest` checks!).
3. **New Module: `Assets/Scripts/World/SkyBackdrop.cs` (≤ 320 lines):**
   - Create a dedicated `SkyBackdrop` MonoBehaviour initialized in `GameBootstrap.Start()` and updated in `Update()` using `DayNight` (`Clock`).
   - **Sky Dome / Backdrop:** Follows camera position (XZ/Y) at distance `~95–120m` (always behind world geometry, rendered with `FilizUnlit` shader — unlit & unaffected by directional shadows).
   - **Dynamic Sky Gradient:** Smooth vertical pixel-banded gradient texture (e.g. `1×64` or `16×64`, `FilterMode.Point`) updated by time of day:
     - **Dawn (05:30–07:30):** warm apricot horizon → dusty rose → pale lavender zenith
     - **Day (07:30–17:30):** bright soft cyan horizon → rich sky blue zenith
     - **Dusk (17:30–20:15):** glowing amber/coral horizon → magenta-violet → deep twilight blue zenith
     - **Night (20:15–05:30):** deep midnight indigo horizon → starry dark navy zenith (slightly eerie plum tint in `RotMode`)
   - **Sun & Moon:** Crisp pixel-art square/stepped sun disc moving across the sky arc during day, crescent/glowing pixel moon at night.
   - **Twinkling Stars:** 40–60 tiny pixel star quads visible at night/twilight, gently pulsing alpha/scale.
   - **Drifting Pixel Clouds:** 10–14 layered blocky pixel clouds drifting slowly across the upper sky, tinted warm pink/gold at dawn/dusk and dark slate at night.
   - **Distant Horizon Silhouette Ring:** Low-cost stepped distant pine-hill / mountain ring around the outside of the 44×44 world (`radius ~36–55m`) tinted to blend naturally with the horizon color so the world edge never looks like a floating slab.
   - **Atmospheric Distance Fog:** Enable subtle linear fog in `DayNight.Apply()` (`RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 26f; RenderSettings.fogEndDistance = 72f;`) synced to the current horizon sky color (keeping sky backdrop unlit/unaffected by fog, or using a simple `FilizSky` shader with `Fog { Mode Off }` so the sky/sun/stars never wash out!).
4. **Update Autoshot (`GameBootstrap.cs`):**
   - Make sure `shots/02_morning.png`, `shots/04_dusk.png`, and `shots/05_night.png` clearly capture the new tilted 2.5D view with sky, clouds/stars, horizon, and fixed HUD.

**Acceptance Criteria:**
- Zero HUD overlap in all `shots/*.png`.
- Sky gradient + clouds/sun (day/dusk) + moon/stars (night) + distant horizon silhouette clearly visible at the top ~20–25% of `02_morning.png`, `04_dusk.png`, `05_night.png`.
- All `-SelfTest` checks PASS (0 FAIL, 0 exceptions) and `-PersistTest` PASS.

---

## Phase 2 — Hades / Brotato Combat Core & Pixel VFX

### [DONE] TASK-02: Snappy Hades/Brotato Combat Core (Dash, Cleave Arc, Hit-Stop, Micro-Shake, Damage Numbers)
**Goal:** Transform Rot combat from clunky single-target clicks into snappy, rhythmic, flow-state action (*Hades / Brotato / UBERMOSH* feel) while keeping daytime cozy farming 100% intact.

**Exact Requirements:**
1. **New Module `Assets/Scripts/Combat/CombatSystem.cs` (≤ 320 lines):**
   - **Dash (Space tap while moving, or Right-Click when not building, or `Q`/Shift-tap — keep `Space` tool-use intact when standing still OR bind Dash cleanly to `Right-Click` (when not in Build mode) + `Q` key, and show `Sağ tık / Q: Atıl` / `R-Click / Q: Dash` in controls!):**
     - Wait: `Space` is currently "use tool in front" and `SelfTest` may check Space — so bind **Dash** to **`Right-Click` (when `Build == BuildKind.None`) AND `Q` key** (plus `LeftControl` as alt), keeping `Space` and `WASD` + `Shift` sprint 100% backwards-compatible!
     - Dash impulse: fast burst (`~3.4` tiles over `0.16s`) along current movement direction (or facing/mouse direction if standing still), with `0.22s` invulnerability (`Player.Invuln`), `0.75s` cooldown, crisp dust trail particles, and subtle squash/stretch visual lean.
     - Safe collision: steps smoothly through `Player.TryMove(...)` so the player can NEVER clip into solid walls/trees/water.
   - **Cleave Melee Slash Arc (Hades / UBERMOSH feel):**
     - When attacking with Axe/Tool (slot 5) OR clicking near a Rot with any tool, perform a **directional melee cleave arc** (`range ~2.25m`, `arc ~130°` toward mouse/facing) that can hit **multiple Rots at once**!
     - Spawn a crisp **pixel-art slash arc mesh/quad** (using `FilizSkySprite` / procedural curved 16×16 point-filtered pixel slash texture) sweeping in front of the player for `0.14s`, tinted warm gold/white.
     - Add a **0.35s combo rhythm** (alternating left→right / right→left slash flip, 3rd hit deals `+1` bonus crit damage with golden spark!).
   - **Game Feel ("Juice"):**
     - **Hit-Stop:** `0.035s` micro hit-stop (`hitStopTimer` pausing combat/zombie/player movement updates cleanly without freezing UI or coroutines — do NOT set `Time.timeScale = 0` so tests/coroutines never stall!).
     - **Camera Micro-Shake:** Small damped trauma offset applied in `GameBootstrap.Update()` (`Cam.transform.position += Combat.ShakeOffset`), subtle on hits (`0.08–0.16m`) and dash (`0.04m`).
     - **Smooth Knockback on Rots:** Give `Z` a `knockVel` velocity decay (instead of instant teleporting) so Rots slide back cleanly with hit flash + dust.
   - **Optional Auto-Swing Flow:** Holding left-click while in Rot combat swings smoothly on cooldown (`0.34s`).
2. **New Module `Assets/Scripts/Combat/DamageNumbers.cs` (≤ 180 lines):**
   - Lightweight pooled floating pixel-style damage numbers rendered in `GameUI` (or world-to-screen IMGUI overlay in `1920×1080` virtual coords using `Cam.WorldToViewportPoint` mapped to `ViewRect`).
   - Pops upward with slight horizontal spread + scale bounce, white for normal hits (`2`), bright gold for 3rd-hit crits (`3!`), red for player damage (`-1`).
3. **HUD Dash Cooldown Indicator (`Assets/Scripts/UI/GameUI.cs`):**
   - In `RotMode` (or always when dash is on cooldown), show a sleek compact **Dash ready/cooldown pip** neatly tucked beside the hearts under the top-left clock panel (zero overlap!).
4. **Wider Default Camera + Smooth Scroll-Wheel Zoom (`Assets/Scripts/Core/GameBootstrap.cs`, `Assets/Scripts/Player/PlayerController.cs`, `Assets/Scripts/Time/DayNight.cs`):**
   - Pull the default camera distance back from `14.5f` to **`17.5f`** so the camp clearing and combat space feel comfortably spacious (not cramped).
   - Add smooth **Mouse Scroll-Wheel Zoom** during `GameState.Playing` (when pointer is not over modal UI):
     - `targetCamDist` clamped between **`11.5f` (cozy close-up)** and **`24.5f` (wide tactical view)**, default `17.5f`, smoothly damped (`Mathf.Lerp` / exponential damping) into `camDist`.
     - Gently scale camera pitch from `13.5°` (close) to `17.0°` (far) — keeping default `17.5f` around `~15.0°` so the sky & horizon STILL remain clearly visible in the top ~18–25% of the frame!
     - Scale linear fog distances smoothly with `camDist` (e.g. `fogStart = camDist + 13f`, `fogEnd = camDist + 58f`) so zooming out never fogs over the player or camp.
     - In `PlayerController.HandleInput()`, reassign plain `Mouse ScrollWheel` to camera zoom (call `Game.AdjustZoom(wheel)`), and move scroll tool-switching to **`Shift + Scroll`** (keeping `1-5` keys and hotbar clicks unchanged).
5. **Camp Visual Polish (`Assets/Scripts/Core/GameBootstrap.cs`):**
   - In `PlaceInitialCamp()`, move the initial `Tent` behind the camp center relative to the camera (e.g. `CampCell.x - 1, CampCell.y + 1` or `CampCell.x + 1, CampCell.y + 2` where it doesn't sit in front of the player at `CampCenter` — verify in `02_morning.png` that the player's full body & campfire are clearly visible without the tent roof blocking them, while keeping `PersistTest` cell `(22, 23)` and `SelfTest` intact!).
6. **Localization & Self-Tests (`Cfg.cs`, `GameBootstrap.cs`):**
   - Add TR+EN keys for dash & zoom hints (`hint_br_1` / `hint_br_2` updated cleanly within `604px`), crit/dash feedback.
   - Add `SelfTest` checks for: `CombatSystem` initialized, `TryDash()` moves player safely & triggers cooldown + invuln, `CleaveAttack()` hits multiple Rots and spawns damage numbers, `hitStop` and `ShakeOffset` decay cleanly to 0, and `AdjustZoom()` clamps cleanly within `11.5..24.5` while keeping sky visible at default zoom.
   - Capture a combat action moment in `shots/06_rot.png` (showing slash arc + floating damage numbers + Rots!).

**Acceptance Criteria:**
- Default camera feels comfortably spacious (`~17.5m`), scroll wheel smoothly zooms in/out (`11.5..24.5m`) without breaking sky visibility or raycast targeting.
- Dash feels crisp, cannot clip walls, has clear visual trail + HUD pip.
- Cleave hits multiple Rots with visible pixel slash arc, floating damage numbers, micro hit-stop, and camera micro-shake.
- Player is clearly visible at camp (not hidden behind tent roof) in `02_morning.png`.
- `06_rot.png` clearly shows live action (slash arc and/or damage numbers).
- Zero HUD overlap, 0 compile errors, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [DONE] TASK-03: Pixel VFX System (`pixelfx`-Style Multi-Frame Animated Pixel Effects)
**Goal:** Give EVERY daytime and nighttime action unmistakable, joyful, high-craft **pixel-art animated VFX** (inspired by `https://patch-gg.github.io/pixelfx/`) so the game immediately feels alive and juicy from the very first click — fixing the weak/barely-visible slash & dash feedback from TASK-02.

**Exact Requirements:**
1. **New Module `Assets/Scripts/VFX/PixelVfxLibrary.cs` (≤ 330 lines):**
   - Procedurally generates crisp **multi-frame pixel-art sprite sheets** (`FilterMode.Point`, `TextureWrapMode.Clamp`, `RGBA32`, transparent background, high-contrast outlines/highlights) once at startup and caches them:
     - `SlashArc` (6 frames × 32×32): bold sweeping crescent arc (bright white core + warm gold or cyan trail + trailing pixel sparks; 180° sweeping motion across frames 0→5).
     - `HitSpark` (6 frames × 24×24): expanding pixel starburst + crisp cross-flash + flying spark dots.
     - `DashBurst` (6 frames × 24×24): stylized pixel wind-ring + rolling dust cloud puffs expanding outward.
     - `WaterSplash` (6 frames × 24×24): animated sky-blue water droplet arc + expanding ground puddle ripple.
     - `HarvestSparkle` (6 frames × 24×24): golden/emerald 4-point twinkling pixel stars + rising leaf pixels.
     - `ChopBurst` (6 frames × 24×24): warm wood/stone impact burst + shockwave puff.
     - `RotPop` (7 frames × 32×32): juicy purple-lime spore cloud + orange ember ring when a Rot is defeated.
   - Expose frame-slice UV helpers or `Texture2D[]` frames per `VfxKind` so `PixelVfxSystem` swaps frames cleanly with zero per-frame allocation.
2. **New Module `Assets/Scripts/VFX/PixelVfxSystem.cs` (≤ 300 lines):**
   - Pooled billboard & ground-tilted quad emitter (`48` pooled quads using `FilizSkySprite` shader + `MaterialPropertyBlock` or per-pool cached material instance — zero `new GameObject` or `new Material` in `Update()`!).
   - Supports two orientations:
     - **Billboard** (faces `Game.Cam.transform.rotation`) for `HitSpark`, `DashBurst`, `WaterSplash`, `HarvestSparkle`, `ChopBurst`, `RotPop`.
     - **Ground-tilted slash plane** (e.g. pitched `~58°` toward camera / tilted horizontal around player yaw at `y = 0.65f`, `scale ~2.8–3.2m`, supports horizontal mirror flip for alternating left/right combo!) so `SlashArc` is **huge, vibrant, and impossible to miss** in 2.5D view!
   - Public static/instance helpers: `Play(VfxKind kind, Vector3 pos, Color tint, float scale = 1f, float duration = 0.28f)` and `PlaySlash(Vector3 pos, float yawDeg, bool flip, bool crit)`.
3. **Upgrade Combat & Daytime Juice Hookups (minimal edits):**
   - `Assets/Scripts/Combat/CombatSystem.cs`:
     - Replace the weak single-frame `slashGo` quad with `PixelVfxSystem.PlaySlash(...)` (bright cyan-white on hits 1–2, blazing gold on 3rd-hit crit!).
     - On `TryDash(...)`, spawn `VfxKind.DashBurst` at takeoff AND 2–3 trailing puff/sparkle bursts along the dash path so pressing `Right-Click` or `Q` feels unmistakably snappy even during daytime!
     - Also allow Axe (`Tool.Axe`, slot 5) left-click in open air (within reach, non-interactable empty grass) in `RotMode` to perform a snappy cleave swing with slash VFX so players can immediately feel combat flow!
   - `Assets/Scripts/Combat/DamageNumbers.cs`:
     - Upgrade damage numbers with a crisp **4-way dark outline** (`±2px`) and slightly larger font (`30` normal, `36` crit) so numbers pop cleanly against bright campfire light.
   - `Assets/Scripts/World/ZombieSystem.cs`:
     - Spawn `VfxKind.HitSpark` on hit and `VfxKind.RotPop` on kill!
   - `Assets/Scripts/Player/PlayerController.cs`:
     - Hook `PixelVfxSystem` into daytime actions: `WaterSplash` when watering, `HarvestSparkle` when harvesting crops/bushes or planting, `ChopBurst` when tilling/chopping trees/mining rocks!
   - `Assets/Scripts/Core/GameBootstrap.cs`:
     - Initialize `PixelVfxSystem` in `Start()`, tick it in `Update()`, add `SelfTest` checks verifying `PixelVfxLibrary` built all 7 `VfxKind` frame sets with `FilterMode.Point` and `PixelVfxSystem.Play`/`PlaySlash` activates pooled VFX cleanly and recycles them to 0 active after lifetime.
     - Capture daytime VFX (`WaterSplash` / `HarvestSparkle`) in `shots/03_farm.png` and vivid combat VFX (`SlashArc` + `HitSpark` + outlined damage numbers) in `shots/06_rot.png`.

**Acceptance Criteria:**
- `shots/06_rot.png` clearly shows a bold, unmistakable animated pixel crescent `SlashArc` + `HitSpark` + crisp outlined damage numbers!
- `shots/03_farm.png` clearly shows crisp daytime pixel VFX (`WaterSplash` or `HarvestSparkle`)!
- Dash (`Right-Click` / `Q`) leaves an immediate, unmistakable pixel wind/dust burst trail.
- All new textures use `FilterMode.Point` and `TextureWrapMode.Clamp`.
- Zero HUD overlap, 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [DONE] TASK-03B: Expanded 96×96 Multi-Biome Valley, 360° Camera Orbit, Space Dash & Pixel Minimap
**Goal:** Replace the cramped `44×44` single-meadow yard with an expansive, living **`96×96` multi-biome valley** (Pond, Pine & Mushroom Grove, Ancient Stone Circle Highland, Wildflower Arena, connecting dirt paths), add smooth **360° Right-Click Drag camera rotation**, move **Dash to `Space`** (*Hades/Brotato* muscle memory), and add a crisp **Pixel Minimap** so exploration feels effortless.

**Exact Requirements:**
1. **New Module `Assets/Scripts/World/WorldBiomes.cs` (≤ 300 lines):**
   - Increase `Cfg.N = 96`, `Cfg.Border = 4` (playable `88×88` = ~7.5× larger!).
   - Extend `Terrain` enum in `Cfg.cs` with `Water` and `Path` (`enum Terrain : byte { Grass, Tilled, Water, Path }`).
   - Implement deterministic biome & landmark generation called by `WorldGrid.Generate(int seed)`:
     - **Center Camp Meadow** (`r < 12` around `CampCell`): flat fertile meadow, dirt paths (`Terrain.Path`) gently winding out toward the 4 outer biomes.
     - **Shimmering Pond** (SE area around `CampCell + (17, -12)`, organic Perlin radius `6..8` tiles): `Terrain.Water` tiles (non-walkable, non-tillable, non-buildable in `WorldGrid.IsSolid`) with sandy shore tint & reed/lily decor along the edge.
     - **Deep Pine & Mushroom Grove** (NW area): lush dark mossy grass, denser pine trees, extra bushes & mushroom clusters.
     - **Rocky Highland & Ancient Stone Circle** (NE area around `CampCell + (18, 17)`): rocky olive-slate grass, abundant stone rocks, plus a clear ring of 6 tall weathered stone monoliths (rendered in `WorldView` or `Props` as a landmark without blocking the center clearing).
     - **Wildflower Valley** (SW area): bright warm sunlit meadow, extra wildflowers/berry bushes, wide open space ideal for high-speed combat kiting.
   - Provide `BiomeColor(int ix, int iz, Terrain t)` helper so `WorldView` renders rich ground tinting + shimmering animated water surface quads (subtle pixel wave shimmer in `WorldView.Update()`).
   - Ensure `WorldView.BuildGround` / `BuildDecor` / `BuildBorder` use `Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32` when needed so `96×96` meshes never hit the 65k vertex cap.
   - Update `SkyBackdrop` silhouette ring radius (`~76..98m`, centered on camera XZ, `Cam.farClipPlane = 180f`) so distant mountain/forest silhouettes ALWAYS surround the horizon cleanly anywhere inside the `96×96` map and NEVER cut across playable terrain!
   - Update `PlayerController.PlanPathTo` with a safe search cap (`maxVisited = 1400`) so clicking across the larger map never stalls a frame.
2. **Backwards-Compatible Save & Relative Test Coords (`SaveSystem.cs`, `GameBootstrap.cs`):**
   - In `SaveSystem.Load()`, if an older `44×44` (`1936`-length) save is loaded, cleanly migrate its grid arrays centered into `96×96` (offset `+26, +26`) rather than crashing; `96×96` saves load directly.
   - Update `PersistTestA` and `Start()` persist check in `GameBootstrap.cs` to use `new Vector2Int(Cfg.CampCell.x, Cfg.CampCell.y + 1)` instead of hardcoded `(22, 23)`!
   - Update camera clamp `lim = Cfg.N * 0.5f - 9f` so the player can walk and explore all the way to the forest borders.
3. **360° Smooth Camera Rotation + `Space` Dash (`GameBootstrap.cs`, `PlayerController.cs`, `Cfg.cs`):**
   - Add smooth 360° camera orbit (`targetCamYaw` damped into `camYaw`, default `45f`):
     - **Right-Click Drag** (`> 6px` mouse movement while holding RMB) OR **Middle-Click Drag** rotates `targetCamYaw` smoothly (`~0.30 deg/px`).
     - **Quick Right-Click** (`<= 6px` drag on release) cancels Build mode or auto-walk (no conflict with rotation!).
     - Optional keyboard rotate backup: `[` / `]` or `PageUp` / `PageDown` (small helper `AdjustCamYaw(float deltaDeg)`).
     - Verify `SkyBackdrop`, `PlayerController.InputToWorld`, `CombatSystem`, and `PixelVfxSystem` billboards stay 100% synced at ANY `camYaw` (`0°..360°`)!
   - Rebind **Dash** to **`Space`** (primary *Hades/Brotato* key!) + keep `Q` and `LeftControl` as secondary Dash keys (remove single-click RMB Dash so RMB is cleanly dedicated to Drag-Orbit / Cancel!).
   - Move keyboard "use tool in front" to **`F`** key (keep a public `Player.UseToolInFront()` method so tests remain clean).
   - Update TR+EN control hints (`hint_br_1` / `hint_br_2`) cleanly within `604px` (zero overlap!): e.g. `Space: Atıl · Sağ sürükle: Döndür · Tekerlek: Zoom` / `Sol tık: Uygula · E: Kullan · B: İnşa · Esc: Menü`.
4. **New Module `Assets/Scripts/UI/MinimapUI.cs` (≤ 220 lines):**
   - Crisp pixel-art minimap (`152×152` virtual px inside a dark `ColPanel` frame with subtle border, positioned top-right below the resource bar at `x = vw - 26 - 160`, `y = 108` — automatically hidden while `Build` panel is open so zero overlap!).
   - Generates a cached `96×96` `FilterMode.Point` `Texture2D` from `WorldGrid` showing biomes, dirt paths, blue shimmering pond, stone circle, trees/rocks, bright orange **Campfire dot**, bright white **Player dot + camera view direction indicator**, and red **Rot dots** at night!
   - Refreshes efficiently only when terrain/objects change (plus live dynamic dots for player/Rots — zero per-frame texture rebuilds!).
   - Register minimap rect via `GameUI` blocker so clicks on it don't trigger world clicks.
5. **Self-Tests & Screenshots (`GameBootstrap.cs`):**
   - Add `SelfTest` checks verifying: `Cfg.N == 96`, Pond has `Terrain.Water` tiles & `IsSolid` blocks walking on water, `AdjustCamYaw(90f)` rotates camera yaw cleanly & `InputToWorld` stays aligned with rotated camera, `Space` Dash + `MinimapUI` initialized cleanly.
   - Make sure `shots/02_morning.png` shows the expanded camp + minimap + updated controls cleanly, and verify no mountain silhouette clips inside the playable ground.

**Acceptance Criteria:**
- Map is `96×96` with distinct visible biomes (Pond, Pine Grove, Ancient Stone Circle, Wildflower Meadow, dirt paths) and smooth 60 FPS startup/runtime.
- Right-Click Drag smoothly rotates camera 360° with aligned WASD + sky + VFX; quick Right-Click still cancels Build/auto-walk.
- `Space` triggers crisp Dash with `DashBurst` VFX; `Scroll` zooms smoothly.
- Pixel Minimap sits cleanly top-right below resources with zero overlap (and hides cleanly when Build panel is open).
- Zero HUD overlap, 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [DONE] TASK-03C: Crisp HD-Pixel Visual Overhaul (Native Render + 16×16 Point Pixel Textures) & Space-Only Dash
**Goal:** Eliminate the blurry/shimmering 360p Bayer-dither distortion and deliver **razor-sharp HD-Pixel art** (*A Short Hike / Minecraft / Octopath* clarity) by rendering at full native resolution with real `16×16` `FilterMode.Point` pixel textures across terrain, water, foliage, bark, stone, and camp structures — plus clean up Dash to **Space-only**.

**Exact Requirements:**
1. **Native Full-Resolution Crisp Render (Default) + Optional Retro Toggle (`GameBootstrap.cs`, `GameUI.cs`, `SaveSystem.cs`, `Cfg.cs`):**
   - Add `public bool retroPixel = false;` to `SettingsData` and `public static bool retroPixel = false;` to `Settings` (defaults to `false` for old `settings.json` files too!).
   - Add `ApplyRenderMode(bool retro)` in `GameBootstrap.cs`:
     - When `retro == false` (**NEW DEFAULT**): `Cam.targetTexture = null;`, `Cam.allowMSAA = true;`, `QualitySettings.antiAliasing = 2;`, disable `PixelCamFx`, `Cam.ResetAspect();`, `ViewRect = new Rect(0f, 0f, Screen.width, Screen.height);`, and do NOT blit `RT` in `GameUI.OnGUI()`.
     - When `retro == true`: keep legacy `640×360` `RT` + `PixelCamFx` path cleanly working.
     - Ensure `MouseToGround` / `ScreenToGround` and `DamageNumbers` work accurately in BOTH modes (when `Cam.targetTexture == null`, use `Input.mousePosition` directly with `Cam.ScreenPointToRay` and `Screen.width / Screen.height`).
   - Add a clean **Retro Piksel / Retro Pixel** toggle row in the Pause Settings panel (`GameUI.cs` + TR/EN keys in `Cfg.cs`).
   - Upgrade directional Sun shadow clarity (`sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.18f; sun.shadowResolution = LightShadowResolution.High;` or `Medium`).
2. **New Module `Assets/Scripts/Core/PixelTextures.cs` (≤ 260 lines):**
   - Procedurally generates crisp, tileable **`16×16` `FilterMode.Point`, `TextureWrapMode.Repeat`, `mipChain = false`** pixel-art detail textures (grayscale/warm-neutral values around `0.84..1.08` so vertex colors tint them naturally without turning muddy or noisy!):
     - `Grass` (soft pixel grass blades & tiny subtle tufts)
     - `Soil` (pixel dirt grain & pebbles for paths/tilled soil)
     - `Water` (crisp pixel water ripple highlights)
     - `Wood` (vertical pixel bark/plank grain for tree trunks, fences, workbench, crate)
     - `Foliage` (clustered pixel leaf stipple for tree canopies & bushes)
     - `Stone` (crisp pixel stone blocks/cracks for boulders & monoliths)
     - `Cloth` (subtle pixel weave for tent & characters)
   - Create shared cached materials in `MatLib` (`OpaqueGrass`, `OpaqueSoil`, `OpaqueWater`, `OpaqueWood`, `OpaqueFoliage`, `OpaqueStone`, `OpaqueCloth` — all using `Filiz/VertexColor` with `_MainTex` set to the matching `PixelTextures` texture, keeping `MatLib.Opaque` as clean default `Cloth`/neutral).
3. **UV-Mapped Pixel Shader & MeshKit (`FilizVertexColor.shader`, `MeshKit.cs`, `WorldView.cs`, `Props.cs`):**
   - Update `Assets/Resources/Shaders/FilizVertexColor.shader` to include `_MainTex ("Pixel Tex", 2D) = "white" {}` and multiply `tex2D(_MainTex, IN.uv_MainTex).rgb * IN.color.rgb * _BaseColor.rgb` (preserving `addshadow`, `fullforwardshadows`, `_Emission`).
   - Update `MeshKit.Builder` to generate **world-proportional UVs** (`uv` list in `Face(...)`, scaled by `hu * 2f` and `hw * 2f` so every `1m × 1m` surface displays exactly one crisp `16×16` pixel tile — ZERO stretched pixels on tall monoliths, wide roofs, or ground quads!).
   - Assign the appropriate textured material (`MatLib.OpaqueGrass`, `OpaqueWater`, `OpaqueFoliage`, `OpaqueWood`, `OpaqueStone`, `OpaqueSoil`, `OpaqueCloth`) in `WorldView.cs` (ground, water, monoliths, border forest, soil) and `Props.cs` (trees, rocks, bushes, fences, tent, workbench, crops).
4. **Clean Controls — Space-Only Dash (`PlayerController.cs`):**
   - Remove `KeyCode.Q` and `KeyCode.LeftControl` from Dash input! **ONLY `KeyCode.Space`** triggers Dash (`Combat.TryDash`).
5. **Self-Tests & Visual Verification (`GameBootstrap.cs`):**
   - Add `SelfTest` checks verifying: `Settings.retroPixel == false` by default (`Cam.targetTexture == null`), `PixelTextures` built all 7 `16×16` `Point+Repeat` textures, `ApplyRenderMode(true)` and `ApplyRenderMode(false)` toggle cleanly without breaking `ScreenToGround`, and `Q`/`LeftControl` are no longer bound to Dash (only `Space`).
   - Inspect `shots/02_morning.png`, `06_rot.png`, `11_pond.png`, `12_stone_circle.png`, `13_wildflower.png` to verify razor-sharp HD-Pixel clarity with crisp 16×16 pixel textures and ZERO 360p mud/shimmer!

**Acceptance Criteria:**
- Native full-resolution crisp rendering by default (no 360p shimmering/Bayer dither noise), while retaining unmistakable **pixel-art identity** via crisp 16×16 `FilterMode.Point` textures on ground, trees, rocks, water, and structures.
- Dash triggers ONLY on `Space` (`Q` and `LeftControl` freed).
- Pause Settings includes working `Retro Piksel` toggle (TR + EN).
- Zero HUD overlap, 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [DONE] TASK-03D: Chunk-Streamed 256×256 Elevated World (Hills, Walkable Ramps, Cliffs, Sunken Lake, Tree Occlusion Fade & Delta Save)
*(Superseded visually by TASK-04A pivot per user request: removing Minecraft cubes, cliff walls, and ramp locks in favor of Pure 2D Stardew/Brotato Pixel Art.)*

### [DONE] TASK-04A: Pure 2D Stardew / Brotato Pixel-Art Overhaul (Zero Cubes, Zero Cliffs/Ramps, Real PNG Sprites & Top-Down Camera)
**Goal:** Eliminate ALL 3D Minecraft cubes, blocky cliffs, ramp barriers, and the 3rd-person camera — transforming **Filiz** into a crisp, vibrant **Pure 2D 3/4 Top-Down *Stardew Valley + Brotato* pixel-art game** using the generated dark-outlined PNG sprite sheets in `Assets/Resources/Sprites/` on a completely open, freely walkable `256×256` multi-biome valley.

**Exact Requirements:**
1. **Lit & Alpha Pixel Sprite Shaders (`Assets/Resources/Shaders/`):**
   - Create `Assets/Resources/Shaders/FilizSpriteLit.shader`:
     - Surface Lambert shader (`#pragma surface surf Lambert alphatest:_Cutoff fullforwardshadows addshadow vertex:vert`, `Cull Off`), supporting `_MainTex`, `_MainTex_ST` (so `MaterialPropertyBlock` can flip/slice sprite frames cleanly!), `_BaseColor`, and `_Emission`.
     - Inside `vert(inout appdata_full v, out Input o)`, compute `o.uv_Tex = v.texcoord.xy * _MainTex_ST.xy + _MainTex_ST.zw;` cleanly so `MaterialPropertyBlock` UV sub-rects and negative-X mirroring work reliably.
   - Create `Assets/Resources/Shaders/FilizSpriteBlend.shader`:
     - Transparent alpha-blend shader (`Tags { "Queue"="Transparent" "RenderType"="Transparent" }`, `ZWrite Off`, `Cull Off`, `Blend SrcAlpha OneMinusSrcAlpha`, `Fog { Mode Off }`) supporting `_MainTex`, `_MainTex_ST`, `_BaseColor`, `_Emission` — used for soft ground drop shadows (`shadow.png`), animated campfire flame (`flame.png`), and `path_auto` / `water_auto` smooth edge overlays.
2. **New Module `Assets/Scripts/Core/PixelSprites.cs` (≤ 300 lines):**
   - Loads and caches the 12 PNG sprite sheets from `Assets/Resources/Sprites/` (`player`, `rot`, `trees`, `nature`, `camp`, `flame`, `crops`, `decor`, `tiles`, `path_auto`, `water_auto`, `shadow`), ensuring `FilterMode.Point` + `TextureWrapMode.Clamp`.
   - Builds shared cached `UnitSpriteQuad` mesh (bottom-center anchored `x in [-0.5, 0.5]`, `y in [0, 1]`, `z = 0`, facing `-Z`) and cached shared `Material`s (`MatLit`, `MatBlend` per sheet texture) so every sprite renders with `MaterialPropertyBlock` and **ZERO per-frame mesh/material allocations**!
   - Provides `SetCell(Renderer r, int col, int row, int cols, int rows, bool flipX, Color tint, Color? emission = null)` with exact PNG-top-origin UV math:
     - `float sx = 1f / cols; float sy = 1f / rows;`
     - `float ox = col * sx; float oy = 1f - (row + 1) * sy;` (so PNG row 0 = top of sheet!)
     - If `flipX`: `st = new Vector4(-sx, sy, ox + sx, oy)` (plus tiny half-texel inset `0.001f` if needed to avoid neighbor bleeding).
   - Provides `CreateCard(string name, Transform parent, Texture2D tex, int col, int row, int cols, int rows, float w, float h, bool lit = true, bool addShadow = true, float shadowScale = 1f)` placing the card tilted at `Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f)` (facing the `55°` camera 1:1 with zero distortion!) and optional `shadow.png` quad flat on ground (`y = 0.014f`).
3. **Remove ALL Cliff/Ramp Barriers & Set Open Smooth 256×256 Ground (`WorldGrid.cs`, `WorldBiomes.cs`, `ChunkTerrain.cs`, `ChunkWorldView.cs`):**
   - Keep `Cfg.N = 256`, `Cfg.Border = 6`, and keep `WorldGrid.height[]`/`rampDir[]` arrays for save compatibility — but set `height[i] = 1` and `rampDir[i] = 0` for all cells (`WorldGrid.HeightAt` always returns `0f`), and **remove all cliff-height movement/A* blocking** in `WorldGrid.CanStep` / `CanMove` so the player and Rots can walk and dash freely everywhere across all biomes (only Water, Trees, Rocks, Monoliths, Structures block)!
   - Refactor `ChunkTerrain.cs` (≤ 300 lines) to build organic 2D Stardew ground chunks (`16×16` tiles) using `MeshKit.Builder` with custom UV rect support (`QuadY_UV`):
     - Base ground layer (`y = 0f`): seamless `tiles.png` (`4×2`) biome grass (Meadow, Pine Moss, Wildflower, Rocky Highland) with gentle organic Perlin tinting.
     - Dirt Path overlay (`y = 0.006f`): `path_auto.png` (`4×4` 16-mask cardinal auto-tile `N=1 (+Z), E=2 (+X), S=4 (-Z), W=8 (-X)`!) so dirt paths curve organically with rounded edges!
     - Water Pond overlay (`y = 0.008f`): `water_auto.png` (`4×4` 16-mask cardinal auto-tile) so lakes/ponds have organic rounded sandy beaches!
     - Tilled Soil overlay (`y = 0.010f`): `tiles.png` dry/wet soil furrows!
4. **Replace ALL Cube Props, Player, Rots & Structures with 2D Sprites (`Props.cs`, `PlayerController.cs`, `ZombieSystem.cs`, `WorldView.cs`):**
   - **Zero `MeshKit.BoxObject` cubes anywhere in the scene!**
   - `Props.cs`: replace every 3D cube model (`Tree` oak/pine from `trees.png` `2.6×3.5m`, `Bush`/`BushPicked`/`Rock`/`RockSmall`/`Stump` from `nature.png`, `Tent`/`Campfire`/`Workbench`/`Crate`/`Lantern`/`Fence` from `camp.png`, `Crop` stages 1..4 from `crops.png`) with crisp `PixelSprites.CreateCard(...)` sprite cards + ground drop shadow!
   - `WorldView.cs`:
     - Replace `Monolith` cubes with `camp.png` monolith sprites (`col 2,3 / row 1`), replace `Decor` cubes with `decor.png` flowers/mushrooms/grass tufts & `nature.png` reeds/lilies!
     - Replace `Campfire` 3D cube flames with animated `flame.png` 4-frame sprite card (`0.85×0.85m`, glowing orange point light preserved!).
     - Remove `UnderPlane` giant cube/quad mud look; set `Cam.backgroundColor = H("1c3a25")`.
   - `PlayerController.cs`:
     - Replace 3D box farmer (`BuildVisual()`) with crisp `player.png` sprite card (`1.45×1.45m` + `shadow.png`), animated in `UpdateAnim(dt)`: Idle (`col 0, row 0`), Walk (`col 1/2, row 0`), Dash (`col 3, row 0`), Swing (`col 0/1, row 1`), Hurt (`col 2, row 1`), flipped left/right (`flipX`) based on movement/aim X!
     - Keep `Space`-only Dash, `WASD` movement, `F` tool use, `Left-Click` farm/attack/walk, `Scroll` zoom (`orthographicSize 4.6..11.0`, default `7.0`), `E` interact, `B` build, and remove 360° camera rotation (camera is fixed `yaw = 0°`, `pitch = 55°`!).
   - `ZombieSystem.cs`:
     - Replace 3D box Rot with crisp `rot.png` sprite card (`1.25×1.25m` + `shadow.png`), animated bobbing (`col 0..2`) + hurt flash (`col 3`), `flipX` facing player!
5. **Fixed 3/4 Top-Down Orthographic Camera (`GameBootstrap.cs`, `DayNight.cs`, `SkyBackdrop.cs`, `TreeOcclusionFade.cs`, `PixelVfxSystem.cs`, `GameUI.cs`, `Cfg.cs`):**
   - Set `Cam.orthographic = true; Cam.orthographicSize = 7.0f;` (`ZoomMin = 4.6f`, `ZoomMax = 11.0f`, `TopDownPitch = 55f`, fixed `yaw = 0f`, `Cam.transform.position = cf - camForward * 24f`), `RenderSettings.fog = false`, `SkyBackdrop` disabled/skipped in 2D top-down mode!
   - Update `PixelVfxSystem.cs` so `SlashArc` and all VFX orient cleanly toward the `55°` orthographic camera (bold, unmistakable `SlashArc` sweeping across the ground/enemies!).
   - Update `TreeOcclusionFade.cs` so if the player walks directly north behind a tall tree sprite (`|dx| < 1.0f`, `dz` `0..2.2m` north of player), that tree sprite gently fades to `alpha ~0.4f` so the player is always visible!
   - Update HUD bottom-right hint keys (`hint_br_1` / `hint_br_2` TR+EN) to reflect fixed top-down controls (`Space: Atıl · Tekerlek: Zoom · Sol tık: Uygula` / `F: Kullan · E: Etkileşim · B: İnşa · Esc: Menü`).
   - Update `SelfTest` checks in `GameBootstrap.cs` for: `Cam.orthographic == true`, `PixelSprites` loaded all 12 sheets with `FilterMode.Point`, zero cliff movement blocking between biomes, `Space` Dash + `CleaveAttack` + `PixelVfxSystem` + `AdjustZoom` + `SaveSystem` v2 + `PersistTest` all PASS!
   - Visually inspect `shots/01_title.png`, `02_morning.png`, `03_farm.png`, `04_dusk.png`, `06_rot.png`, `11_pond.png`, `12_stone_circle.png`, `13_wildflower.png` to confirm **ZERO cubes, ZERO upside-down sprites, crisp Stardew-style 2D pixel art!**

**Acceptance Criteria:**
- Zero 3D cubes, zero blocky terrain cliffs, zero ramp barriers — open, smoothly walkable `256×256` Stardew-style 2D pixel-art world.
- Crisp dark-outlined 2D pixel sprites for player, Rots, trees, rocks, bushes, crops, campfire, tent, workbench, fences, flowers, reeds, lilies, and monoliths.
- Smooth rounded dirt paths (`path_auto.png`) and sandy-shore lakes (`water_auto.png`).
- Fixed 55° orthographic 3/4 top-down camera with smooth scroll zoom (`4.6..11.0`), crisp HUD, zero overlap.
- 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [DONE] TASK-04B: Real `patch-gg/pixelfx` VFX + Living Weather System + Concept-1 World Lushness
**Goal:** Wire the already-exported MIT `Assets/Resources/PixelFX/` sprite sheets + upgraded `Assets/Resources/Sprites/` sheets into Unity, build a full `WeatherSystem` (Sunny / Breezy / Rainy / Stormy), and widen/smooth paths & prop scales so the live game matches our Concept 1 (*Stardew* × *Hades/Brotato*) quality target.
> **NOTE:** `Assets/Resources/PixelFX/` (12 PNG + JSON sprite sheets) and `Assets/Resources/Sprites/*.png` are ALREADY generated and committed on disk. Do NOT run `export_pixelfx.mjs` or `make_sprites.py`.

1. **Sprite-Sheet UV Slicing in `FilizSkySprite.shader` (`Assets/Resources/Shaders/FilizSkySprite.shader`):**
   - Add `float4 _MainTex_ST;` and `o.uv = TRANSFORM_TEX(v.uv, _MainTex);` in `vert` so `MaterialPropertyBlock.SetVector("_MainTex_ST", ...)` cleanly slices sprite-sheet grids without breaking existing `_BaseColor` / `_Emission` usage.

2. **New File `Assets/Scripts/VFX/PixelFxAsset.cs` (≤ 200 lines, `namespace Filiz`):**
   - `[Serializable] class ClipMeta` matching the `.json` files in `Assets/Resources/PixelFX/` (`id, fps, loop, frames, columns, rows, frameW, frameH, pivotX, pivotY`).
   - `Clip` class holding loaded `Texture2D` (`FilterMode.Point`, `TextureWrapMode.Clamp`), `cols, rows, frames, fps, loop`.
   - `static readonly string[] AllIds` covering all 12 sheets: `"fire/campfire"`, `"melee/sword-slash"`, `"melee/heavy-cleave"`, `"nature/spore-burst"`, `"nature/healing-bloom"`, `"water/ripples"`, `"water/rain-splash"`, `"critters/butterfly"`, `"weather/rain"`, `"weather/falling-leaves"`, `"weather/fireflies"`, `"weather/storm"`.
   - `Get(string id)` lazy-loads + caches `Resources.Load<Texture2D>("PixelFX/" + id)` and `Resources.Load<TextAsset>("PixelFX/" + id)` via `JsonUtility.FromJson<ClipMeta>`.
   - `FrameST(Clip clip, int frameIdx, float mirrorX = 1f)` returning `Vector4(sx, sy, ox, oy)` mapping top-to-bottom grid row `r = idx / cols` into Unity's bottom-up UV space: `ry = rows - 1 - r; oy = ry / (float)rows;`, handling `mirrorX < 0` cleanly (`sx = -1f / cols; ox = (col + 1) / (float)cols`).

3. **Upgrade `PixelVfxSystem.cs` + `WorldView.cs` + `CombatSystem.cs`:**
   - Update `PixelVfxSystem.cs` (keep ≤ 260 lines, preserve `PixelVfxLibrary.EnsureBuilt()` + `Capacity == PoolSize` + pooled zero-alloc behavior so existing SelfTest checks pass!) so `Item` can bind a `PixelFxAsset.Clip` (`_MainTex` + `_MainTex_ST` via `MaterialPropertyBlock`) for:
     - `SlashArc`: uses `melee/heavy-cleave` on `crit` (warm gold/amber glow, scale `3.6f`, `0.28f`) and `melee/sword-slash` on normal swings (cyan/white glow, scale `3.1f`, `0.22f`), flipped via `mirror` on even combo counts, oriented cleanly to the `55°` camera!
     - `WaterSplash`: uses `water/rain-splash` (`scale * 1.4f`).
     - `HarvestSparkle`: uses `nature/healing-bloom` (`scale * 1.35f`).
     - `RotPop`: uses `nature/spore-burst` (`scale * 1.55f`).
     - `HitSpark`, `ChopBurst`, `DashBurst`: keep crisp procedural `PixelVfxLibrary` frames (fallback seamlessly if any clip missing).
   - Update `WorldView.cs` (keep ≤ 290 lines):
     - In `AddCampfireFx`: animate `fire/campfire` (`1.45×1.45m` card at `y = 0.42f`, `_MainTex_ST` at `clip.fps`) over the campfire stone base with warm flickering point light!
     - Spawn subtle looping `water/ripples` cards (`1.65×0.70m` flat on water `y = 0.03f`) on 6–10 pond water cells near the main pond & secondary ponds, animated in `Update()` using `MaterialPropertyBlock` (`_MainTex_ST`).

4. **Wider Organic Paths, Natural Ponds, Prop Proportions & Golden Dusk (`WorldBiomes.cs`, `Props.cs`, `ChunkTerrain.cs`, `DayNight.cs`):**
   - `WorldBiomes.StampPath`: expand from 1-tile stair path (`ix, iz`) to a rounded `1.35`-tile radius (`dx, dz` in `-1..1`, stamp when `dx*dx + dz*dz <= 1.55f + Cfg.Hash01(...) * 0.45f`), skipping `Water` and camp cleared furniture cells so paths curve wide and organic like Concept 1. Also soften `PondRadius` Perlin frequency (`0.13f`, `PondBaseR = 17.5f`) for smoother curved bays.
   - `Props.cs`: adjust visual presence cleanly (`Tree` `3.1f × 3.9f`, `Tent` `2.9f × 2.9f`, `Workbench` `1.95f × 1.95f`, `Campfire` `1.45f × 1.45f`, `Fence` `1.30f × 1.30f`, `Bush` `1.22f × 1.22f`, `Crop` `1.0f × 1.0f`).
   - `ChunkTerrain.BuildDecor`: slightly richer lush details (`density * 1.22f`, `Flower` `0.38m`, `GrassTuft` `0.34m`, `Reeds` `0.82m`, `Lily` `0.78m`).
   - `DayNight.cs`: warm golden dusk (`ambDusk = (0.64f, 0.42f, 0.36f)`) + expose `WeatherAmbientTint` / weather multiplier hook so `Rainy`/`Stormy` adds a cozy overcast tint (`(0.84f, 0.89f, 0.98f)` + subtle lightning flash boost).

5. **New File `Assets/Scripts/World/WeatherSystem.cs` (≤ 300 lines, `namespace Filiz`) + Save/HUD/Loc/Tests:**
   - `public enum WeatherKind : byte { Sunny = 0, Breezy = 1, Rainy = 2, Stormy = 3 }`
   - `Init(GameBootstrap game)` + `SetWeather(WeatherKind kind, bool silent = false)` + `RollDailyWeather(int seed, int day)` (Day 1 starts `Sunny`; Day 2+ rolls deterministically from seed & day with ~40% Sunny, ~25% Breezy, ~25% Rainy, ~10% Stormy).
   - **Auto-watering crops:** when weather becomes `Rainy` or `Stormy` (either on `OnNewDay` after `Grid.NewDay`, or via `SetWeather`), automatically set `Grid.watered[i] = true` on all `Terrain.Tilled` cells, refresh only cells whose `watered` state changed, and show `Toast(Loc.T("t_rain_water"))` (if `!silent` and at least 1 tilled cell was watered).
   - **Camera-anchored 2D `PixelFX` Weather Layers (`MaterialPropertyBlock` + `FilizSkySprite`):**
     - Scale overlay quad to fill `Cam.orthographicSize * 2.25f * Cam.aspect` × `Cam.orthographicSize * 2.25f`, placed `6m` ahead of camera along `Cam.transform.forward` with `Cam.transform.rotation`:
       - `Breezy`: `weather/falling-leaves` + 4–6 fluttering `critters/butterfly` cards hovering near grass/wildflowers around `Focus`.
       - `Rainy`: `weather/rain` overlay (`alpha 0.85f`) + pooled `water/rain-splash` (on grass/path around `Focus`) & `water/ripples` (on nearby water tiles).
       - `Stormy`: `weather/storm` overlay (`alpha 0.92f`) + faster `water/rain-splash` + gentle periodic lightning flash (`lightningFlash` decays rapidly, adds crisp bright highlight to `DayNight` ambient/UI tint without harsh strobing).
       - `Night` (`Clock.NightAmount > 0.25f` and not `Stormy`): `weather/fireflies` atmospheric drift layer (`alpha * NightAmount`).
   - **Save compatibility (`SaveSystem.cs` & `GameBootstrap.cs`):**
     - Add `public int weather;` to `SaveData` (`0` default for older saves). Save `(int)Weather.Current` in `SaveGame()` and restore `Weather.SetWeather((WeatherKind)Mathf.Clamp(d.weather, 0, 3), true)` in `LoadFromSave(SaveData d)`.
   - **HUD & Localization (`GameUI.cs`, `Cfg.cs`):**
     - Add TR + EN keys in `Cfg.cs`: `w_sunny` (`"Güneşli"` / `"Sunny"`), `w_breezy` (`"Esintili"` / `"Breezy"`), `w_rainy` (`"Yağmurlu"` / `"Rainy"`), `w_stormy` (`"Fırtınalı"` / `"Stormy"`), `t_rain_water` (`"Yağmur ekili toprağı suladı!"` / `"Rain watered your crops!"`).
     - In `GameUI.DrawHud()`, inside top-left `clock` panel (`clock.height = 122f`, keeping `clock.x = 26..376` and bottom-right `x >= 1280` untouched), show current weather label cleanly on row 3 (`clock.y + 84f`).
   - **Verification (`GameBootstrap.cs`):**
     - Add `SelfTest` checks verifying: (1) `PixelFxAsset` loads all 12 sheets cleanly (`FilterMode.Point`, `Clamp`, `frames > 0`), (2) `WeatherSystem` cycles `Sunny -> Breezy -> Rainy -> Stormy`, `Rainy` auto-waters a dry `Terrain.Tilled` cell, and `SaveData` preserves `weather`.
     - Add `shots/14_rain.png` at camp farm during `WeatherKind.Rainy` at `Clock.SetHour(17.6f)` (warm golden-dusk rain + campfire + auto-watered crops) and verify `02_morning.png`, `03_farm.png`, `04_dusk.png`, `06_rot.png`, `11_pond.png`, `14_rain.png`.

**Acceptance Criteria:**
- All 12 MIT `PixelFX/` clips load cleanly (`FilterMode.Point`, `Clamp`) and drive Campfire, Slash/Crit Cleave, Rain/Storm, Falling Leaves, Fireflies, Butterflies, Pond Ripples, Water Splashes, Crop Bloom, and Rot Spore-Burst.
- Organic wider curved dirt paths (`StampPath`), lush trees/crops/flowers, and golden dusk campfire contrast.
- `WeatherSystem` (`Sunny`, `Breezy`, `Rainy` auto-watering tilled crops, `Stormy`) + `SaveData.weather` backwards-compatible + zero HUD overlap.
- 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [PENDING] TASK-04C: *Brotato / Hades* Night Progression — XP Essence Orbs, 3-Card Level-Up, Summon Night & Action Audio
- Defeated Rots drop magnetic **Essence Orbs** → **3-Card Roguelite Level-Up Picker**, **Summon Night (E)** at Campfire, and synthesized dash/slash/crit/XP/rain SFX in `tools/make_audio.py`.
- New files: `Assets/Scripts/Combat/UpgradeSystem.cs`, `Assets/Scripts/UI/UpgradeCardUI.cs`.
- Defeated Rots drop magnetic glowing **Essence Orbs** (auto-pull toward player when close, musical chime!).
- Filling the Essence bar pauses combat cleanly and opens a sleek **3-Card Upgrade Picker** (1/2/3 keys or click) with synergies (e.g. Wider Cleave, Swift Dash, Chain Spark, Orbiting Wisp, Lifesteal Berry, Rapid Swing, Thorns Fence, Magnet Aura).
- Level-up buffs last through the night run; rare **Rot Spores / Relics** carry over permanently to daytime camp progression.

---

## Phase 3 — Living World & Collection Loop

### [MERGED -> TASK-04B] TASK-05: Living World — Weather System & Ambient Critters
- Implemented in `TASK-04B` (`WeatherSystem.cs`, `PixelFxAsset.cs`, rain auto-watering, falling leaves, storm lightning, butterflies & fireflies).

### [PENDING] TASK-06: Multi-Crop Farming, Rare Foraging & Collection Book (*Doğa & Rot Defteri*)
- New files: `Assets/Scripts/Core/CollectionSystem.cs`, `Assets/Scripts/UI/CollectionUI.cs`.
- Expand from 1 crop (pumpkin) to 4–5 distinct crops & rare night-infused plants + wild mushrooms + Rot relics.
- Press `C` (or HUD button) to open the **Collection Book**: every newly discovered item/creature unlocks a card and grants a small permanent passive bonus (+move speed, +luck, +crop yield, +essence magnet).

### [PENDING] TASK-07: Real Workbench Crafting (Weapons, Charms, Cooked Buffs & Auto-Sprinkler)
- New files: `Assets/Scripts/Core/CraftingSystem.cs`, `Assets/Scripts/UI/WorkbenchUI.cs`.
- Interacting (`E`) with the Workbench opens a clean recipe menu: craft daytime food buffs for the night run, unlockable weapons (Scythe, Lantern Staff, Boomerang Sickle), and **Camp Sprinkler** (waters surrounding 3×3 crops automatically each morning).

---

## Phase 4 — Polish & Juice

---

## Phase 5 — Pure Chill Life-Sim & Exploration Pivot (*Stardew Valley × Minecraft*)
*(Rot/Combat snapshot archived on branch `backup/filiz-rot-action` and tag `v-backup-rot-action`.)*

### [DONE] LIFE-01: Pure Chill Pivot, Sword-Free Farmer, Gold Economy, Shipping Crate & Workbench Crafting
- Remove Rot/Zombie/Combat/HP clutter from live gameplay; replace sword-holding farmer sprites with calm sword-free cozy farmer sprites.
- Add `EconomySystem.cs` (Gold currency, item price catalog, Shipping Crate overnight payout + instant sell), `CraftingSystem.cs` (Sprinklers, Cabin upgrade, Lantern, Planter, Bench, Crate, Seed Packs), and `ModalUI.cs`.
- Add working `ObjType.Sprinkler` (3×3 auto-water each morning) and `ObjType.Cabin` (upgrades starter Tent into a cozy Wooden Cabin).

### [PENDING] LIFE-02: Homestead Decoration, Build Expansion & 3 Living Valley NPCs
- Add `homestead.png` sprite sheet (Cabin, Farmhouse, Sprinkler, Planter, Bench, Well, Pier, Cave Entrance) and expand Build menu cleanly.
- Add `NpcSystem.cs` & `NpcDialogUI.cs` with 3 cozy NPCs (Merchant/Carpenter Kerem, Lake Fisherman Deniz, Cave Explorer Mira) with dialogue, seed/blueprint shop, and milestone requests.

### [PENDING] LIFE-03: Pond Fishing Minigame, Multi-Crop Farming (5 Crops) & Collection Book
- Add `FishingSystem.cs` & `FishingUI.cs` integrated with `PondFishSystem` ripples/fish spots, 6 weather/time fish species, and chill timing reel bar.
- Expand farming to 5 distinct crops (Pumpkin, Carrot, Strawberry, Corn, Moonflower) with custom pixel sprites and seed selection.
- Add `CollectionSystem.cs` & `CollectionUI.cs` (`C` key) tracking 22 discoveries with permanent chill passive bonuses.

### [PENDING] LIFE-04: Explorable Crystal Cave (Mine) & Hidden Valley Secrets
- Add `CaveSystem.cs`: enterable Crystal Cave in the Rocky Highland with glowing crystal chamber, mineable Copper/Iron/Gold/Amethyst/Fossil nodes, and exit ladder back to the valley.
- Add 4 discoverable hidden treasure chests / relic spots across the valley biomes.

### [PENDING] LIFE-05: Drivable Farm Tractor (3×1 Plow / Seeder / Harvester) & Final Polish
- Add `TractorSystem.cs` with custom pixel-art tractor sprite, mount/dismount (`E`), smooth driving, exhaust particles, and 3 switchable `3×1` farm attachments (`1/2/3`).
- Synthesize new chill audio SFX (coin chime, fish catch, craft hammer, discovery chime, tractor purr), verify all saves/tests/screenshots, and push to `origin`.
