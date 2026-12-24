using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>Zero-GC cylindrical HD-2D billboard manager so all pixel-art cards smoothly face the 360-deg Megabonk TPS camera.</summary>
    public class BillboardDirector : MonoBehaviour
    {
        static readonly List<Transform> sprites = new List<Transform>(512);
        static BillboardDirector inst;

        public static int RegisteredCount { get { return sprites.Count; } }

        public void Init()
        {
            inst = this;
        }

        public static void Register(Transform spriteTr)
        {
            if (spriteTr != null) sprites.Add(spriteTr);
        }

        public static void ClearDestroyed()
        {
            for (int i = sprites.Count - 1; i >= 0; i--)
                if (sprites[i] == null) sprites.RemoveAt(i);
        }

        void LateUpdate()
        {
            GameBootstrap g = GameBootstrap.I;
            if (g == null || g.Cam == null) return;

            // In Megabonk TPS mode (low pitch, 360 yaw), billboards face camera yaw with gentle pitch lean so sprites stay crisp & upright!
            // In classic top-down mode (yaw=0), match classic TopDownPitch cleanly.
            Quaternion rot;
            if (g.IsMegabonkTps)
            {
                float tilt = Mathf.Clamp(g.tpsPitch * 0.42f, 8f, 22f);
                rot = Quaternion.Euler(tilt, g.camYaw, 0f);
            }
            else
            {
                rot = Quaternion.Euler(Cfg.TopDownPitch, g.camYaw, 0f);
            }

            for (int i = sprites.Count - 1; i >= 0; i--)
            {
                Transform tr = sprites[i];
                if (tr == null) { sprites.RemoveAt(i); continue; }
                if (!tr.gameObject.activeInHierarchy) continue;
                tr.rotation = rot;
            }
        }
    }
}
