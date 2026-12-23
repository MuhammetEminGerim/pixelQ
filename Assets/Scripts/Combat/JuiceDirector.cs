using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public enum DecalKind : byte { Scorch = 0, RotSplat = 1, PoisonPool = 2 }

    /// <summary>Steam-grade game feel: vignette, level-up/evolution flashes, banners, smooth bar tweens & pooled ground decals.</summary>
    public class JuiceDirector : MonoBehaviour
    {
        const int MaxDecals = 48;

        class Decal
        {
            public bool active;
            public DecalKind kind;
            public float age, life, scale;
            public Transform tr;
            public MeshRenderer mr;
        }

        GameBootstrap g;
        readonly Decal[] decals = new Decal[MaxDecals];
        Material matScorch, matSplat, matPoison;
        MaterialPropertyBlock mpb;
        Texture2D vignetteTex;

        // Fullscreen flash timers (unscaled time so level-up/evolution flashes work even when draft pauses play)
        float levelFlash, evoFlash, hurtFlash;
        Color flashCol;

        // Dramatic center-top event banner (Boss Incoming, Swarm Event, Weapon Evolution!)
        string bannerTitle, bannerSub;
        Color bannerCol;
        float bannerTimer, bannerDur;

        // Smooth bar tweens (numbers & bars animate, never snap!)
        public float DisplayXp01 { get; private set; }
        public float DisplayBossHp01 { get; private set; }
        public float BossLagHp01 { get; private set; }

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            vignetteTex = BuildVignetteTex();

            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            matScorch = MakeMat(sh, BuildScorchTex(), "DecalScorchMat");
            matSplat = MakeMat(sh, BuildSplatTex(), "DecalSplatMat");
            matPoison = MakeMat(sh, BuildPoisonTex(), "DecalPoisonMat");

            PixelSprites.Ensure();
            Mesh gq = PixelSprites.UnitGroundQuad;
            for (int i = 0; i < MaxDecals; i++)
            {
                var go = new GameObject("Decal_" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = gq;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matSplat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                decals[i] = new Decal { tr = go.transform, mr = mr };
            }
        }

        static Material MakeMat(Shader sh, Texture2D t, string n)
        {
            var m = new Material(sh) { name = n };
            m.SetTexture("_MainTex", t);
            return m;
        }

        public void ResetForRun()
        {
            for (int i = 0; i < MaxDecals; i++)
            {
                decals[i].active = false;
                if (decals[i].tr != null) decals[i].tr.gameObject.SetActive(false);
            }
            DisplayXp01 = 0f;
            DisplayBossHp01 = 1f;
            BossLagHp01 = 1f;
            levelFlash = evoFlash = hurtFlash = bannerTimer = 0f;
        }

        public void TriggerLevelUpFlash()
        {
            levelFlash = 0.44f;
            flashCol = Cfg.Hex("ffe066");
        }

        public void TriggerEvolutionFlash(string weaponName)
        {
            evoFlash = 0.62f;
            flashCol = Cfg.Hex("ff5478");
            ShowBanner(Loc.T("bn_evo_title"), weaponName, Cfg.Hex("ffca3a"), 2.9f);
            if (g != null && g.Combat != null)
            {
                g.Combat.HitStop = Mathf.Max(g.Combat.HitStop, 0.06f);
                g.Combat.AddTrauma(0.68f);
            }
        }

        public void TriggerHurtFlash()
        {
            hurtFlash = 0.36f;
        }

        public void ShowBanner(string title, string sub, Color col, float dur = 2.6f)
        {
            bannerTitle = title;
            bannerSub = sub;
            bannerCol = col;
            bannerTimer = bannerDur = Mathf.Max(0.8f, dur);
        }

        public void SpawnDecal(Vector3 pos, DecalKind kind, float scale = 1.25f)
        {
            Decal slot = null;
            float oldest = -1f;
            for (int i = 0; i < MaxDecals; i++)
            {
                if (!decals[i].active) { slot = decals[i]; break; }
                if (decals[i].age > oldest) { oldest = decals[i].age; slot = decals[i]; }
            }
            if (slot == null) return;
            slot.active = true;
            slot.kind = kind;
            slot.age = 0f;
            slot.life = kind == DecalKind.Scorch ? 14f : kind == DecalKind.PoisonPool ? 5.5f : 11f;
            slot.scale = scale;
            slot.mr.sharedMaterial = kind == DecalKind.Scorch ? matScorch : kind == DecalKind.PoisonPool ? matPoison : matSplat;
            slot.tr.position = new Vector3(pos.x, 0.022f + (kind == DecalKind.Scorch ? 0.004f : 0f), pos.z);
            slot.tr.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            slot.tr.localScale = new Vector3(scale, 1f, scale);
            slot.tr.gameObject.SetActive(true);
            ApplyDecalColor(slot, 1f);
        }

        void Update()
        {
            float udt = Time.unscaledDeltaTime;
            if (levelFlash > 0f) levelFlash = Mathf.Max(0f, levelFlash - udt * 1.45f);
            if (evoFlash > 0f) evoFlash = Mathf.Max(0f, evoFlash - udt * 1.15f);
            if (hurtFlash > 0f) hurtFlash = Mathf.Max(0f, hurtFlash - udt * 1.8f);
            if (bannerTimer > 0f) bannerTimer = Mathf.Max(0f, bannerTimer - udt);

            if (g != null && g.Run != null && g.Run.Active)
            {
                float targetXp = g.Run.XpProgress01;
                if (targetXp < DisplayXp01 - 0.35f) DisplayXp01 = targetXp;
                else DisplayXp01 = Mathf.Lerp(DisplayXp01, targetXp, Mathf.Clamp01(udt * 10f));
            }
            if (g != null && g.Zombies != null && g.Zombies.HasActiveBoss)
            {
                float bHp = g.Zombies.ActiveBossHp01;
                DisplayBossHp01 = Mathf.Lerp(DisplayBossHp01, bHp, Mathf.Clamp01(udt * 12f));
                if (BossLagHp01 < DisplayBossHp01) BossLagHp01 = DisplayBossHp01;
                else BossLagHp01 = Mathf.MoveTowards(BossLagHp01, DisplayBossHp01, udt * 0.28f);
            }
            else
            {
                DisplayBossHp01 = 1f;
                BossLagHp01 = 1f;
            }

            bool playTick = g != null && g.State == GameState.Playing && (g.Run == null || !g.Run.IsPausedByUI);
            if (!playTick) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < MaxDecals; i++)
            {
                Decal d = decals[i];
                if (!d.active) continue;
                d.age += dt;
                if (d.age >= d.life) { d.active = false; d.tr.gameObject.SetActive(false); continue; }
                float fade = d.age > d.life * 0.6f ? 1f - (d.age - d.life * 0.6f) / (d.life * 0.4f) : 1f;
                ApplyDecalColor(d, fade);
            }
        }

        void ApplyDecalColor(Decal d, float fade)
        {
            float baseA = d.kind == DecalKind.Scorch ? 0.62f : d.kind == DecalKind.PoisonPool ? 0.72f : 0.54f;
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, baseA * fade));
            mpb.SetColor("_Emission", Color.black);
            d.mr.SetPropertyBlock(mpb);
        }

        public void DrawScreenOverlays(GameUI ui, float vw, float vh)
        {
            // 1. Subtle indie atmospheric vignette (deepens slightly during boss fights)
            if (vignetteTex != null && g != null && g.State == GameState.Playing)
            {
                bool boss = g.Zombies != null && g.Zombies.HasActiveBoss;
                bool lowHp = g.Player != null && g.Run != null && g.Run.Active && g.Player.Hp <= Mathf.Max(2, g.Run.MaxHp / 4);
                Color old = GUI.color;
                GUI.color = boss ? new Color(0.18f, 0.03f, 0.07f, 0.44f) : new Color(0.03f, 0.02f, 0.07f, 0.30f);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), vignetteTex, ScaleMode.StretchToFill);

                if (lowHp)
                {
                    float pulse = 0.22f + 0.16f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    GUI.color = new Color(0.92f, 0.10f, 0.16f, pulse);
                    GUI.DrawTexture(new Rect(0, 0, vw, vh), vignetteTex, ScaleMode.StretchToFill);
                }
                GUI.color = old;
            }

            // 2. Fullscreen milestone & hit flashes
            if (levelFlash > 0.01f)
                PixelUiKit.RectFill(new Rect(0, 0, vw, vh), new Color(flashCol.r, flashCol.g, flashCol.b, levelFlash * 0.42f));
            if (evoFlash > 0.01f)
                PixelUiKit.RectFill(new Rect(0, 0, vw, vh), new Color(flashCol.r, flashCol.g, flashCol.b, evoFlash * 0.48f));
            if (hurtFlash > 0.01f)
                PixelUiKit.RectFill(new Rect(0, 0, vw, vh), new Color(0.95f, 0.12f, 0.18f, hurtFlash * 0.32f));

            // 3. Dramatic Event Banner (Boss Incoming / Swarm / Weapon Evolution!) — skipped when modal open
            if (bannerTimer > 0.01f && !string.IsNullOrEmpty(bannerTitle) && g != null && g.State == GameState.Playing && (g.Run == null || !g.Run.IsPausedByUI))
            {
                float elapsed = bannerDur - bannerTimer;
                float inA = Mathf.Clamp01(elapsed / 0.22f);
                float outA = Mathf.Clamp01(bannerTimer / 0.35f);
                float alpha = Mathf.Min(inA, outA);
                float slide = (1f - inA) * -32f;
                bool bossVis = g.Zombies != null && g.Zombies.HasActiveBoss;
                float bw = 640f, bh = 86f;
                Rect br = new Rect((vw - bw) * 0.5f, (bossVis ? 172f : 112f) + slide, bw, bh);
                Color old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                PixelUiKit.BevelPanel(br, new Color(0.08f, 0.04f, 0.12f, 0.92f * alpha), new Color(bannerCol.r, bannerCol.g, bannerCol.b, alpha), 3f);
                ui.DrawLabel(new Rect(br.x, br.y + 8f, br.width, 40f), bannerTitle, 32, new Color(bannerCol.r, bannerCol.g, bannerCol.b, alpha), TextAnchor.MiddleCenter, true);
                if (!string.IsNullOrEmpty(bannerSub))
                    ui.DrawLabel(new Rect(br.x, br.y + 46f, br.width, 30f), bannerSub, 20, new Color(0.96f, 0.95f, 1f, alpha * 0.92f), TextAnchor.MiddleCenter, false);
                GUI.color = old;
            }
        }

        // ---- Crisp procedural textures
        static Texture2D BuildVignetteTex()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0.56f, 1.28f, d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        static Texture2D BuildScorchTex()
        {
            const int s = 24;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float n = Mathf.PerlinNoise(x * 0.35f + 3.1f, y * 0.35f + 1.7f) * 2.8f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) + n - 1.4f;
                    Color col = d < 3.4f ? new Color(0.16f, 0.08f, 0.06f, 0.92f)
                        : d < 6.8f ? new Color(0.11f, 0.08f, 0.09f, 0.72f)
                        : d < 9.4f ? new Color(0.14f, 0.11f, 0.11f, 0.35f)
                        : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D BuildSplatTex()
        {
            const int s = 20;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float ang = Mathf.Atan2(dy, dx);
                    float lobe = Mathf.Sin(ang * 5f) * 1.4f + Mathf.Cos(ang * 3f + 1f) * 1.1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - lobe;
                    Color col = d < 3.2f ? Cfg.Hex("341b48")
                        : d < 5.6f ? new Color(0.32f, 0.16f, 0.44f, 0.72f)
                        : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D BuildPoisonTex()
        {
            const int s = 24;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color col = d < 7.5f ? new Color(0.36f, 0.86f, 0.24f, 0.65f)
                        : d < 9.8f ? new Color(0.22f, 0.62f, 0.16f, 0.85f)
                        : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
