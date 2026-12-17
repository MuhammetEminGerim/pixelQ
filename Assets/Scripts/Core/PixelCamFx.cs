using UnityEngine;

namespace Filiz
{
    /// <summary>Kameranin düsük çözünürlüklü hedefine blit ederken palet/posterize/dither uygular.</summary>
    public class PixelCamFx : MonoBehaviour
    {
        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (MatLib.Blit != null) Graphics.Blit(src, dst, MatLib.Blit);
            else Graphics.Blit(src, dst);
        }
    }
}
