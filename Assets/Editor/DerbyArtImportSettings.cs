#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DerbyOfTheDamned.EditorTools
{
    /// <summary>
    /// Import settings for the roster sprite sheet: point filter, no mipmaps,
    /// alpha from input (cutout look), uncompressed, clamp wrap.
    /// </summary>
    public sealed class DerbyArtImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("Assets/Resources/DerbyArt/")) return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
#endif
