using UnityEditor;
using UnityEngine;

namespace Filiz.EditorTools
{
    public class SpriteImportSetup : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("Assets/Resources/Sprites/") && !p.Contains("Assets/Resources/PixelFX/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.sRGBTexture = true;
        }
    }
}
