using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public struct AchievementDef
    {
        public int id;
        public string titleKey;
        public string descKey;
        public string iconKey;
        public int goldReward;
    }

    /// <summary>Steam-style Achievements persisted in MetaSaveData with bonus Meta Gold & live slide-in popup toasts.</summary>
    public class AchievementSystem
    {
        public const int Count = 10;

        public static readonly AchievementDef[] All =
        {
            new AchievementDef { id = 0, titleKey = "ach_0_t", descKey = "ach_0_d", iconKey = "w_sunblade", goldReward = 25 },
            new AchievementDef { id = 1, titleKey = "ach_1_t", descKey = "ach_1_d", iconKey = "ic_skull", goldReward = 40 },
            new AchievementDef { id = 2, titleKey = "ach_2_t", descKey = "ach_2_d", iconKey = "s_move", goldReward = 45 },
            new AchievementDef { id = 3, titleKey = "ach_3_t", descKey = "ach_3_d", iconKey = "ic_crown", goldReward = 60 },
            new AchievementDef { id = 4, titleKey = "ach_4_t", descKey = "ach_4_d", iconKey = "w_fireball", goldReward = 75 },
            new AchievementDef { id = 5, titleKey = "ach_5_t", descKey = "ach_5_d", iconKey = "w_lightning", goldReward = 50 },
            new AchievementDef { id = 6, titleKey = "ach_6_t", descKey = "ach_6_d", iconKey = "ic_chest", goldReward = 50 },
            new AchievementDef { id = 7, titleKey = "ach_7_t", descKey = "ach_7_d", iconKey = "w_shockwave", goldReward = 60 },
            new AchievementDef { id = 8, titleKey = "ach_8_t", descKey = "ach_8_d", iconKey = "ic_coin", goldReward = 120 },
            new AchievementDef { id = 9, titleKey = "ach_9_t", descKey = "ach_9_d", iconKey = "hero_1", goldReward = 40 }
        };

        class Popup { public int id; public float timer; }

        GameBootstrap g;
        readonly Queue<int> queue = new Queue<int>(8);
        Popup current;

        public void Init(GameBootstrap game) { g = game; }

        public bool IsUnlocked(int id)
        {
            if (g == null || g.Meta == null || g.Meta.Data == null || id < 0 || id >= Count) return false;
            return (g.Meta.Data.unlockedAch & (1 << id)) != 0;
        }

        public int UnlockedCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Count; i++) if (IsUnlocked(i)) c++;
                return c;
            }
        }

        public bool Unlock(int id)
        {
            if (g == null || g.Meta == null || g.Meta.Data == null || id < 0 || id >= Count) return false;
            if (IsUnlocked(id)) return false;
            g.Meta.Data.unlockedAch |= (1 << id);
            g.Meta.Data.bankGold += All[id].goldReward;
            if (g.CanSave) g.Meta.Save();
            queue.Enqueue(id);
            g.Sfx("achievement", 0.92f);
            return true;
        }

        public void OnKill(RunProgression run, bool boss)
        {
            if (run.Kills >= 1) Unlock(0);
            if (run.Kills >= 50) Unlock(1);
            if (run.Combo >= 25) Unlock(2);
            if (boss) Unlock(4);
        }

        public void OnEvolution(RunProgression run)
        {
            if (run.EvolutionsCount >= 1) Unlock(3);
        }

        public void TickLive(RunProgression run)
        {
            if (run.Level >= 10) Unlock(7);
            if (run.Hero != HeroId.SunRanger) Unlock(9);
            if (g != null && g.Shrines != null)
            {
                if (g.Shrines.ShrinesCompleted >= 2) Unlock(5);
                if (g.Shrines.ChestsOpened >= 3) Unlock(6);
            }
        }

        public void OnRunEnd(RunProgression run, bool victory)
        {
            if (victory) Unlock(8);
        }

        public void UpdatePopup(float unscaledDt)
        {
            if (current != null)
            {
                current.timer -= unscaledDt;
                if (current.timer <= 0f) current = null;
            }
            if (current == null && queue.Count > 0)
                current = new Popup { id = queue.Dequeue(), timer = 3.4f };
        }

        public void DrawPopup(GameUI ui, float vw)
        {
            if (current == null || current.id < 0 || current.id >= Count) return;
            AchievementDef d = All[current.id];
            float elapsed = 3.4f - current.timer;
            float slideIn = Mathf.Clamp01(elapsed / 0.25f);
            float fadeOut = Mathf.Clamp01(current.timer / 0.35f);
            float a = Mathf.Min(slideIn, fadeOut);
            // Classic Steam-style bottom-right slide-in achievement toast (zero overlap with top HUD/Boss bar!)
            float bw = 468f, bh = 82f;
            float x = Mathf.Lerp(vw + 20f, vw - bw - 26f, 1f - (1f - slideIn) * (1f - slideIn));
            float y = 1080f - bh - 76f;
            Rect r = new Rect(x, y, bw, bh);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            PixelUiKit.BevelPanel(r, new Color(0.11f, 0.08f, 0.17f, 0.96f * a), new Color(1f, 0.84f, 0.36f, a), 3f, false);
            PixelUiKit.DrawIcon(d.iconKey, new Rect(r.x + 14f, r.y + 15f, 52f, 52f), new Color(1f, 1f, 1f, a));
            ui.DrawLabel(new Rect(r.x + 76f, r.y + 10f, r.width - 154f, 24f), Loc.T("ach_unlocked"), 16, new Color(1f, 0.86f, 0.42f, a), TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(r.x + 76f, r.y + 36f, r.width - 154f, 34f), Loc.T(d.titleKey), 23, new Color(1f, 1f, 1f, a), TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(r.xMax - 86f, r.y + 20f, 72f, 40f), "+" + d.goldReward + "g", 22, new Color(1f, 0.88f, 0.46f, a), TextAnchor.MiddleRight, true);
            GUI.color = old;
        }
    }
}
