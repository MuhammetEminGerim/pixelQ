using UnityEngine;

namespace Filiz
{
    /// <summary>1px #1b1828 depth-normal pixel-art contour pass in HD diorama mode.</summary>
    public class DioramaOutline : MonoBehaviour
    {
        Material mat;

        void OnEnable()
        {
            var cam = GetComponent<Camera>();
            if (cam != null) cam.depthTextureMode |= DepthTextureMode.DepthNormals;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null)
            {
                Shader sh = Resources.Load<Shader>("Shaders/FilizOutline");
                if (sh != null) mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (mat != null && (GameBootstrap.I == null || GameBootstrap.I.Cam == null || GameBootstrap.I.Cam.targetTexture == null))
                Graphics.Blit(src, dst, mat);
            else
                Graphics.Blit(src, dst);
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
