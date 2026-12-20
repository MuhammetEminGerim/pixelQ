using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>IMGUI tabanli arayüz: dünya düsük çözünürlüklü RT olarak çizilir, UI tam çözünürlükte üstüne binar.</summary>
    public class GameUI : MonoBehaviour
    {
        public static int ModeSel = 0;

        GameBootstrap g;
        Texture2D px, rounded;
        GUIStyle panelStyle;
        readonly Dictionary<string, GUIStyle> lblStyles = new Dictionary<string, GUIStyle>();
        readonly Dictionary<int, GUIStyle> wrapStyles = new Dictionary<int, GUIStyle>();
        readonly List<Rect> blockers = new List<Rect>();
        class ToastItem { public string text; public float time; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        float s = 1f, vw = 1920f, vh = 1080f;
        public float ScreenFlash;
        bool ready;

        static readonly Color ColPanel = new Color(0.075f, 0.07f, 0.095f, 0.84f);
        static readonly Color ColPanelLight = new Color(0.16f, 0.15f, 0.2f, 0.9f);
        static readonly Color ColText = new Color(1f, 0.96f, 0.88f, 1f);
        static readonly Color ColDim = new Color(1f, 0.96f, 0.88f, 0.72f);
        static readonly Color ColAccent = new Color(0.96f, 0.76f, 0.38f, 1f);
        static readonly Color ColGreen = new Color(0.62f, 0.9f, 0.62f, 1f);
        static readonly Color ColRed = new Color(1f, 0.52f, 0.46f, 1f);
        static readonly Color ColBlue = new Color(0.5f, 0.72f, 0.95f, 1f);
        static readonly Color ColWood = new Color(0.86f, 0.6f, 0.36f, 1f);
        static readonly Color ColStone = new Color(0.74f, 0.78f, 0.83f, 1f);
        static readonly Color ColFiber = new Color(0.62f, 0.86f, 0.42f, 1f);
        static readonly Color ColSeed = new Color(0.96f, 0.82f, 0.42f, 1f);
        static readonly Color ColCrop = new Color(0.96f, 0.56f, 0.24f, 1f);

        // ------------------------------------------------------------------ kurulum
        void Ensure()
        {
            if (ready) return;
            ready = true;
            px = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            px.SetPixel(0, 0, Color.white);
            px.Apply();
            px.hideFlags = HideFlags.HideAndDontSave;

            const int sz = 32;
            const float rad = 11f;
            rounded = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            rounded.wrapMode = TextureWrapMode.Clamp;
            rounded.filterMode = FilterMode.Bilinear;
            rounded.hideFlags = HideFlags.HideAndDontSave;
            Color[] p = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(rad - x - 0.5f, x + 0.5f - (sz - rad)));
                    float dy = Mathf.Max(0f, Mathf.Max(rad - y - 0.5f, y + 0.5f - (sz - rad)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(rad - d + 0.5f);
                    p[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            rounded.SetPixels(p);
            rounded.Apply();

            panelStyle = new GUIStyle();
            panelStyle.border = new RectOffset(13, 13, 13, 13);
            panelStyle.normal.background = rounded;
        }

        GUIStyle Style(int size, TextAnchor anchor, bool bold)
        {
            string key = size + "|" + (int)anchor + "|" + (bold ? "b" : "n");
            GUIStyle st;
            if (!lblStyles.TryGetValue(key, out st))
            {
                st = new GUIStyle(GUI.skin.label);
                st.fontSize = size;
                st.alignment = anchor;
                st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                st.wordWrap = false;
                st.richText = false;
                st.normal.textColor = Color.white;
                st.padding = new RectOffset(0, 0, 0, 0);
                st.margin = new RectOffset(0, 0, 0, 0);
                st.clipping = TextClipping.Overflow;
                lblStyles[key] = st;
            }
            return st;
        }

        GUIStyle WrapStyle(int size)
        {
            GUIStyle st;
            if (!wrapStyles.TryGetValue(size, out st))
            {
                st = new GUIStyle(GUI.skin.label);
                st.fontSize = size;
                st.alignment = TextAnchor.UpperLeft;
                st.wordWrap = true;
                st.richText = false;
                st.normal.textColor = Color.white;
                st.padding = new RectOffset(0, 0, 0, 0);
                st.margin = new RectOffset(0, 0, 0, 0);
                wrapStyles[size] = st;
            }
            return st;
        }

        // ------------------------------------------------------------------ çizim yardimcilari
        void DrawTex(Rect r, Color c)
        {
            Color o = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, px);
            GUI.color = o;
        }

        Rect ToScreen(Rect vr)
        {
            return new Rect(vr.x * s, Screen.height - (vr.y + vr.height) * s, vr.width * s, vr.height * s);
        }

        void Block(Rect vr) { blockers.Add(ToScreen(vr)); }

        void Panel(Rect r, Color c, bool block = true)
        {
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = c;
            GUI.Box(r, GUIContent.none, panelStyle);
            GUI.backgroundColor = old;
            if (block) Block(r);
        }

        void Icon(string name, Rect r)
        {
            Texture2D t = PixelIcons.Get(name);
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }

        void Outline(Rect r, Color c, float t)
        {
            DrawTex(new Rect(r.x, r.y, r.width, t), c);
            DrawTex(new Rect(r.x, r.yMax - t, r.width, t), c);
            DrawTex(new Rect(r.x, r.y, t, r.height), c);
            DrawTex(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        Vector2 VirtualMouse()
        {
            Vector3 m = Input.mousePosition;
            return new Vector2(m.x / s, (Screen.height - m.y) / s);
        }

        void Lbl(Rect r, string text, int size, Color col, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool shadow = false)
        {
            GUIStyle st = Style(size, anchor, bold);
            if (shadow)
            {
                Color o = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f * col.a);
                GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, st);
                GUI.color = o;
            }
            Color old = GUI.color;
            GUI.color = col;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        void LblWrap(Rect r, string text, int size, Color col)
        {
            Color old = GUI.color;
            GUI.color = col;
            GUI.Label(r, text, WrapStyle(size));
            GUI.color = old;
        }

        float TextW(string text, int size, bool bold = false)
        {
            return Style(size, TextAnchor.MiddleLeft, bold).CalcSize(new GUIContent(text)).x;
        }

        bool Btn(Rect r, string label, int fontSize, Color bg, Color textCol, bool selected = false, float outlineW = 0f, Color? outlineCol = null)
        {
            Vector2 m = VirtualMouse();
            bool hover = r.Contains(m);
            Color c = hover ? Color.Lerp(bg, Color.white, 0.16f) : bg;
            if (selected) c = Color.Lerp(bg, Color.white, 0.2f);
            Panel(r, c);
            if (selected) Outline(r, outlineCol ?? ColAccent, outlineW > 0f ? outlineW : 3f);
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            Lbl(r, label, fontSize, textCol, TextAnchor.MiddleCenter, true);
            return clicked;
        }

        public void DrawModalBackdrop(float w, float h, Color c)
        {
            Rect r = new Rect(0f, 0f, w, h);
            DrawTex(r, c);
            Block(r);
        }

        public void DrawBox(Rect r, Color bg, Color outlineCol, float outlineW = 2f)
        {
            Panel(r, bg);
            if (outlineW > 0f) Outline(r, outlineCol, outlineW);
        }

        public void DrawLabel(Rect r, string text, int size, Color col, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            Lbl(r, text, size, col, anchor, bold);
        }

        public void DrawLabelWrap(Rect r, string text, int size, Color col)
        {
            LblWrap(r, text, size, col);
        }

        public void DrawIcon(string name, Rect r) { Icon(name, r); }

        public bool DrawBtn(Rect r, string label, int fontSize, Color bg, Color textCol, bool selected = false)
        {
            return Btn(r, label, fontSize, bg, textCol, selected);
        }

        public float MeasureText(string text, int size, bool bold = false) { return TextW(text, size, bold); }

        public void ShowToast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            toasts.Add(new ToastItem { text = text, time = 2.8f });
            while (toasts.Count > 4) toasts.RemoveAt(0);
        }

        // ------------------------------------------------------------------ ana döngü
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (ScreenFlash > 0f) ScreenFlash = Mathf.Max(0f, ScreenFlash - dt * 1.8f);
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                toasts[i].time -= dt;
                if (toasts[i].time <= 0f) toasts.RemoveAt(i);
            }
        }

        void OnGUI()
        {
            if (g == null) g = GameBootstrap.I;
            if (g == null) return;
            Ensure();

            bool hd = g.Cam == null || g.Cam.targetTexture == null;
            if (hd)
            {
                // HD-Pixel: dünya tam çözünürlükte doğrudan ekrana çizilir, RT blit yok
                g.ViewRect = new Rect(0f, 0f, Screen.width, Screen.height);
            }
            else
            {
                // Retro: dünya RT'den piksel-hassas ölçekle (720p->2x, 1080p->3x)
                float vsc = Mathf.Min(Screen.width / (float)Cfg.RTW, Screen.height / (float)Cfg.RTH);
                float ivs = Mathf.Floor(vsc + 0.001f);
                if (ivs >= 1f && Mathf.Abs(Screen.width - Cfg.RTW * ivs) <= 2f && Mathf.Abs(Screen.height - Cfg.RTH * ivs) <= 2f) vsc = ivs;
                float dw = Cfg.RTW * vsc, dh = Cfg.RTH * vsc;
                float dox = (Screen.width - dw) * 0.5f, doy = (Screen.height - dh) * 0.5f;
                g.ViewRect = new Rect(dox, doy, dw, dh);
                if (Event.current.type == EventType.Repaint && g.RT != null)
                {
                    GUI.color = new Color(0.03f, 0.035f, 0.05f, 1f);
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), px);
                    GUI.color = Color.white;
                    GUI.DrawTexture(g.ViewRect, g.RT, ScaleMode.StretchToFill, false);
                }
            }
            if (Event.current.type == EventType.Layout) blockers.Clear();

            s = Screen.height / 1080f;
            vw = Screen.width / s;
            vh = 1080f;
            Matrix4x4 oldM = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

            // dünya üstü kaplamalar
            if (g.FadeAlpha > 0.001f) DrawTex(new Rect(0, 0, vw, vh), new Color(0.02f, 0.02f, 0.04f, g.FadeAlpha));
            float hurt = g.Player != null ? Mathf.Clamp01(g.Player.Flash) : 0f;
            float red = Mathf.Max(hurt * 0.28f, ScreenFlash * 0.45f);
            if (red > 0.001f) DrawTex(new Rect(0, 0, vw, vh), new Color(0.9f, 0.15f, 0.12f, red));
            float wflash = WeatherSystem.I != null ? WeatherSystem.I.LightningFlash : 0f;
            if (wflash > 0.001f) DrawTex(new Rect(0, 0, vw, vh), new Color(0.82f, 0.9f, 1f, wflash * 0.12f));

            switch (g.State)
            {
                case GameState.Title: DrawTitle(); break;
                case GameState.Playing:
                    DrawHud();
                    if (g.Modal != null && g.Modal.IsOpen) g.Modal.Draw(this, vw, vh);
                    break;
                case GameState.Paused: DrawHud(); DrawPause(); break;
                case GameState.Sleeping: DrawHud(); Lbl(new Rect(0, vh - 220, vw, 50), Loc.T("sleeping"), 28, new Color(1, 0.96f, 0.88f, 0.85f), TextAnchor.MiddleCenter, false, true); break;
                case GameState.Summary: DrawSummary(); break;
            }
            DrawToasts();

            if (g.Combat != null && g.Combat.Numbers != null) g.Combat.Numbers.Draw(g);

            GUI.matrix = oldM;

            g.PointerOverUI = false;
            Vector3 mp = Input.mousePosition;
            Vector2 m2 = new Vector2(mp.x, mp.y);
            for (int i = 0; i < blockers.Count; i++)
            {
                if (blockers[i].Contains(m2)) { g.PointerOverUI = true; break; }
            }
        }

        // ------------------------------------------------------------------ başlik
        void DrawTitle()
        {
            DrawTex(new Rect(0, 0, vw, vh), new Color(0.04f, 0.05f, 0.09f, 0.5f));

            Lbl(new Rect(0, 84, vw, 176), Loc.T("title"), 150, new Color(1f, 0.93f, 0.74f, 1f), TextAnchor.MiddleCenter, true, true);
            Lbl(new Rect(0, 262, vw, 50), Loc.T("subtitle"), 32, new Color(1f, 0.96f, 0.88f, 0.86f), TextAnchor.MiddleCenter, false, true);

            float cw = 360f, ch = 220f, gap = 28f;
            float x0 = (vw - (cw * 3f + gap * 2f)) * 0.5f;
            float y0 = 366f;
            string[] icons = { "cabin", "fish", "book" };
            Color[] accs = { ColGreen, ColBlue, ColAccent };
            for (int k = 0; k < 3; k++)
            {
                Rect r = new Rect(x0 + k * (cw + gap), y0, cw, ch);
                Panel(r, new Color(0.11f, 0.14f, 0.13f, 0.90f));
                Outline(r, new Color(accs[k].r, accs[k].g, accs[k].b, 0.45f), 2f);
                Icon(icons[k], new Rect(r.x + 24f, r.y + 24f, 44f, 44f));
                Lbl(new Rect(r.x + 80f, r.y + 22f, cw - 96f, 48f), Loc.T("title_card_" + (k + 1)), 30, accs[k], TextAnchor.MiddleLeft, true);
                LblWrap(new Rect(r.x + 24f, r.y + 84f, cw - 48f, 120f), Loc.T("title_card_" + (k + 1) + "_d"), 21, new Color(1f, 0.96f, 0.88f, 0.86f));
            }

            if (g.HasSave)
            {
                Rect sr = new Rect(vw * 0.5f - 230f, 646f, 460f, 86f);
                if (Btn(sr, Loc.F("continue_day", g.SaveDay), 36, new Color(0.9f, 0.68f, 0.32f, 1f), new Color(0.16f, 0.11f, 0.07f, 1f))) RequestContinue();
                Rect nr = new Rect(vw * 0.5f - 170f, 748f, 340f, 60f);
                if (Btn(nr, Loc.T("new_game"), 27, ColPanelLight, ColText)) RequestStart();
                Lbl(new Rect(0, 822, vw, 34), Loc.T("title_hint_save"), 21, new Color(1f, 0.96f, 0.88f, 0.62f), TextAnchor.MiddleCenter);
            }
            else
            {
                Rect sr = new Rect(vw * 0.5f - 210f, 666f, 420f, 88f);
                if (Btn(sr, Loc.T("start"), 38, new Color(0.9f, 0.68f, 0.32f, 1f), new Color(0.16f, 0.11f, 0.07f, 1f))) RequestStart();
                Lbl(new Rect(0, 770, vw, 36), Loc.T("title_hint"), 22, new Color(1f, 0.96f, 0.88f, 0.62f), TextAnchor.MiddleCenter);
            }

            Lbl(new Rect(0, vh - 134, vw, 34), Loc.T("ctrl_line1"), 22, new Color(1f, 0.96f, 0.88f, 0.72f), TextAnchor.MiddleCenter, false, true);
            Lbl(new Rect(0, vh - 94, vw, 34), Loc.T("ctrl_line2"), 22, new Color(1f, 0.96f, 0.88f, 0.72f), TextAnchor.MiddleCenter, false, true);

            Rect lr = new Rect(vw - 26f - 240f, 26f, 240f, 54f);
            if (Btn(lr, Loc.T("lang_btn"), 22, ColPanelLight, ColText)) ToggleLang();
        }

        void ToggleLang()
        {
            Loc.Cur = Loc.Cur == Lang.TR ? Lang.EN : Lang.TR;
            if (g != null) g.SaveSettings();
        }

        public void RequestStart()
        {
            if (g.State != GameState.Title) return;
            g.NewGame(false);
        }

        public void RequestContinue()
        {
            if (g.State != GameState.Title) return;
            g.ContinueGame();
        }

        public void RequestWake()
        {
            if (g.State != GameState.Summary) return;
            g.WakeUp();
        }

        // ------------------------------------------------------------------ HUD
        void DrawHud()
        {
            if (g.Player == null || g.Clock == null) return;
            float m = 26f;

            // sol üst: zaman + hava durumu (saf chill HUD — kalp/rot yok)
            Rect clock = new Rect(m, m, 310f, 118f);
            Panel(clock, ColPanel);
            Lbl(new Rect(clock.x + 22f, clock.y + 10f, 200f, 42f), Loc.F("day", g.Clock.day), 34, ColText, TextAnchor.MiddleLeft, true);
            int hh = Mathf.FloorToInt(g.Clock.hour);
            int mm = Mathf.FloorToInt((g.Clock.hour - hh) * 60f);
            string phase = g.Clock.IsNight ? Loc.T("phase_night") : Loc.T("phase_day");
            Lbl(new Rect(clock.x + 22f, clock.y + 52f, 260f, 28f), string.Format("{0:00}:{1:00}  ·  {2}", hh, mm, phase), 22, ColDim);
            if (g.Cave != null && g.Cave.InCave)
            {
                Lbl(new Rect(clock.x + 22f, clock.y + 82f, 260f, 28f), Loc.T("cave_tag"), 20, Cfg.Hex("c69cff"));
            }
            else
            {
                WeatherKind wk = g.Weather != null ? g.Weather.Current : WeatherKind.Sunny;
                string wkey = wk == WeatherKind.Breezy ? "w_breezy" : wk == WeatherKind.Rainy ? "w_rainy" : wk == WeatherKind.Stormy ? "w_stormy" : "w_sunny";
                Lbl(new Rect(clock.x + 22f, clock.y + 82f, 260f, 28f), Loc.T(wkey), 20, wk == WeatherKind.Stormy ? ColRed : wk == WeatherKind.Rainy ? ColBlue : ColDim);
            }
            Color sunCol = g.Clock.IsNight ? new Color(0.6f, 0.72f, 1f, 1f) : new Color(1f, 0.84f, 0.42f, 1f);
            DrawTex(new Rect(clock.xMax - 42f, clock.y + 22f, 20f, 20f), sunCol);

            // sag ust: altin + kaynaklar (pixel ikonlar)
            string[] resText = { g.Inv.gold.ToString(), g.Inv.wood.ToString(), g.Inv.stone.ToString(), g.Inv.fiber.ToString(), g.Inv.seed.ToString(), g.Inv.crop.ToString() };
            string[] resIcons = { "gold", "wood", "stone", "fiber", "seed", "crop" };
            float totalW = 26f;
            float[] cw = new float[6];
            for (int i = 0; i < 6; i++) { cw[i] = 62f + Mathf.Max(26f, resText[i].Length * 18f); totalW += cw[i]; }
            Rect rp = new Rect(vw - m - totalW, m, totalW, 68f);
            Panel(rp, ColPanel);
            float cx = rp.x + 14f;
            for (int i = 0; i < 6; i++)
            {
                Icon(resIcons[i], new Rect(cx, rp.y + 13f, 40f, 40f));
                Lbl(new Rect(cx + 44f, rp.y + 14f, cw[i] - 48f, 40f), resText[i], 27, i == 0 ? ColAccent : ColText, TextAnchor.MiddleLeft, true);
                cx += cw[i];
            }

            // sag ust altinda: pixel minimap (insa paneli acikken gizlenir)
            if (g.Minimap != null && g.Minimap.Ready && g.Player.Build == BuildKind.None) DrawMinimap();

            // alt orta: araç çubugu
            float slot = 108f, sgap = 12f;
            float hbW = 5f * slot + 4f * sgap;
            float hbx = (vw - hbW) * 0.5f, hby = vh - m - slot;
            if (g.Player.SelectedTool == (int)Tool.Seed && g.Player.Build == BuildKind.None && g.Economy != null)
            {
                int st = g.Player.SelectedSeed;
                string cName = g.Economy.ItemName(EconomySystem.CropIdOf(st));
                int sCnt = g.Economy.GetCount(EconomySystem.SeedIdOf(st));
                Rect sp = new Rect(vw * 0.5f - 210f, hby - 44f, 420f, 36f);
                if (Btn(sp, Loc.F("seed_pill", cName, sCnt), 18, ColPanelLight, ColAccent)) g.Player.CycleSeed();
            }
            if (g.Fishing != null && g.Fishing.IsFishing) g.Fishing.DrawUI(this, vw, vh);
            if (g.Tractor != null && g.Tractor.IsDriving) g.Tractor.DrawUI(this, vw, vh);
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(hbx + i * (slot + sgap), hby, slot, slot);
                bool sel = g.Player.SelectedTool == i && g.Player.Build == BuildKind.None;
                bool hover = r.Contains(VirtualMouse());
                Color bg = sel ? new Color(0.3f, 0.24f, 0.14f, 0.92f) : (hover ? ColPanelLight : ColPanel);
                Panel(r, bg);
                if (sel) Outline(r, ColAccent, 3f);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) g.Player.SelectTool(i);
                Lbl(new Rect(r.x + 10f, r.y + 4f, 30f, 26f), (i + 1).ToString(), 20, ColDim, TextAnchor.MiddleLeft, true);
                DrawTex(new Rect(r.x + slot * 0.5f - 25f, r.y + 13f, 50f, 50f), new Color(0.03f, 0.03f, 0.05f, 0.5f));
                Icon(ToolIcon(i), new Rect(r.x + slot * 0.5f - 21f, r.y + 17f, 42f, 42f));
                Lbl(new Rect(r.x, r.y + 70f, slot, 30f), Loc.T("tool_" + i), 21, sel ? ColText : ColDim, TextAnchor.MiddleCenter, sel);
            }

            // sol alt: hedef bilgisi — x = 26..580 (genislik 554; hotbar 666'da baslar -> 86px bosluk)
            Rect hi = new Rect(m, vh - m - 92f, 554f, 92f);
            Panel(hi, ColPanel);
            string t1 = HoverInfo();
            string t2;
            if (g.Player.Build != BuildKind.None) t2 = Loc.T("build_place") + "  ·  " + Loc.T("build_sub");
            else if (g.Player.HasHover && !g.Player.IsHoverInReach()) t2 = Loc.T("click_walk");
            else t2 = Loc.T("tool_" + g.Player.SelectedTool + "_desc");
            if (string.IsNullOrEmpty(t1)) t1 = Loc.T("h_grass");
            Lbl(new Rect(hi.x + 18f, hi.y + 10f, hi.width - 34f, 38f), t1, 24, new Color(1f, 0.93f, 0.74f, 1f), TextAnchor.MiddleLeft, true);
            Lbl(new Rect(hi.x + 18f, hi.y + 49f, hi.width - 34f, 30f), t2, 19, ColDim);

            // sag alt: kontrol ipuçlari — x = 1290..1894 (genislik 604; hotbar 1254'te biter -> 36px bosluk)
            Rect hint = new Rect(vw - m - 604f, vh - m - 76f, 604f, 76f);
            Panel(hint, ColPanel);
            Lbl(new Rect(hint.x + 14f, hint.y + 8f, hint.width - 28f, 28f), Loc.T("hint_br_1"), 20, new Color(1f, 0.96f, 0.88f, 0.88f), TextAnchor.MiddleCenter);
            Lbl(new Rect(hint.x + 14f, hint.y + 39f, hint.width - 28f, 28f), Loc.T("hint_br_2"), 20, new Color(1f, 0.96f, 0.88f, 0.72f), TextAnchor.MiddleCenter);

            // insa paneli
            if (g.Player.Build != BuildKind.None) DrawBuildPanel();
        }

        void DrawMinimap()
        {
            const float size = 160f;
            Rect frame = new Rect(vw - 26f - size, 108f, size, size);
            Panel(frame, ColPanel);
            Outline(frame, new Color(1f, 0.96f, 0.88f, 0.18f), 2f);
            Rect map = new Rect(frame.x + 4f, frame.y + 4f, 152f, 152f);
            g.Minimap.DrawContent(map, g);
            Rect camBtn = new Rect(frame.x, frame.yMax + 8f, size, 38f);
            if (Btn(camBtn, Loc.T("cam_btn"), 19, ColPanelLight, ColText)) g.CycleCameraZoom();
            Rect colBtn = new Rect(frame.x, camBtn.yMax + 6f, size, 38f);
            if (Btn(colBtn, Loc.T("col_btn"), 19, new Color(0.20f, 0.24f, 0.18f, 0.92f), ColAccent))
                if (g.Modal != null) g.Modal.Open(ModalKind.Collection);
        }

        string ToolIcon(int i)
        {
            switch (i)
            {
                case 0: return "hoe";
                case 1: return "seedbag";
                case 2: return "bucket";
                case 3: return "basket";
                default: return "axe";
            }
        }

        string CostStr(BuildKind k)
        {
            string s2 = "";
            int w = Cfg.WoodCost(k), st = Cfg.StoneCost(k), fb = Cfg.FiberCost(k);
            if (w > 0) s2 += w + " " + Loc.T("res_wood");
            if (st > 0) s2 += (s2.Length > 0 ? " · " : "") + st + " " + Loc.T("res_stone");
            if (fb > 0) s2 += (s2.Length > 0 ? " · " : "") + fb + " " + Loc.T("res_fiber");
            return s2;
        }

        string HoverInfo()
        {
            WorldGrid grid = g.Grid;
            PlayerController p = g.Player;
            if (p.Build != BuildKind.None)
            {
                BuildKind k = p.Build;
                string extra = p.HasHover ? (p.CanBuild(p.HoverCell, k) ? " · " + Loc.T("ok_yes") : " · " + Loc.T("ok_no")) : "";
                return Loc.T("b_" + Cfg.BuildIndex(k)) + " · " + CostStr(k) + extra;
            }
            if (!p.HasHover) return "";
            if (g.Cave != null && g.Cave.InCave) return g.Cave.CaveHoverLabel(p.HoverPoint);
            if (g.Cave != null && g.Cave.FindChestNear(p.HoverPoint, 1.35f) != null) return Loc.T("h_chest");
            if (g.Tractor != null && g.Tractor.IsNear(p.HoverPoint, 1.85f)) return Loc.T("h_tractor");
            if (g.Npcs != null)
            {
                NpcEntry nearNpc = g.Npcs.FindNear(p.HoverPoint, 1.35f);
                if (nearNpc != null) return Loc.F("npc_talk_hint", Loc.T(nearNpc.nameKey));
            }
            int ix = p.HoverCell.x, iz = p.HoverCell.y;
            if (!grid.InBounds(ix, iz)) return "";
            int i = grid.Idx(ix, iz);
            ObjType o = grid.obj[i];
            switch (o)
            {
                case ObjType.Tree: return Loc.T("h_tree");
                case ObjType.Rock: return Loc.T("h_rock");
                case ObjType.Bush: return Loc.T("h_bush");
                case ObjType.BushPicked: return Loc.T("h_bush_picked");
                case ObjType.Stump: return Loc.T("h_stump");
                case ObjType.RockSmall: return Loc.T("h_pebble");
                case ObjType.Tent: return Loc.T("h_tent");
                case ObjType.Cabin: return Loc.T("h_cabin");
                case ObjType.Farmhouse: return Loc.T("h_farmhouse");
                case ObjType.Campfire: return Loc.T("h_campfire");
                case ObjType.Workbench: return Loc.T("h_workbench");
                case ObjType.Crate: return Loc.T("h_crate");
                case ObjType.Sprinkler: return Loc.T("h_sprinkler");
                case ObjType.Lantern: return Loc.T("h_lantern");
                case ObjType.Planter: return Loc.T("h_planter");
                case ObjType.Bench: return Loc.T("h_bench");
                case ObjType.Well: return Loc.T("h_well");
                case ObjType.Pier: return Loc.T("h_pier");
                case ObjType.CaveEntrance: return Loc.T("h_cave");
                case ObjType.Fence: return Loc.T("b_0");
            }
            if (grid.crop[i] >= 1)
            {
                string cn = g.Economy != null ? g.Economy.ItemName(EconomySystem.CropIdOf(grid.cropType[i])) : Loc.T("res_crop");
                if (grid.crop[i] == 4) return Loc.F("h_crop_any_ready", cn);
                return Loc.F(grid.watered[i] ? "h_crop_any_w" : "h_crop_any_d", cn, grid.crop[i]);
            }
            if (grid.terrain[i] == Terrain.Tilled) return Loc.T(grid.watered[i] ? "h_tilled_water" : "h_tilled");
            if (grid.terrain[i] == Terrain.Water) return Loc.T(g.HasRod ? "h_water_fish" : "h_water");
            if (grid.terrain[i] == Terrain.Path) return Loc.T("h_path");
            return Loc.T("h_grass");
        }

        void DrawBuildPanel()
        {
            float w = 470f, x = vw - 26f - w, y = 114f;
            float rowH = 70f, rowGap = 8f;
            int count = Cfg.BuildMenuCount;
            float h = 72f + count * rowH + (count - 1) * rowGap + 18f;
            Panel(new Rect(x, y, w, h), new Color(0.07f, 0.065f, 0.09f, 0.92f));
            Lbl(new Rect(x + 20f, y + 12f, 240f, 42f), Loc.T("build_title"), 29, ColAccent, TextAnchor.MiddleLeft, true);
            Lbl(new Rect(x + 220f, y + 18f, w - 240f, 32f), Loc.T("build_sub"), 17, ColDim, TextAnchor.MiddleRight);

            for (int i = 0; i < count; i++)
            {
                BuildKind k = Cfg.BuildAt(i);
                Rect r = new Rect(x + 14f, y + 66f + i * (rowH + rowGap), w - 28f, rowH);
                bool sel = g.Player.Build == k;
                bool hover = r.Contains(VirtualMouse());
                bool afford = g.Inv.wood >= Cfg.WoodCost(k) && g.Inv.stone >= Cfg.StoneCost(k) && g.Inv.fiber >= Cfg.FiberCost(k);
                Color bg = sel ? new Color(0.28f, 0.22f, 0.14f, 0.95f) : (hover ? ColPanelLight : new Color(0.14f, 0.13f, 0.17f, 0.9f));
                Panel(r, bg);
                if (sel) Outline(r, ColAccent, 3f);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) g.Player.SetBuild(k);
                DrawTex(new Rect(r.x + 12f, r.y + 18f, 32f, 32f), new Color(0.04f, 0.04f, 0.06f, 0.5f));
                Lbl(new Rect(r.x + 12f, r.y + 18f, 32f, 32f), (i + 1).ToString(), 20, ColText, TextAnchor.MiddleCenter, true);
                Lbl(new Rect(r.x + 56f, r.y + 6f, r.width - 64f, 32f), Loc.T("b_" + i), 23, afford ? ColText : ColDim, TextAnchor.MiddleLeft, true);
                float cx = r.x + 56f;
                DrawCostParts(r.y + 38f, ref cx, k);
            }
        }

        void DrawCostParts(float cy, ref float cx, BuildKind k)
        {
            int w = Cfg.WoodCost(k), st = Cfg.StoneCost(k), fb = Cfg.FiberCost(k);
            if (w > 0) { string tx = w + " " + Loc.T("res_wood"); Lbl(new Rect(cx, cy, 220f, 28f), tx, 21, g.Inv.wood >= w ? ColGreen : ColRed); cx += TextW(tx, 21) + 20f; }
            if (st > 0) { string tx = st + " " + Loc.T("res_stone"); Lbl(new Rect(cx, cy, 220f, 28f), tx, 21, g.Inv.stone >= st ? ColGreen : ColRed); cx += TextW(tx, 21) + 20f; }
            if (fb > 0) { string tx = fb + " " + Loc.T("res_fiber"); Lbl(new Rect(cx, cy, 220f, 28f), tx, 21, g.Inv.fiber >= fb ? ColGreen : ColRed); cx += TextW(tx, 21) + 20f; }
        }

        // ------------------------------------------------------------------ durakla + ayarlar
        int activeSlider;

        float Slider(int id, Rect r, float value)
        {
            Vector2 m = VirtualMouse();
            Rect hit = new Rect(r.x - 18f, r.y - 20f, r.width + 36f, r.height + 40f);
            Block(hit);
            if (Input.GetMouseButtonDown(0) && hit.Contains(m)) activeSlider = id;
            if (activeSlider == id)
            {
                if (Input.GetMouseButton(0))
                {
                    value = Mathf.Clamp01((m.x - r.x) / r.width);
                }
                else
                {
                    activeSlider = 0;
                    g.SaveSettings();
                }
            }
            Panel(new Rect(r.x, r.y, r.width, r.height), new Color(0.03f, 0.03f, 0.05f, 0.9f), false);
            float fw = Mathf.Max(14f, r.width * value);
            Panel(new Rect(r.x, r.y, fw, r.height), new Color(0.9f, 0.68f, 0.32f, 1f), false);
            float kx = r.x + r.width * value;
            Panel(new Rect(kx - 13f, r.y - 9f, 26f, 38f), activeSlider == id ? new Color(1f, 0.98f, 0.92f, 1f) : new Color(0.94f, 0.9f, 0.82f, 1f), false);
            return value;
        }

        void DrawPause()
        {
            DrawTex(new Rect(0, 0, vw, vh), new Color(0.03f, 0.03f, 0.05f, 0.62f));
            float w = 640f, h = 750f, x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.085f, 0.078f, 0.105f, 0.97f));
            Lbl(new Rect(x, y + 20f, w, 54f), Loc.T("paused"), 42, ColAccent, TextAnchor.MiddleCenter, true);

            float bw = 560f, bh = 62f, gap = 12f, bx = x + (w - bw) * 0.5f, by = y + 90f;
            if (Btn(new Rect(bx, by, bw, bh), Loc.T("resume"), 28, new Color(0.3f, 0.42f, 0.3f, 0.95f), ColText)) g.ResumeGame();
            if (Btn(new Rect(bx, by + (bh + gap), bw, bh), Loc.T("save_btn"), 28, ColPanelLight, ColText)) g.SaveGameManual();
            if (Btn(new Rect(bx, by + 2f * (bh + gap), bw, bh), Loc.T("restart"), 28, ColPanelLight, ColText)) g.Restart();
            if (Btn(new Rect(bx, by + 3f * (bh + gap), bw, bh), Loc.T("to_title"), 28, ColPanelLight, ColText)) g.BackToTitle();
            if (Btn(new Rect(bx, by + 4f * (bh + gap), bw, bh), Loc.T("quit"), 28, new Color(0.38f, 0.2f, 0.2f, 0.95f), ColText))
            {
                g.SaveGame();
                Application.Quit();
            }

            // ayarlar
            float sy = by + 5f * (bh + gap) + 4f;
            DrawTex(new Rect(x + 40f, sy, w - 80f, 2f), new Color(1f, 1f, 1f, 0.08f));
            float ry = sy + 18f;
            Lbl(new Rect(x + 48f, ry, 150f, 40f), Loc.T("music_vol"), 24, ColText);
            Settings.music = Slider(1, new Rect(x + 190f, ry + 10f, 300f, 20f), Settings.music);
            Lbl(new Rect(x + 506f, ry, 90f, 40f), Mathf.RoundToInt(Settings.music * 100f) + "%", 22, ColDim, TextAnchor.MiddleRight);

            ry += 52f;
            Lbl(new Rect(x + 48f, ry, 150f, 40f), Loc.T("sfx_vol"), 24, ColText);
            Settings.sfx = Slider(2, new Rect(x + 190f, ry + 10f, 300f, 20f), Settings.sfx);
            Lbl(new Rect(x + 506f, ry, 90f, 40f), Mathf.RoundToInt(Settings.sfx * 100f) + "%", 22, ColDim, TextAnchor.MiddleRight);

            ry += 58f;
            if (Btn(new Rect(x + 40f, ry, 272f, 58f), Loc.T("lang_btn"), 24, ColPanelLight, ColText)) ToggleLang();
            if (Btn(new Rect(x + 328f, ry, 272f, 58f), Loc.T("fullscreen") + ": " + Loc.T(Settings.fullscreen ? "on" : "off"), 24, ColPanelLight, ColText)) g.ToggleFullscreen();

            ry += 68f;
            if (Btn(new Rect(x + 40f, ry, 560f, 58f), Loc.T("retro_pixel") + ": " + Loc.T(Settings.retroPixel ? "on" : "off"), 24, ColPanelLight, ColText)) g.ToggleRetroPixel();
        }

        // ------------------------------------------------------------------ gün özeti
        void DrawSummary()
        {
            DrawTex(new Rect(0, 0, vw, vh), new Color(0.02f, 0.02f, 0.04f, 1f));
            float w = 780f, h = 600f, x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Panel(new Rect(x, y, w, h), new Color(0.09f, 0.082f, 0.11f, 1f));
            Outline(new Rect(x, y, w, h), new Color(0.96f, 0.76f, 0.38f, 0.5f), 3f);
            Lbl(new Rect(x, y + 30f, w, 60f), Loc.F("summary_title", g.Clock.day), 48, ColAccent, TextAnchor.MiddleCenter, true);

            float ly = y + 130f;
            DayStats st = g.Stats;
            Lbl(new Rect(x + 80f, ly, w - 160f, 40f), "•  " + Loc.F("summary_grown", st.grown) + "     •  " + Loc.F("summary_matured", st.matured), 28, ColText);
            ly += 52f;
            if (g.LastDry > 0)
            {
                Lbl(new Rect(x + 80f, ly, w - 160f, 40f), "•  " + Loc.F("summary_dry", g.LastDry), 26, new Color(0.86f, 0.8f, 0.7f, 0.9f));
                ly += 46f;
            }
            if (g.LastHarvest > 0)
            {
                Lbl(new Rect(x + 80f, ly, w - 160f, 40f), "•  " + Loc.T("res_crop") + ": +" + g.LastHarvest, 26, ColCrop);
                ly += 46f;
            }
            if (g.Economy != null && g.Economy.LastShippedGold > 0)
            {
                Lbl(new Rect(x + 80f, ly, w - 160f, 40f), "•  " + Loc.F("summary_shipped", g.Economy.LastShippedGold), 26, ColAccent, TextAnchor.MiddleLeft, true);
                ly += 46f;
            }
            if (g.LastSprinkled > 0)
            {
                Lbl(new Rect(x + 80f, ly, w - 160f, 40f), "•  " + Loc.F("summary_sprinkled", g.LastSprinkled), 25, ColBlue);
                ly += 46f;
            }
            if (st.grown + st.matured > 0)
                LblWrap(new Rect(x + 80f, ly + 6f, w - 160f, 70f), Loc.T("summary_rest"), 24, ColDim);

            Rect br = new Rect(x + (w - 360f) * 0.5f, y + h - 116f, 360f, 80f);
            if (Btn(br, Loc.T("wake"), 34, new Color(0.9f, 0.68f, 0.32f, 1f), new Color(0.16f, 0.11f, 0.07f, 1f))) RequestWake();
        }

        // ------------------------------------------------------------------ toast'lar
        void DrawToasts()
        {
            float y = 24f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                ToastItem t = toasts[i];
                float a = Mathf.Clamp01(t.time / 0.45f);
                float tw = TextW(t.text, 25, true);
                float w = tw + 56f;
                Rect r = new Rect((vw - w) * 0.5f, y, w, 48f);
                Panel(r, new Color(0.07f, 0.065f, 0.09f, 0.86f * a), false);
                Lbl(r, t.text, 25, new Color(1f, 0.95f, 0.84f, a), TextAnchor.MiddleCenter, true);
                y += 54f;
            }
        }
    }
}
