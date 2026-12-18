# AGENTS.md — Filiz Engineering & Design Rules (for OpenCode / DeepSeek)

You are implementing **Filiz**, a Unity **6000.7.0f1** pixel-style **Cozy-Action Roguelite**.
Follow every rule in this document strictly. A technical director reviews your `git diff` and `shots/*.png` captures after every task.

---

## 1. Product Vision (North Star)

- **Core Identity:** *Stardew Valley* (Living World + Collection by day) ↔ *Hades / Brotato / UBERMOSH* (juicy, flow-state, zero-punishment action waves by night).
- **Chill, Music-Friendly, Zero Frustration:**
  - Never add harsh game-over penalties or lost items. Fainting wakes the player at camp at dawn keeping everything collected.
  - Keep both **Huzurlu (Peaceful)** and **Rotlu (Action)** modes working cleanly.
- **Anti-Repetition Dual Loop:**
  - **Day:** Gather, farm multiple crops, discover rare forage/weather spawns, fill the **Collection Book (Doğa & Rot Defteri)** for permanent passive bonuses, craft weapons/charms/buffs at the Workbench.
  - **Night (Rot mode):** Escalating Rot waves drop XP/Essence gems → instant **3-card roguelite level-up choices** (*Brotato / Hades* feel) + rare seeds/relics that unlock new daytime content.
- **Visual Style:**
  - **Pure 2D / 3/4 Top-Down Stardew-style Pixel Art** rendered natively at full resolution (`Cam.orthographic = true`, `pitch = 55°`, fixed `yaw = 0°`, smooth scroll zoom via `orthographicSize`; zero 3D Minecraft cubes, zero blocky cliff walls/ramps, zero 360p mud/Bayer dither).
  - **Real PNG Pixel-Art Sprite Sheets** (`Assets/Resources/Sprites/*.png`, `FilterMode.Point`, `Uncompressed`, dark `#1b1828` 1px outlines) rendered as crisp sprite cards with ground drop shadows (`shadow.png`), organic auto-tiled dirt paths (`path_auto.png`) and curved sandy-shore ponds (`water_auto.png`).
  - High-craft **pixel-art VFX** (using/importing from MIT-licensed `https://github.com/patch-gg/pixelfx`): slash arcs, hit sparks, dash bursts, harvest sparkles, weather (rain, wind, leaves, lightning).

---

## 2. Architecture & Modularity Rules (STRICT)

1. **DO NOT bloat monolith files.**
   - `Assets/Scripts/Core/GameBootstrap.cs` (~1050 lines), `Assets/Scripts/Player/PlayerController.cs` (~1040 lines), and `Assets/Scripts/UI/GameUI.cs` (~650 lines) are already over-sized.
   - **Every new system MUST be created in its own focused script** (target ≤ 350 lines per new file) inside an appropriate folder:
     - `Assets/Scripts/World/` — `SkyBackdrop.cs`, `WeatherSystem.cs`, etc.
     - `Assets/Scripts/Combat/` — `CombatSystem.cs`, `UpgradeSystem.cs`, `DamageNumbers.cs`, etc.
     - `Assets/Scripts/VFX/` — `PixelVfxSystem.cs`, `PixelVfxLibrary.cs`, etc.
     - `Assets/Scripts/Core/` — `CollectionSystem.cs`, `CraftingSystem.cs`, etc.
     - `Assets/Scripts/UI/` — `UpgradeCardUI.cs`, `CollectionUI.cs`, `WorkbenchUI.cs`, etc.
   - Only add minimal hookup calls (1–10 lines) inside `GameBootstrap.cs`, `PlayerController.cs`, or `GameUI.cs`.
2. **Namespace & Style:**
   - Use `namespace Filiz`.
   - Zero external paid dependencies; keep everything compiling cleanly in Unity `6000.7.0f1` via `tools/run_pipeline.ps1`.
   - Keep `FilterMode.Point` and `TextureWrapMode.Clamp` on all pixel textures and icons.
   - Reuse pooled objects / `MaterialPropertyBlock` (via `MatLib`) instead of allocating materials or GameObjects every frame in `Update()`.

---

## 3. UI & Localization Rules (STRICT)

1. **Zero Overlapping HUD Elements:**
   - `GameUI` lays out UI in `1920×1080` virtual coordinates (`vw`, `vh`).
   - Before finishing any UI edit, mathematically verify every HUD `Rect` against neighbors:
     - Bottom-left target info: `x = 26..580`
     - Bottom-center hotbar (5 slots): `x = 666..1254`
     - Bottom-right zone: MUST start at `x >= 1280` (max width `<= 614`) — NEVER encroach into `x < 1280`!
   - Keep `RegisterBlocker(...)` updated for any new clickable/modal panel so clicks don't pass through to the world.
2. **Full Localization (TR + EN):**
   - Never hardcode player-facing strings in UI scripts.
   - Always add keys to `Loc` in `Assets/Scripts/Core/Cfg.cs` for **both Turkish (`TR`) and English (`EN`)**.

---

## 4. Save Compatibility & Safety Rules

1. **Backwards-Compatible `SaveData`:**
   - Any new fields added to `SaveData` in `Assets/Scripts/Core/SaveSystem.cs` MUST handle missing/default/null values cleanly when loading older `save.json` files.
2. **Never break existing tests:**
   - Keep `-selftest`, `-persisttest`, and `-shots` working. Add new `Check(...)` assertions in `SelfTestRoutine()` when adding major gameplay systems.
3. **Scope Discipline:**
   - Work on **ONE task at a time** from `TASKS.md`. Do NOT randomly refactor unrelated files or invent unrequested mechanics.
   - Never delete user files or reset git history.

---

## 5. Mandatory Verification Workflow (Definition of Done)

Before reporting any task complete, you MUST run these PowerShell commands from the repo root (`c:\Users\Emin\Desktop\pixel`) and confirm **0 compile errors, 0 exceptions, and 100% test pass**:

```powershell
# 1. Build Windows executable + capture fresh screenshots in shots/
powershell -NoProfile -ExecutionPolicy Bypass -File tools\run_pipeline.ps1

# 2. Run automated gameplay self-tests
powershell -NoProfile -ExecutionPolicy Bypass -File tools\run_pipeline.ps1 -SkipBuild -SelfTest

# 3. Run save/reload persistence test (required whenever SaveSystem or world/player state changes)
powershell -NoProfile -ExecutionPolicy Bypass -File tools\run_pipeline.ps1 -SkipBuild -PersistTest
```

### Required Task Completion Report Format
When finished with a task, reply concisely with:
1. **Task ID** completed and list of created/modified files.
2. **Build & Test Results:** exact `Build sonucu`, `SELFTEST` pass/fail counts, and `PERSIST TEST` result (if run).
3. **Visual / Runtime Notes:** list of screenshots generated in `shots/` and any edge cases noticed.
