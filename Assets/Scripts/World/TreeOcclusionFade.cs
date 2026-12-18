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

    /// <summary>TASK-04A: gentle sprite alpha fade when the player walks north behind a tall tree (tree sits south of player, occluding them from the camera).</summary>
    public class TreeOcclusionFade : MonoBehaviour
    {
        public const float FadeAlpha = 0.4f;
        public const float MaxDx = 1.25f;
        public const float MinDz = -2.8f;
        public const float MaxDz = -0.15f;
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
            Ready = g != null && c != null && PixelSprites.Trees != null;
        }

        /// <summary>True when a tall tree sits south (in front of the camera relative to the player), occluding the player behind its canopy.</summary>
        public static bool ShouldFade(Vector3 playerPos, Vector3 treePos)
        {
            float dx = treePos.x - playerPos.x;
            float dz = treePos.z - playerPos.z;
            return Mathf.Abs(dx) < MaxDx && dz >= MinDz && dz <= MaxDz;
        }

        void Update()
        {
            if (!Ready || game == null || game.Player == null || chunks == null) return;
            float dt = Time.deltaTime;
            Vector3 pp = game.Player.Pos;
            int faded = 0;
            var active = chunks.ActiveChunks;
            Material blendMat = MatLib.SpriteBlend(PixelSprites.Trees);
            Material litMat = MatLib.SpriteLit(PixelSprites.Trees);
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
                    bool hide = ShouldFade(pp, t.root.position);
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
                    if (hide) faded++;
                }
            }
            FadedCount = faded;
        }

        void RestoreAll()
        {
            if (chunks == null) return;
            Material litMat = MatLib.SpriteLit(PixelSprites.Trees);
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
