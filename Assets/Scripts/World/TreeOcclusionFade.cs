using UnityEngine;

namespace Filiz
{
    public sealed class TreeFadeTarget
    {
        public Transform root;
        public Renderer canopy;
        public bool faded;
        public bool captured;
        public float fade = 1f;
        public Color baseCol = Color.white;
    }

    /// <summary>Smoothly fades 3D tree foliage when a tree stands between the camera and the player along the view ray.</summary>
    public class TreeOcclusionFade : MonoBehaviour
    {
        public const float FadeAlpha = 0.32f;
        public const float MaxPerp = 1.45f;
        public const float MinAlong = 0.15f;
        public const float MaxAlong = 3.6f;
        const float FadeSpeed = 5.5f;

        GameBootstrap game;
        ChunkWorldView chunks;
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public bool Ready { get; private set; }
        public int FadedCount { get; private set; }

        public void Init(GameBootstrap g, ChunkWorldView c)
        {
            game = g;
            chunks = c;
            Ready = g != null && c != null && MatLib.OpaqueFoliage != null && MatLib.FoliageFade != null;
        }

        public static bool ShouldFade(Vector3 playerPos, Vector3 treePos)
        {
            return ShouldFade(playerPos, treePos, Vector3.forward);
        }

        /// <summary>True when a tree stands on the camera side of the player, occluding them from view.</summary>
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

        void Update()
        {
            if (!Ready || game == null || game.Player == null || chunks == null) return;
            float dt = Time.deltaTime;
            Vector3 pp = game.Player.Pos;
            Vector3 camFwd = game.Cam != null ? game.Cam.transform.forward : Vector3.forward;
            int faded = 0;
            var active = chunks.ActiveChunks;
            Material blendMat = MatLib.FoliageFade;
            Material litMat = MatLib.OpaqueFoliage;
            for (int ci = 0; ci < active.Count; ci++)
            {
                var trees = active[ci].trees;
                for (int ti = 0; ti < trees.Count; ti++)
                {
                    TreeFadeTarget t = trees[ti];
                    if (t == null || t.root == null || t.canopy == null) continue;
                    if (!t.captured)
                    {
                        t.canopy.GetPropertyBlock(mpb);
                        Color bc = mpb.GetColor("_BaseColor");
                        if (bc.a <= 0.001f) bc = Color.white;
                        t.baseCol = bc;
                        t.fade = bc.a;
                        t.captured = true;
                    }
                    bool hide = ShouldFade(pp, t.root.position, camFwd);
                    float target = hide ? FadeAlpha : 1f;
                    float prev = t.fade;
                    t.fade = Mathf.MoveTowards(t.fade, target, dt * FadeSpeed);
                    bool fading = t.fade < 0.995f;
                    if (fading)
                    {
                        if (t.canopy.sharedMaterial != blendMat) t.canopy.sharedMaterial = blendMat;
                        if (Mathf.Abs(t.fade - prev) > 0.0005f || !t.faded)
                        {
                            t.canopy.GetPropertyBlock(mpb);
                            mpb.SetColor("_BaseColor", new Color(t.baseCol.r, t.baseCol.g, t.baseCol.b, t.baseCol.a * t.fade));
                            t.canopy.SetPropertyBlock(mpb);
                        }
                        t.faded = true;
                        faded++;
                    }
                    else if (t.faded || t.canopy.sharedMaterial != litMat)
                    {
                        t.canopy.sharedMaterial = litMat;
                        if (t.faded)
                        {
                            t.canopy.GetPropertyBlock(mpb);
                            mpb.SetColor("_BaseColor", t.baseCol);
                            t.canopy.SetPropertyBlock(mpb);
                        }
                        t.faded = false;
                    }
                }
            }
            FadedCount = faded;
        }

        void RestoreAll()
        {
            if (chunks == null) return;
            Material litMat = MatLib.OpaqueFoliage;
            var active = chunks.ActiveChunks;
            for (int ci = 0; ci < active.Count; ci++)
            {
                var trees = active[ci].trees;
                for (int ti = 0; ti < trees.Count; ti++)
                {
                    TreeFadeTarget t = trees[ti];
                    if (t == null || t.canopy == null) continue;
                    if (t.faded)
                    {
                        t.canopy.sharedMaterial = litMat;
                        if (t.captured)
                        {
                            t.canopy.GetPropertyBlock(mpb);
                            mpb.SetColor("_BaseColor", t.baseCol);
                            t.canopy.SetPropertyBlock(mpb);
                        }
                    }
                    t.fade = 1f;
                    t.faded = false;
                }
            }
            FadedCount = 0;
        }

        void OnDisable() { RestoreAll(); }
        void OnDestroy() { RestoreAll(); }
    }
}
