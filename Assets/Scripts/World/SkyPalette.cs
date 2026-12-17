using UnityEngine;

namespace Filiz
{
    /// <summary>Gökyüzü renk anahtarlari: günün saatine göre gradyan, bulut, siluet ve sis (ufuk) renkleri.</summary>
    public static class SkyPalette
    {
        public struct Pal { public Color hor, mid, zen; }

        static Color H(string s) { return Cfg.Hex(s); }

        public static Pal PalAt(float hour, bool rot)
        {
            float h = Mathf.Repeat(hour, 24f);
            Pal night = rot ? new Pal { hor = H("251b40"), mid = H("161130"), zen = H("0b081e") }
                            : new Pal { hor = H("1b2350"), mid = H("11183c"), zen = H("080c22") };
            Pal dawn = new Pal { hor = H("ffb27a"), mid = H("d98a9a"), zen = H("8f86c8") };
            Pal day = new Pal { hor = H("c8ecf4"), mid = H("86c9f0"), zen = H("3f8fdc") };
            Pal dusk = new Pal { hor = H("ffb35c"), mid = H("c9648f"), zen = H("39408c") };
            float[] kh = { 0f, 4.8f, 6.5f, 7.6f, 16.4f, 18.8f, 20.3f, 24f };
            Pal[] kp = { night, night, dawn, day, day, dusk, night, night };
            for (int i = 0; i < kh.Length - 1; i++)
            {
                if (h >= kh[i] && h <= kh[i + 1])
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(kh[i], kh[i + 1], h));
                    return new Pal
                    {
                        hor = Color.Lerp(kp[i].hor, kp[i + 1].hor, t),
                        mid = Color.Lerp(kp[i].mid, kp[i + 1].mid, t),
                        zen = Color.Lerp(kp[i].zen, kp[i + 1].zen, t)
                    };
                }
            }
            return night;
        }

        /// <summary>Ufuk rengi (mesafe sisi bu renge senkronlanir).</summary>
        public static Color HorizonAt(float hour, bool rot) { return PalAt(hour, rot).hor; }

        public static Color Gradient(Pal p, float v)
        {
            v = Mathf.Clamp01(v);
            if (v < 0.22f) return p.hor;
            if (v < 0.52f) return Color.Lerp(p.hor, p.mid, Mathf.SmoothStep(0f, 1f, (v - 0.22f) / 0.30f));
            return Color.Lerp(p.mid, p.zen, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - 0.52f) / 0.30f)));
        }

        static readonly float[] DayKeys = { 0f, 4.8f, 6.5f, 7.6f, 12f, 16.4f, 18.8f, 20.3f, 24f };

        static Color Keyed(float hour, float[] kh, Color[] kc)
        {
            float h = Mathf.Repeat(hour, 24f);
            if (h <= kh[0]) return kc[0];
            for (int i = 0; i < kh.Length - 1; i++)
                if (h <= kh[i + 1]) return Color.Lerp(kc[i], kc[i + 1], (h - kh[i]) / (kh[i + 1] - kh[i]));
            return kc[kc.Length - 1];
        }

        public static Color CloudTint(float h, bool rot)
        {
            Color nt = rot ? new Color(0.36f, 0.27f, 0.48f, 0.55f) : new Color(0.24f, 0.28f, 0.48f, 0.55f);
            Color[] kc = {
                nt, nt, new Color(1f, 0.80f, 0.70f, 0.92f), new Color(1f, 1f, 1f, 0.95f), new Color(1f, 1f, 1f, 0.95f),
                new Color(1f, 0.96f, 0.88f, 0.95f), new Color(1f, 0.68f, 0.56f, 0.92f), nt, nt
            };
            return Keyed(h, DayKeys, kc);
        }

        public static Color SilBase(float h, bool rot)
        {
            Color nt = rot ? new Color(0.09f, 0.06f, 0.19f) : new Color(0.05f, 0.07f, 0.17f);
            Color[] kc = {
                nt, nt, new Color(0.32f, 0.2f, 0.34f), new Color(0.15f, 0.33f, 0.33f), new Color(0.15f, 0.33f, 0.33f),
                new Color(0.16f, 0.32f, 0.32f), new Color(0.24f, 0.14f, 0.32f), nt, nt
            };
            return Keyed(h, DayKeys, kc);
        }
    }
}
