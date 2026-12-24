using UnityEditor;
using UnityEngine;

namespace BoLike.Editor
{
    /// <summary>
    /// Import settings for the game's art, applied automatically so the repo needs no hand-edited .meta files:
    /// sprites at 100 px per unit, mipmapped, trilinear, high-quality compression (ASTC 4x4 on iOS), full-rect mesh (needed for tiling), with the pivot at the
    /// feet for characters, the centre for icons and UI, and the top-left for backgrounds.
    /// Matches departments/art/unity-art-import-spec.md.
    /// </summary>
    public class TextureImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/")) return;
            bool sprites = path.StartsWith("Assets/Resources/Sprites/");
            bool icons = path.StartsWith("Assets/Resources/Icons/");
            bool ui = path.StartsWith("Assets/Resources/UI/");
            bool bg = path.StartsWith("Assets/Resources/Bg/");
            // Final-production art (tools/import_final_art.py): Final/chars + Final/enemies stand on their bottom edge,
            // Final/fx, items and ui are centred, Final/bg layers hang from the top-left like the paintings.
            bool final = path.StartsWith("Assets/Resources/Final/");
            bool finalBg = path.StartsWith("Assets/Resources/Final/bg/");
            bool finalUi = path.StartsWith("Assets/Resources/Final/ui/");
            if (final)
            {
                sprites = path.StartsWith("Assets/Resources/Final/chars/") || path.StartsWith("Assets/Resources/Final/enemies/");
                bg = finalBg; ui = finalUi;
            }
            if (!(sprites || icons || ui || bg || final)) return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            // Mipmaps + trilinear keep edges smooth when the editor Game view (or a small phone) shows art below 1:1.
            imp.mipmapEnabled = true;
            imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Trilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = bg ? 4096 : finalUi ? 2048 : 1024;
            if (finalBg) imp.npotScale = TextureImporterNPOTScale.None;
            // High-quality compression: ASTC 4x4 on iOS is visually lossless for this art; characters' edges stay clean.
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.crunchedCompression = false;
            var ios = imp.GetPlatformTextureSettings("iPhone");
            ios.overridden = true;
            ios.format = TextureImporterFormat.ASTC_4x4;
            ios.maxTextureSize = imp.maxTextureSize;
            ios.compressionQuality = 100;
            imp.SetPlatformTextureSettings(ios);

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)(sprites ? SpriteAlignment.BottomCenter : bg ? SpriteAlignment.TopLeft : SpriteAlignment.Center);
            s.spriteGenerateFallbackPhysicsShape = false;
            // 9-slice frames from the art department use a 56 px border on every side.
            if (ui && !finalUi && System.IO.Path.GetFileName(path).StartsWith("card_")) s.spriteBorder = new Vector4(56, 56, 56, 56);
            if (finalUi) s.spriteBorder = FinalUiBorder(System.IO.Path.GetFileNameWithoutExtension(path));
            imp.SetTextureSettings(s);
        }

        /// <summary>9-slice borders of the final UI (art batch 3 README), in the PNGs' 2x pixels: left, bottom, right, top.</summary>
        static Vector4 FinalUiBorder(string name)
        {
            if (name.StartsWith("panel_")) return new Vector4(64, 64, 64, 64);
            if (name == "btn_primary" || name == "btn_secondary" || name == "btn_disabled") return new Vector4(60, 40, 60, 40);
            if (name.StartsWith("tab_")) return new Vector4(40, 8, 40, 40);
            if (name == "tooltip") return new Vector4(40, 48, 40, 40);
            if (name == "hp_frame") return new Vector4(44, 0, 44, 0);
            if (name == "counter_capsule") return new Vector4(56, 0, 56, 0);
            return Vector4.zero;
        }
    }
}
