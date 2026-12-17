using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>TASK-02: havada süzülen piksel hasar sayilari (GameUI.OnGUI içinde çizilir).</summary>
    public class DamageNumbers : MonoBehaviour
    {
        class Item
        {
            public Vector3 pos;
            public string text;
            public Color col;
            public float life, maxLife, scale;
            public Vector2 vel;
        }

        readonly List<Item> items = new List<Item>(32);
        readonly List<Item> pool = new List<Item>(32);
        GUIStyle st;

        public int Count { get { return items.Count; } }

        public void Spawn(Vector3 worldPos, string text, Color color)
        {
            Item it = pool.Count > 0 ? PopPool() : new Item();
            it.pos = worldPos + Vector3.up * 0.85f + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f);
            it.text = text;
            it.col = color;
            it.maxLife = it.life = 0.72f;
            it.scale = 0f;
            it.vel = new Vector2(Random.Range(-0.3f, 0.3f), 1.6f);
            items.Add(it);
        }

        Item PopPool()
        {
            Item it = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);
            return it;
        }

        public void Tick(float dt)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item it = items[i];
                it.life -= dt;
                if (it.life <= 0f)
                {
                    items.RemoveAt(i);
                    pool.Add(it);
                    continue;
                }
                it.vel.y -= 2.2f * dt;
                it.pos += new Vector3(it.vel.x * dt, it.vel.y * dt, 0f);
                it.scale = Mathf.MoveTowards(it.scale, 1f, dt * 6f);
            }
        }

        public void Draw(GameBootstrap g)
        {
            if (items.Count == 0 || g == null || g.Cam == null) return;
            if (st == null)
            {
                st = new GUIStyle(GUI.skin.label);
                st.fontSize = 26;
                st.alignment = TextAnchor.MiddleCenter;
                st.fontStyle = FontStyle.Bold;
                st.wordWrap = false;
                st.richText = false;
                st.normal.textColor = Color.white;
                st.padding = new RectOffset(0, 0, 0, 0);
                st.margin = new RectOffset(0, 0, 0, 0);
                st.clipping = TextClipping.Overflow;
            }
            float s = Screen.height / 1080f;
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                Vector3 vp = g.Cam.WorldToViewportPoint(it.pos);
                if (vp.z < 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) continue;
                float sx = (g.ViewRect.x + vp.x * g.ViewRect.width) / s;
                float sy = (Screen.height - (g.ViewRect.y + vp.y * g.ViewRect.height)) / s;

                float a = Mathf.Clamp01(it.life / 0.28f);
                float sc = 0.5f + 0.6f * Mathf.Clamp01(it.scale);

                Vector2 sz = st.CalcSize(new GUIContent(it.text));
                Matrix4x4 old = GUI.matrix;
                GUI.matrix = old * Matrix4x4.TRS(new Vector3(sx, sy, 0f), Quaternion.identity, new Vector3(sc, sc, 1f))
                                  * Matrix4x4.TRS(new Vector3(-sx, -sy, 0f), Quaternion.identity, Vector3.one);
                Rect r = new Rect(sx - sz.x * 0.5f, sy - sz.y * 0.5f, sz.x, sz.y);
                Color c = it.col;
                c.a = a;
                GUI.color = new Color(0f, 0f, 0f, 0.6f * a);
                GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), it.text, st);
                GUI.color = c;
                GUI.Label(r, it.text, st);
                GUI.color = Color.white;
                GUI.matrix = old;
            }
        }
    }
}
