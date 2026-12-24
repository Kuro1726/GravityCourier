using UnityEditor;
using UnityEngine;

namespace GravityCourier.EditorTools
{
    /// Cài đặt nhập cho sprite do art/build.py xuất ra. 100 px trong SVG = 1 đơn vị, nên ppu = 100 x tỉ lệ xuất.
    sealed class ToonSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Toon/")) return;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool backdrop = name.StartsWith("sky") || name.StartsWith("clouds");
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = name.StartsWith("sky") ? 150 : name.StartsWith("clouds") ? 120
                : name.StartsWith("planet") || name.StartsWith("star") || name == "puff" || name == "lantern" ? 200 : 300;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 4096;
            importer.textureCompression = backdrop ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
