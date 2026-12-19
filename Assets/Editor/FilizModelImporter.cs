#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Filiz.Editor
{
    public sealed class FilizModelImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/Models/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 256;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = assetPath.Contains("Quaternius") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.alphaIsTransparency = assetPath.Contains("Leaves") || assetPath.Contains("Flower") || assetPath.Contains("Grass");
        }

        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileUnits = true;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
#endif
