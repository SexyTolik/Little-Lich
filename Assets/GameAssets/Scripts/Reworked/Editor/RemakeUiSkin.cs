using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    internal static class RemakeUiSkin
    {
        internal const string Art = ReworkArenaBuilder.Root + "/GFX/Sprites/UI/Interface";
        const string FontPath = ReworkArenaBuilder.Root + "/Fonts/";
        static readonly string[] Frames = { "Panel", "Card", "Button", "Primary", "Equipped", "Selected", "Defeat", "BarTrack" };

        internal static void Import()
        {
            foreach (string path in Directory.GetFiles(Art, "*.png"))
            {
                string assetPath = path.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                string name = Path.GetFileNameWithoutExtension(path);
                Vector4 border = System.Array.IndexOf(Frames, name) >= 0 ? Vector4.one * 15 : Vector4.zero;
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == border) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spritePixelsPerUnit = 100;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = name == "MenuBackdrop" ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = name == "MenuBackdrop" ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        internal static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + name + ".png");

        internal static TMP_FontAsset DisplayFont(TMP_FontAsset fallback)
        {
            const string path = FontPath + "MenuDisplay.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath + "CormorantGaramond.ttf");
            if (!source) return fallback;

            var font = TMP_FontAsset.CreateFontAsset(source);
            if (!font) return fallback;
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
