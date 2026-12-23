using System;
using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    [Serializable]
    public class ClipMeta
    {
        public string id;
        public float fps;
        public bool loop;
        public int frames;
        public int columns;
        public int rows;
        public int frameW;
        public int frameH;
        public int pivotX;
        public int pivotY;
    }

    /// <summary>TASK-04B: lazy loader + top-origin sprite-sheet UV slicer for MIT patch-gg/pixelfx clips.</summary>
    public static class PixelFxAsset
    {
        public static readonly string[] AllIds =
        {
            "fire/campfire", "melee/sword-slash", "melee/heavy-cleave", "nature/spore-burst",
            "nature/healing-bloom", "water/ripples", "water/rain-splash", "critters/butterfly",
            "weather/rain", "weather/falling-leaves", "weather/fireflies", "weather/storm"
        };

        public class Clip
        {
            public string id;
            public Texture2D tex;
            public int cols, rows, frames;
            public float fps;
            public bool loop;
            public int frameW, frameH;
        }

        static readonly Dictionary<string, Clip> cache = new Dictionary<string, Clip>(24);

        static readonly Dictionary<string, string> sheetAliases = new Dictionary<string, string>
        {
            { "melee/sword-slash", "fx_slash" },
            { "melee/heavy-cleave", "fx_spin" },
            { "melee/spin-slash", "fx_spin" },
            { "lightning/zap-hit", "fx_zap" },
            { "lightning/lightning-strike", "fx_thunder" },
            { "arcane/mana-burst", "fx_nova" },
            { "fire/meteor", "fx_meteor" },
            { "holy/smite", "fx_smite" },
            { "nature/spore-burst", "fx_spore" }
        };

        public static Clip Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Clip c;
            if (cache.TryGetValue(id, out c)) return c;
            // First check our curated 4x2 patch-gg/pixelfx sheets in Resources/Vfx/
            string alias;
            if (sheetAliases.TryGetValue(id, out alias) || id.StartsWith("fx_"))
            {
                string resName = alias ?? id;
                Texture2D vtex = Resources.Load<Texture2D>("Vfx/" + resName);
                if (vtex != null)
                {
                    vtex.filterMode = FilterMode.Point;
                    vtex.wrapMode = TextureWrapMode.Clamp;
                    vtex.anisoLevel = 0;
                    int fCount = (resName == "fx_slash" || resName == "fx_spin") ? 6 : 8;
                    c = new Clip
                    {
                        id = id, tex = vtex, cols = 4, rows = 2, frames = fCount, fps = 18f, loop = false,
                        frameW = vtex.width / 4, frameH = vtex.height / 2
                    };
                    cache[id] = c;
                    return c;
                }
            }
            Texture2D tex = Resources.Load<Texture2D>("PixelFX/" + id);
            TextAsset json = Resources.Load<TextAsset>("PixelFX/" + id);
            if (tex == null || json == null) { cache[id] = null; return null; }
            ClipMeta m = JsonUtility.FromJson<ClipMeta>(json.text);
            if (m == null || m.frames <= 0 || m.columns <= 0 || m.rows <= 0) { cache[id] = null; return null; }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 0;
            c = new Clip
            {
                id = string.IsNullOrEmpty(m.id) ? id : m.id,
                tex = tex,
                cols = m.columns,
                rows = m.rows,
                frames = m.frames,
                fps = m.fps > 0.01f ? m.fps : 10f,
                loop = m.loop,
                frameW = m.frameW,
                frameH = m.frameH
            };
            cache[id] = c;
            return c;
        }

        /// <summary>Top-origin grid row -> Unity bottom-up UV rect (sx, sy, ox, oy).</summary>
        public static Vector4 FrameST(Clip clip, int frameIdx, float mirrorX = 1f)
        {
            if (clip == null || clip.frames <= 0) return new Vector4(1f, 1f, 0f, 0f);
            int idx = frameIdx % clip.frames;
            if (idx < 0) idx += clip.frames;
            int col = idx % clip.cols;
            int r = idx / clip.cols;
            int ry = clip.rows - 1 - r;
            float sx = (mirrorX < 0f ? -1f : 1f) / clip.cols;
            float sy = 1f / clip.rows;
            float ox = (mirrorX < 0f ? col + 1 : col) / (float)clip.cols;
            float oy = ry / (float)clip.rows;
            return new Vector4(sx, sy, ox, oy);
        }

        public static int PlaybackFrame(Clip clip, float time)
        {
            if (clip == null || clip.frames <= 0) return 0;
            int f = (int)(time * clip.fps);
            if (clip.loop)
            {
                f %= clip.frames;
                if (f < 0) f += clip.frames;
            }
            return Mathf.Clamp(f, 0, clip.frames - 1);
        }
    }
}
