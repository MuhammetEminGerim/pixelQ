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
**Goal:** Expand the world to a massive, explorable **`256×256` chunk-streamed valley** (~36× larger than original, locked 60 FPS) with **true multi-level terrain elevation** (recessed lake basins, rolling ridges, high Ancient Stone Circle summit plateau, walkable sloped ramps, pixel-textured cliff walls), **camera-blocking tree occlusion fade**, and a fast **delta-only SaveSystem**.

**Exact Requirements:**
1. **Elevation & Slopes in `WorldGrid.cs` & `WorldBiomes.cs` (`Cfg.N = 256`, `Cfg.Border = 6`, `Cfg.ElevStep = 0.65f`):**
   - Add `public byte[] height = new byte[N * N];` (`0..4`; **`h = 1` maps to `y = 0.0f`** so center camp stays at `y = 0f`! `h = 0` = `-0.55f` sunken lake bed with water surface at `-0.22f`; `h = 2` = `+0.65f`; `h = 3` = `+1.30f`; `h = 4` = `+1.95f`).
   - Add `public byte[] rampDir = new byte[N * N];` (`0 = flat`, `1 = +X`, `2 = -X`, `3 = +Z`, `4 = -Z` ascending direction connecting `h` to `h + 1`).
   - Add `public float HeightAt(float wx, float wz)` and `public float CellTopY(int ix, int iz)`:
     - On flat cells returns `(height[i] - 1) * Cfg.ElevStep`.
     - On ramp cells smoothly interpolates `0..1` along `rampDir` between `h` and `h + 1` so players, Rots, and shadows climb smoothly up/down slopes!
   - Add cliff collision rule in `WorldGrid.CanStep(int x0, int z0, int x1, int z1)` / `CanMove(Vector3 from, Vector3 to, float r)`:
     - Allow movement only if both endpoints are walkable (non-solid, non-Water) AND the height difference across the step is walkable (`<= 0.48f` — i.e., same elevation OR connected by a ramp!). Sheer cliff edges (`|dh| >= 1` without a ramp) cleanly block walking, dashing, and A* pathfinding!
   - Upgrade `WorldBiomes.cs` (≤ 330 lines) for **`256×256`** multi-tier geography:
     - **Center Camp Meadow** (`h=1`, `y=0`, clear around `CampCell = (128,128)`): cozy flat camp clearing with 4 winding dirt paths leading out.
     - **SE Sunken Crystal Lake & Secondary Ponds** (`h=0`, recessed basin with `y = -0.22f` animated shimmering water, visible pixel shoreline banks, sandy cove, lilies & reeds).
     - **NE High Rocky Plateau & Ancient Stone Circle Summit** (`h=2 → h=3`, `y = +1.30f`) connected by wide walkable **sloped dirt/stone ramps** (`rampDir != 0`, width 3–4 tiles) so you literally walk UP the hillside to the 6 glowing-rune monoliths overlooking the valley!
     - **NW Rolling Pine & Mushroom Highlands** (`h=1..2`, stepped ridges with ramps, dense pine clusters, mushrooms).
     - **SW Sunlit Wildflower Valley & Scenic Overlook Hill** (`h=1..2`, wide open kiting basin + gentle climbable overlook hill).
     - Additional outer groves, small ponds, and rocky outcrops across the `256×256` expanse so exploring far from camp feels rewarding.
2. **New Module `Assets/Scripts/World/ChunkWorldView.cs` (≤ 340 lines) + `WorldView.cs` integration:**
   - Split the `256×256` world into **`16×16` chunks** (`16×16 = 256` chunks total).
   - Stream active chunks within Chebyshev radius `3` (`7×7 = 49` active chunks = `112×112` visible tiles around player; deactivate beyond radius `4`). Build up to 2–3 new chunks per frame while walking; provide `EnsureImmediateAround(Vector3 pos)` for Start/Teleport/Autoshot/SelfTest so views are instantly ready!
   - Each chunk generates:
     - **Elevated Ground + Sloped Ramp Quads + Vertical Cliff-Wall Skirts** (`MatLib.OpaqueGrass` / `MatLib.OpaqueSoil` / `MatLib.OpaqueStone`) with world-proportional UVs so cliff walls show crisp 16×16 pixel stone/earth blocks and ZERO gaps!
     - **Recessed Water Surface** (`y = -0.22f`) + lilies + animated shimmer quads (when chunk contains water).
     - **Height-Placed Decor & Props/Objects** — every tree, rock, bush, crop, fence, structure, campfire, monolith, flower, and Rot sits cleanly at `Grid.HeightAt(x, z)`!
   - Update `WorldView.RefreshCell(ix, iz)` to refresh only that cell's object/crop/soil at `Grid.HeightAt(...)` (and rebuild only that single chunk's mesh if terrain changed!).
3. **3D Elevation-Aware Raycasting, Movement & Combat (`GameBootstrap.cs`, `PlayerController.cs`, `ZombieSystem.cs`, `CombatSystem.cs`, `PixelVfxSystem.cs`):**
   - Update `GameBootstrap.ScreenToGround(Vector2, out Vector3)` to raymarch along `Ray r` against `Grid.HeightAt(p.x, p.z)` (with binary refinement) so clicking on hills, ramps, valleys, and trees at ANY elevation is 100% accurate!
   - Update `PlayerController` (`Pos.y = Grid.HeightAt(Pos.x, Pos.z)` smoothly damped/snapped, `TryMove` enforces `CanMove` cliff-blocking, `PlanPathTo` checks `CanStep` so A* routes up ramps instead of trying to climb cliffs!), `ZombieSystem` (Rots follow `HeightAt` and obey cliff rules), and `GameBootstrap` camera `lookTarget` uses `Player.Pos.y` smoothly!
   - Update `SkyBackdrop` silhouette ring (`86..112m`, `farClipPlane = 200f`) and `DayNight` fog so distant mountains frame the horizon cleanly even from `h=3` summits.
4. **New Module `Assets/Scripts/World/TreeOcclusionFade.cs` (≤ 150 lines):**
   - Every frame, check nearby active `Tree` renderers between `Cam.transform.position` and `Player.Pos + Vector3.up * 0.9f`.
   - When a tree canopy blocks the camera-to-player sightline (`distToSegment < 1.45f` and tree is in front of player), smoothly switch its canopy renderer(s) to a cached translucent `MatLib.FoliageFade` material (`alpha ~0.26f`, using a lightweight transparent shader or `FilizGhost`-style vertex-color alpha shader with `PixelTextures.Foliage`) so the player is **NEVER hidden behind foreground trees**! Restore `MatLib.OpaqueFoliage` immediately when clear. Zero per-frame allocations!
5. **Fast Delta-Only SaveSystem (`SaveSystem.cs`, `GameBootstrap.cs`):**
   - Upgrade `SaveData` to `Version = 2` storing `gridSize = Cfg.N` and a compact `CellDelta[] deltas` list containing ONLY cells modified from the deterministic `WorldGrid.Generate(seed)` baseline!
   - On load: regenerate base `WorldGrid.Generate(d.seed)`, then apply `d.deltas`. Keep backwards-compatible migration for v1 (`44×44` or `96×96`) saves cleanly centered into `256×256`!
   - Keeps `save.json` tiny (a few KB) and instant (< 2ms) even on a `256×256` world.
6. **Elevation-Shaded Minimap (`MinimapUI.cs`):**
   - Downsample `256×256` cleanly into a `128×128` cached `FilterMode.Point` texture with subtle elevation brightness shading (darker basins, bright plateaus, crisp ramp/path/water visibility) + live player, campfire, and Rot dots.
7. **Self-Tests & Visual Showcase (`GameBootstrap.cs`):**
   - Add `SelfTest` checks verifying: `Cfg.N == 256`, multiple elevation tiers exist (`h=0,1,2,3`), ramps exist & `CanStep` climbs ramps while blocking sheer cliffs, `HeightAt` returns recessed pond `< 0` and summit `> 1.0`, `ChunkWorldView` streams active chunks (`active <= 64`, not all 256!), `TreeOcclusionFade` initializes cleanly, `SaveSystem` v2 delta save/load roundtrips cleanly + `-PersistTest` PASS!
   - Update showcase screenshots (`shots/02_morning.png`, `11_pond.png`, `12_stone_circle.png`, `13_wildflower.png`) — and make sure `12_stone_circle.png` clearly shows the elevated stone-circle summit, cliff walls, and walkable ramp leading up!

**Acceptance Criteria:**
- Playable world is `256×256` streamed in `16×16` chunks at smooth 60 FPS (only nearby chunks active).
- Visible multi-level elevation: sunken shimmering lake basin (`y < 0`), flat camp meadow (`y = 0`), mid ridges (`+0.65m`), high Ancient Stone Circle summit (`+1.30m`), crisp pixel cliff walls, and smoothly walkable sloped ramps.
- Foreground trees blocking the player fade semi-transparent cleanly.
- Delta `save.json` is fast and small; 0 compile errors, 0 exceptions, 100% `-SelfTest` PASS, `-PersistTest` PASS.

### [PENDING] TASK-03E: Real `patch-gg/pixelfx` MIT Asset Importer + Living Weather System (Rain, Wind, Leaves, Lightning)
- Import real MIT-licensed pixel-art animations from `https://github.com/patch-gg/pixelfx` as crisp PNG sprite sheets into `Assets/Resources/PixelFX/` (weather: rain streaks/splashes, wind lines, drifting leaves, lightning; combat: slashes, impacts, magic orbs, embers).
- Build `WeatherSystem.cs` (Sunny, Breezy, Rainy — auto-waters crops!, Misty/Stormy twilight) using real `pixelfx` sheets.

### [PENDING] TASK-04: Night Progression — XP Essence Orbs, 3-Card Roguelite Level-Up, Summon Night & Action Audio (*Brotato / Hades*)
- New files: `Assets/Scripts/Combat/UpgradeSystem.cs`, `Assets/Scripts/UI/UpgradeCardUI.cs`.
- Defeated Rots drop magnetic glowing **Essence Orbs** (auto-pull toward player when close, musical chime!).
- Filling the Essence bar pauses combat cleanly and opens a sleek **3-Card Upgrade Picker** (1/2/3 keys or click) with synergies (e.g. Wider Cleave, Swift Dash, Chain Spark, Orbiting Wisp, Lifesteal Berry, Rapid Swing, Thorns Fence, Magnet Aura).
- Level-up buffs last through the night run; rare **Rot Spores / Relics** carry over permanently to daytime camp progression.

---

## Phase 3 — Living World & Collection Loop

### [PENDING] TASK-05: Living World — Weather System (Rain, Wind Leaves, Mist, Cloud Shadows) & Wildlife
- New file: `Assets/Scripts/World/WeatherSystem.cs`.
- Daily weather rolls (Sunny, Breezy, Rainy — rain auto-waters crops!, Misty twilight) with `pixelfx`-style rain streaks/splashes, drifting leaves, and moving ground cloud shadows.
- Ambient critters (butterflies by day, fireflies/owls at night) that react to the player.

### [PENDING] TASK-06: Multi-Crop Farming, Rare Foraging & Collection Book (*Doğa & Rot Defteri*)
- New files: `Assets/Scripts/Core/CollectionSystem.cs`, `Assets/Scripts/UI/CollectionUI.cs`.
- Expand from 1 crop (pumpkin) to 4–5 distinct crops & rare night-infused plants + wild mushrooms + Rot relics.
- Press `C` (or HUD button) to open the **Collection Book**: every newly discovered item/creature unlocks a card and grants a small permanent passive bonus (+move speed, +luck, +crop yield, +essence magnet).

### [PENDING] TASK-07: Real Workbench Crafting (Weapons, Charms, Cooked Buffs & Auto-Sprinkler)
- New files: `Assets/Scripts/Core/CraftingSystem.cs`, `Assets/Scripts/UI/WorkbenchUI.cs`.
- Interacting (`E`) with the Workbench opens a clean recipe menu: craft daytime food buffs for the night run, unlockable weapons (Scythe, Lantern Staff, Boomerang Sickle), and **Camp Sprinkler** (waters surrounding 3×3 crops automatically each morning).

---

## Phase 4 — Polish & Juice

### [PENDING] TASK-08: Enemy Variety, Mini-Boss Moon Event & UI Visual Overhaul
- Add 3 distinct Rot archetypes (Shambler, Leaper, Spore-Spitter) + periodic Blood/Amber Moon night challenge with big rare loot.
- Polish HUD typography, icons, animations, and music transitions.
