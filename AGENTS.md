# AGENTS.md — Filiz Engineering & Design Rules (for OpenCode / DeepSeek)

You are implementing **Filiz**, a Unity **6000.7.0f1** pixel-style **Cozy-Action Roguelite**.
Follow every rule in this document strictly. A technical director reviews your `git diff` and `shots/*.png` captures after every task.

---

## 1. Product Vision (North Star)

- **Core Identity:** Pure Chill Cozy Life-Sim & Exploration (*Stardew Valley × Minecraft* vibe — zero zombies, zero combat stress, zero swords).
- **Chill, Music-Friendly, Zero Frustration:**
  - Peaceful homestead building, farming (from hand tools to sprinklers and a drivable tractor), relaxing pond fishing, chill underground crystal-cave mining, valley secrets, cozy NPCs, and a Collection Book.
  - No harsh penalties, no combat/HP/Rot stress.
- **Rewarding Life-Sim Progression:**
  - **Homestead & Economy:** Sell crops, fish, ores, and forage via the Shipping Crate or Merchant for **Gold** → upgrade Tent into a Wooden Cabin / Farmhouse, build fences, lanterns, benches, planters, piers, and automatic 3×3 Sprinklers.
  - **Exploration & Secrets:** Discover 3 memorable valley NPCs (Merchant/Carpenter, Fisherman, Explorer), enter the Crystal Cave to mine ores/gems, find hidden treasure spots, and fill the **Collection Book** for permanent chill bonuses.
  - **Mid-Game Joy:** Unlock and drive the **Farm Tractor** with switchable `3×1` Plow, Seeder/Sprayer, and Harvester attachments!
- **Visual Style:**
  - **Concept-1 HD-2D 3/4 Perspective Pixel Art** (`Cam.orthographic = false`, `FOV = 34°`, `yaw = 0°`, `pitch = 41°..52°`, smooth scroll zoom `8.5..30f`; crisp PNG sprite cards with `#1b1828` dark outlines, real sunlight cast shadows, animated `FilizWater.shader` ponds with leaping fish, and MIT `patch-gg/pixelfx` weather & action effects).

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
