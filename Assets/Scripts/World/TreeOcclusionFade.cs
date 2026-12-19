using UnityEngine;

namespace Filiz
{
    public sealed class TreeFadeTarget
    {
        public Transform root;
        public Renderer canopy;
        public int matIdx;
        public Material opaqueMat, fadeMat;
        public bool faded;
    }

    /// <summary>Smoothly swaps leaf material to fade 3D tree foliage when a tree stands between camera and player.</summary>
    public class TreeOcclusionFade : MonoBehaviour
    {
        public const float FadeAlpha = 0.32f;
        public const float MaxPerp = 1.65f;
        public const float MinAlong = 0.15f;
        public const float MaxAlong = 3.8f;

        GameBootstrap game;
        ChunkWorldView chunks;

        public bool Ready { get; private set; }
        public int FadedCount { get; private set; }

        public void Init(GameBootstrap g, ChunkWorldView c)
        {
            game = g;
            chunks = c;
            Ready = g != null && c != null;
        }

        public static bool ShouldFade(Vector3 playerPos, Vector3 treePos)
        {
            return ShouldFade(playerPos, treePos, Vector3.forward);
        }

        public static bool ShouldFade(Vector3 playerPos, Vector3 treePos, Vector3 camForwardXZ)
        {
            camForwardXZ.y = 0f;
            if (camForwardXZ.sqrMagnitude < 0.001f) camForwardXZ = Vector3.forward;
            else camForwardXZ.Normalize();
            Vector3 toCam = -camForwardXZ;
            Vector3 right = new Vector3(camForwardXZ.z, 0f, -camForwardXZ.x);
            Vector3 d = treePos - playerPos;
            d.y = 0f;
            float along = Vector3.Dot(d, toCam);
            float perp = Vector3.Dot(d, right);
            return Mathf.Abs(perp) < MaxPerp && along >= MinAlong && along <= MaxAlong;
        }

        static void ApplySlot(TreeFadeTarget t, bool fade)
        {
            if (t.canopy == null) return;
            Material want = fade ? t.fadeMat : t.opaqueMat;
            if (want == null) return;
            Material[] mats = t.canopy.sharedMaterials;
            if (t.matIdx >= 0 && t.matIdx < mats.Length && mats[t.matIdx] != want)
            {
                mats[t.matIdx] = want;
                t.canopy.sharedMaterials = mats;
            }
            t.faded = fade;
        }

        void Update()
        {
            if (!Ready || game == null || game.Player == null || chunks == null) return;
            Vector3 pp = game.Player.Pos;
            Vector3 camFwd = game.Cam != null ? game.Cam.transform.forward : Vector3.forward;
            int faded = 0;
            var active = chunks.ActiveChunks;
            for (int ci = 0; ci < active.Count; ci++)
            {
                var trees = active[ci].trees;
                for (int ti = 0; ti < trees.Count; ti++)
                {
                    TreeFadeTarget t = trees[ti];
                    if (t == null || t.root == null || t.canopy == null) continue;
                    bool hide = ShouldFade(pp, t.root.position, camFwd);
                    if (hide != t.faded) ApplySlot(t, hide);
                    if (t.faded) faded++;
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
                    if (t != null && t.faded) ApplySlot(t, false);
                }
            }
            FadedCount = 0;
        }

        void OnDisable() { RestoreAll(); }
        void OnDestroy() { RestoreAll(); }
    }
}
