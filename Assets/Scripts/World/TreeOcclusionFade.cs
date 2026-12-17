using UnityEngine;

namespace Filiz
{
    public sealed class TreeFadeTarget
    {
        public Transform root;
        public Renderer canopy;
        public bool faded;
    }

    /// <summary>TASK-03D: Fades foreground tree canopies that block the camera-to-player sightline.</summary>
    public class TreeOcclusionFade : MonoBehaviour
    {
        const float FadeDist = 1.45f;
        GameBootstrap game;
        ChunkWorldView chunks;

        public bool Ready { get; private set; }
        public int FadedCount { get; private set; }

        public void Init(GameBootstrap g, ChunkWorldView c)
        {
            game = g;
            chunks = c;
            Ready = g != null && c != null && MatLib.FoliageFade != null && MatLib.OpaqueFoliage != null;
        }

        void Update()
        {
            if (!Ready || game == null || game.Cam == null || game.Player == null || chunks == null) return;
            Vector3 a = game.Cam.transform.position;
            Vector3 b = game.Player.Pos + Vector3.up * 0.9f;
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f) return;
            float lim2 = FadeDist * FadeDist;
            int faded = 0;
            var active = chunks.ActiveChunks;
            for (int ci = 0; ci < active.Count; ci++)
            {
                var trees = active[ci].trees;
                for (int ti = 0; ti < trees.Count; ti++)
                {
                    TreeFadeTarget t = trees[ti];
                    if (t == null || t.root == null || t.canopy == null) continue;
                    Vector3 p = t.root.position + Vector3.up * 1.8f;
                    float u = Vector3.Dot(p - a, ab) / len2;
                    bool block = false;
                    if (u > 0.02f && u < 0.88f)
                    {
                        Vector3 proj = a + ab * u;
                        block = (p - proj).sqrMagnitude < lim2;
                    }
                    if (block)
                    {
                        if (!t.faded)
                        {
                            t.canopy.sharedMaterial = MatLib.FoliageFade;
                            t.faded = true;
                        }
                        faded++;
                    }
                    else if (t.faded)
                    {
                        t.canopy.sharedMaterial = MatLib.OpaqueFoliage;
                        t.faded = false;
                    }
                }
            }
            FadedCount = faded;
        }

        void RestoreAll()
        {
            if (chunks == null) return;
            var active = chunks.ActiveChunks;
            for (int ci = 0; ci < active.Count; ci++)
            {
                var trees = active[ci].trees;
                for (int ti = 0; ti < trees.Count; ti++)
                {
                    TreeFadeTarget t = trees[ti];
                    if (t == null || t.canopy == null || !t.faded) continue;
                    t.canopy.sharedMaterial = MatLib.OpaqueFoliage;
                    t.faded = false;
                }
            }
            FadedCount = 0;
        }

        void OnDisable() { RestoreAll(); }
        void OnDestroy() { RestoreAll(); }
    }
}
