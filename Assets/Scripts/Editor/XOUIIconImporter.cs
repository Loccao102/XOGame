#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace XOPlayable.EditorTools
{
    /// <summary>
    /// Ensures all custom 3D sticker/icon PNGs in <c>Assets/Resources/XOUI/</c> are imported as
    /// single-mode compressed Sprites with clean alpha transparency so <see cref="Resources.Load{T}"/>
    /// succeeds at runtime while keeping the WebGL Playable build well under 5 MB.
    /// </summary>
    public sealed class XOUIIconImporter : AssetPostprocessor
    {
        private const string IconFolderPrefix = "Assets/Resources/XOUI/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(IconFolderPrefix) || !normalized.EndsWith(".png"))
                return;

            if (assetImporter is TextureImporter importer)
            {
                ConfigureImporter(importer, normalized);
            }
        }

        private static bool ConfigureImporter(TextureImporter importer, string assetPath)
        {
            string fileName = Path.GetFileName(assetPath ?? "");
            int targetMaxSize = fileName.StartsWith("logo_", System.StringComparison.OrdinalIgnoreCase) ? 512 : 128;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (importer.maxTextureSize != targetMaxSize)
            {
                importer.maxTextureSize = targetMaxSize;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Compressed)
            {
                importer.textureCompression = TextureImporterCompression.Compressed;
                changed = true;
            }
            if (!importer.crunchedCompression)
            {
                importer.crunchedCompression = true;
                changed = true;
            }
            if (importer.compressionQuality != 75)
            {
                importer.compressionQuality = 75;
                changed = true;
            }
            return changed;
        }

        /// <summary>Verifies and reimports any PNG in <c>Assets/Resources/XOUI</c> that is not yet configured as a Sprite.</summary>
        public static void EnsureAllXOUIIconsImportedAsSprites()
        {
            const string folder = "Assets/Resources/XOUI";
            if (!Directory.Exists(folder)) return;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string[] pngs = Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly);
            int reimported = 0;
            foreach (string file in pngs)
            {
                string assetPath = file.Replace('\\', '/');
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer && ConfigureImporter(importer, assetPath))
                {
                    importer.SaveAndReimport();
                    reimported++;
                }
            }

            if (reimported > 0)
            {
                Debug.Log($"[XO Playable] Configured & reimported {reimported} UI icon PNGs in {folder} as Sprites.");
            }

            EnsureAllXOFontsImported();
        }

        private static void EnsureAllXOFontsImported()
        {
            const string fontFolder = "Assets/Resources/Fonts";
            if (!Directory.Exists(fontFolder)) return;

            string[] ttfs = Directory.GetFiles(fontFolder, "*.ttf", SearchOption.TopDirectoryOnly);
            foreach (string file in ttfs)
            {
                string assetPath = file.Replace('\\', '/');
                if (AssetImporter.GetAtPath(assetPath) is TrueTypeFontImporter fontImporter)
                {
                    bool changed = false;
                    if (!fontImporter.includeFontData)
                    {
                        fontImporter.includeFontData = true;
                        changed = true;
                    }
                    if (fontImporter.fontRenderingMode != FontRenderingMode.Smooth)
                    {
                        fontImporter.fontRenderingMode = FontRenderingMode.Smooth;
                        changed = true;
                    }
                    if (fontImporter.fontSize != 48)
                    {
                        fontImporter.fontSize = 48;
                        changed = true;
                    }
                    if (fontImporter.characterPadding != 2)
                    {
                        fontImporter.characterPadding = 2;
                        changed = true;
                    }
                    if (changed)
                    {
                        fontImporter.SaveAndReimport();
                    }
                }
            }
        }
    }
}
#endif
