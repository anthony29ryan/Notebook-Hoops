using UnityEditor;
using UnityEngine;

// Applies the handoff's import settings (PPU 200, 9-slice borders, repeat tiles) to NotebookHoops textures.
public class NHImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/NotebookHoops/")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("/cursor/")) // hardware mouse cursor, not a sprite
        {
            ti.textureType = TextureImporterType.Cursor; ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false;
            return;
        }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 200;
        ti.filterMode = FilterMode.Trilinear;
        ti.mipmapEnabled = true; // sprites are drawn well below texture size (e.g. the ball), mips keep them crisp
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.alphaIsTransparency = true;

        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(s);

        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        // Vector4 = (left, bottom, right, top) in texture px
        if (n == "sticky_note_9slice") ti.spriteBorder = new Vector4(8, 8, 8, 8);
        else if (n.StartsWith("button_") && n.EndsWith("9slice")) ti.spriteBorder = new Vector4(30, 30, 30, 30);
        else if (n == "index_card_9slice") ti.spriteBorder = new Vector4(12, 12, 12, 90);
        if (n == "paper_tile_64" || n == "hatch_orange_tile" || n == "dash_segment") ti.wrapMode = TextureWrapMode.Repeat;
    }
}
