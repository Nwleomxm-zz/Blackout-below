using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Generates and loads the themed 32x32 wall tile assets and wall-mounted
// decoration sprites used by MapGrayboxBuilder. Tile art itself is pure C#
// (WallArtCatalog / WallArtTiles / WallArtDecor), so the same pixels can be
// previewed outside Unity.
public static class WallArtTileLibrary
{
    public const string RootFolder = "Assets/_Project/Art/Graybox/WallArt";
    public const string DecorFolder = RootFolder + "/Decor";
    private const int PixelsPerUnit = 32;

    private static readonly Dictionary<string, TileBase> Tiles =
        new Dictionary<string, TileBase>();
    private static readonly Dictionary<string, Sprite> Decors =
        new Dictionary<string, Sprite>();

    public static void RebuildArt()
    {
        EnsureAssetFolder(RootFolder);
        EnsureAssetFolder(DecorFolder);

        Tiles.Clear();
        Decors.Clear();

        foreach (string theme in WallArtCatalog.Themes)
        {
            string themeFolder = $"{RootFolder}/{theme}";
            EnsureAssetFolder(themeFolder);

            foreach (string role in WallArtCatalog.Roles)
            {
                int variants = WallArtCatalog.VariantCount(role);
                for (int variant = 0; variant < variants; variant++)
                {
                    string texturePath = $"{themeFolder}/wall_{theme}_{role}_v{variant}.png";
                    string tilePath = $"{themeFolder}/tile_wall_{theme}_{role}_v{variant}.asset";

                    byte[] rgba = WallArtCatalog.RenderTile(theme, role, variant);
                    SavePng(texturePath, rgba);
                    ImportSprite(texturePath);
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
                    if (sprite == null)
                    {
                        Debug.LogError($"WallArtTileLibrary: failed to import sprite '{texturePath}'.");
                        continue;
                    }

                    Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                    if (tile == null)
                    {
                        tile = ScriptableObject.CreateInstance<Tile>();
                        AssetDatabase.CreateAsset(tile, tilePath);
                    }

                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    EditorUtility.SetDirty(tile);
                    Tiles[TileKey(theme, role, variant)] = tile;
                }
            }
        }

        foreach (string kind in WallArtCatalog.DecorKinds)
        {
            string texturePath = $"{DecorFolder}/{kind}.png";
            byte[] rgba = WallArtCatalog.RenderDecor(kind);
            SavePng(texturePath, rgba);
            ImportSprite(texturePath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            if (sprite == null)
            {
                Debug.LogError($"WallArtTileLibrary: failed to import decor sprite '{texturePath}'.");
                continue;
            }
            Decors[kind] = sprite;
        }

        AssetDatabase.SaveAssets();
    }

    public static TileBase GetTile(string theme, string role, int variant)
    {
        string key = TileKey(theme, role, variant);
        if (Tiles.TryGetValue(key, out TileBase tile) && tile != null)
            return tile;

        string themeFolder = $"{RootFolder}/{theme}";
        tile = AssetDatabase.LoadAssetAtPath<TileBase>(
            $"{themeFolder}/tile_wall_{theme}_{role}_v{variant}.asset");
        if (tile == null)
            Debug.LogError($"WallArtTileLibrary: missing tile for {theme}/{role}/v{variant}.");
        else
            Tiles[key] = tile;
        return tile;
    }

    public static Sprite GetDecor(string kind)
    {
        if (string.IsNullOrEmpty(kind))
            return null;

        if (Decors.TryGetValue(kind, out Sprite sprite) && sprite != null)
            return sprite;

        sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{DecorFolder}/{kind}.png");
        if (sprite == null)
            Debug.LogError($"WallArtTileLibrary: missing decor sprite '{kind}'.");
        else
            Decors[kind] = sprite;
        return sprite;
    }

    public static bool IsKnownDecor(string kind)
    {
        if (string.IsNullOrEmpty(kind)) return false;
        foreach (string known in WallArtCatalog.DecorKinds)
            if (known == kind) return true;
        return false;
    }

    private static string TileKey(string theme, string role, int variant)
    {
        return $"{theme}|{role}|{variant}";
    }

    private static void SavePng(string assetPath, byte[] rgba)
    {
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[32 * 32];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color32(
                rgba[i * 4 + 0],
                rgba[i * 4 + 1],
                rgba[i * 4 + 2],
                rgba[i * 4 + 3]
            );
        }
        texture.SetPixels32(pixels);
        texture.Apply();

        string absolutePath = Path.Combine(
            Application.dataPath,
            assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar)
        );
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
    }

    private static void ImportSprite(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
