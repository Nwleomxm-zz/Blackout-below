using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

// Blackout Below - tile art pipeline setup.
//
// Menu: Blackout Below > Tiles
//   - Setup Palettes and Room Templates:
//       configures artist PNG import settings (PPU 32, Point, 32x32 slicing),
//       rebuilds the five theme palette prefabs, and rebuilds the sixteen
//       room template prefabs painted with graybox placeholder tiles.
//   - Copy Example Tiles From Docs:
//       copies Docs/References/example tiles/*.png into
//       Assets/_Project/Art/Tilemaps/Tiles/Example and configures them.
//
// Room rects and themes mirror Docs/MapOutline.md. Keep them in sync when the
// outline changes. Layout itself is owned by MapGrayboxBuilder.
public static class MapTileSetup
{
    private const string TilemapsFolder = "Assets/_Project/Art/Tilemaps";
    private const string PalettesFolder = TilemapsFolder + "/Palettes";
    private const string TilesFolder = TilemapsFolder + "/Tiles";
    private const string RoomPrefabFolder = TilemapsFolder + "/RoomPrefabs";
    private const string GrayboxFolder = "Assets/_Project/Art/Graybox";
    private const string ExampleTilesDocsFolder = "Docs/References/example tiles";
    private const int TileSize = 32;
    private const int PixelsPerUnit = 32;

    private static readonly string[] ThemeFolders =
    {
        "Corridor_Hub",
        "Office_Control",
        "Lab_Medical",
        "Industrial_Generator",
        "Locker_Decon"
    };

    private static readonly RoomThemeDef[] Rooms =
    {
        new RoomThemeDef("Entrance",            new RectInt(2, 5, 14, 10),   RoomKind.Mandatory, "Office_Control"),
        new RoomThemeDef("Locker Room",         new RectInt(23, 2, 15, 7),   RoomKind.Optional,  "Locker_Decon"),
        new RoomThemeDef("Crate Room",          new RectInt(47, 5, 15, 10),  RoomKind.Mandatory, "Locker_Decon"),
        new RoomThemeDef("S1 Intake & Cooling", new RectInt(35, 17, 21, 14), RoomKind.Mandatory, "Lab_Medical"),
        new RoomThemeDef("S2 Generator Hall",   new RectInt(2, 19, 20, 14),  RoomKind.Mandatory, "Industrial_Generator"),
        new RoomThemeDef("Infirmary",           new RectInt(23, 23, 11, 9),  RoomKind.Optional,  "Lab_Medical"),
        new RoomThemeDef("Maintenance Office",  new RectInt(35, 34, 14, 10), RoomKind.Optional,  "Office_Control"),
        new RoomThemeDef("Utility Room",        new RectInt(2, 41, 17, 13),  RoomKind.Mandatory, "Industrial_Generator"),
        new RoomThemeDef("Hub Corridor",        new RectInt(20, 45, 66, 4),  RoomKind.Corridor,  "Corridor_Hub"),
        new RoomThemeDef("S3 Control Wing",     new RectInt(21, 59, 32, 11), RoomKind.Mandatory, "Office_Control"),
        new RoomThemeDef("Ventilation Hall",    new RectInt(21, 50, 27, 8),  RoomKind.Optional,  "Industrial_Generator"),
        new RoomThemeDef("Workshop",            new RectInt(51, 34, 13, 10), RoomKind.Optional,  "Industrial_Generator"),
        new RoomThemeDef("Decon Chamber",       new RectInt(52, 74, 22, 9),  RoomKind.Optional,  "Locker_Decon"),
        new RoomThemeDef("S4 Lab",              new RectInt(83, 57, 26, 14), RoomKind.Mandatory, "Lab_Medical"),
        new RoomThemeDef("S5 Radio Room",       new RectInt(66, 17, 17, 16), RoomKind.Mandatory, "Office_Control"),
        new RoomThemeDef("S6 Main Reactor",     new RectInt(87, 1, 25, 48),  RoomKind.Boss,      "Industrial_Generator")
    };

    [MenuItem("Blackout Below/Tiles/Setup Palettes and Room Templates")]
    public static void SetupFromMenu()
    {
        if (!EditorUtility.DisplayDialog(
                "Setup Tile Palettes and Room Templates",
                "This will:\n\n" +
                "- Configure import settings for PNGs under Art/Tilemaps/Tiles " +
                "(PPU 32, Point filter, automatic 32x32 slicing for sheets)\n" +
                "- Rebuild the five theme palette prefabs in Art/Tilemaps/Palettes\n" +
                "- Rebuild the sixteen room template prefabs in Art/Tilemaps/RoomPrefabs\n\n" +
                "Manual edits inside the palette and room template prefabs will be replaced. Continue?",
                "Setup",
                "Cancel"))
            return;

        Setup();
    }

    [MenuItem("Blackout Below/Tiles/Copy Example Tiles From Docs")]
    public static void CopyExampleTilesFromMenu()
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        string sourceFolder = Path.Combine(
            projectRoot,
            ExampleTilesDocsFolder.Replace('/', Path.DirectorySeparatorChar)
        );

        if (!Directory.Exists(sourceFolder))
        {
            EditorUtility.DisplayDialog(
                "Copy Example Tiles",
                $"Source folder not found:\n{sourceFolder}",
                "OK"
            );
            return;
        }

        string[] pngs = Directory.GetFiles(sourceFolder, "*.png");
        if (pngs.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "Copy Example Tiles",
                $"No PNG files found in:\n{sourceFolder}",
                "OK"
            );
            return;
        }

        EnsureFolders();

        string destinationFolder = TilesFolder + "/Example";
        EnsureAssetFolder(destinationFolder);

        string absoluteDestination = Path.Combine(
            projectRoot,
            destinationFolder.Replace('/', Path.DirectorySeparatorChar)
        );
        Directory.CreateDirectory(absoluteDestination);

        foreach (string png in pngs)
            File.Copy(png, Path.Combine(absoluteDestination, Path.GetFileName(png)), true);

        AssetDatabase.Refresh();

        TileImportReport report = ConfigureTileImports();
        Debug.Log(
            $"Copied {pngs.Length} example tile PNG(s) to {destinationFolder}. " +
            $"Configured: {report.Configured}, sheets: {report.Sheets} ({report.SlicedTiles} tiles)."
        );
    }

    // Used by Unity batch mode:
    // Unity.exe -batchmode -quit -projectPath . -executeMethod MapTileSetup.SetupBatch
    public static void SetupBatch()
    {
        try
        {
            Setup();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void Setup()
    {
        EnsureFolders();

        TileImportReport report = ConfigureTileImports();
        int palettes = CreatePalettes();
        int prefabs = CreateRoomPrefabs();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        LogReport(report, palettes, prefabs);
    }

    private static void EnsureFolders()
    {
        EnsureAssetFolder(TilemapsFolder);
        EnsureAssetFolder(PalettesFolder);
        EnsureAssetFolder(TilesFolder);
        EnsureAssetFolder(RoomPrefabFolder);

        foreach (string theme in ThemeFolders)
            EnsureAssetFolder($"{TilesFolder}/{theme}");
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

    private static TileImportReport ConfigureTileImports()
    {
        TileImportReport report = new TileImportReport();

        if (!AssetDatabase.IsValidFolder(TilesFolder))
            return report;

        string[] texturePaths = AssetDatabase
            .FindAssets("t:Texture2D", new[] { TilesFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        foreach (string assetPath in texturePaths)
        {
            try
            {
                if (ConfigureTileImport(assetPath, out bool sliced, out int tileCount))
                {
                    report.Configured++;
                    if (sliced)
                    {
                        report.Sheets++;
                        report.SlicedTiles += tileCount;
                    }
                }
                else
                {
                    report.Skipped++;
                }
            }
            catch (Exception exception)
            {
                report.Failed++;
                Debug.LogWarning(
                    $"MapTileSetup: failed to configure '{assetPath}': {exception.Message}"
                );
            }
        }

        return report;
    }

    private static bool ConfigureTileImport(string assetPath, out bool sliced, out int tileCount)
    {
        sliced = false;
        tileCount = 0;

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return false;

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture == null) return false;

        int width = texture.width;
        int height = texture.height;

        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 8192;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.isReadable = false;

        bool isSheet = width % TileSize == 0
                       && height % TileSize == 0
                       && (width > TileSize || height > TileSize);

        if (isSheet)
        {
            int columns = width / TileSize;
            int rows = height / TileSize;
            string baseName = Path.GetFileNameWithoutExtension(assetPath);

            // The sprite data provider caches the importer's mode when it is
            // created, so Multiple must be set before the provider exists.
            importer.spriteImportMode = SpriteImportMode.Multiple;

            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();

            ISpriteEditorDataProvider dataProvider =
                factories.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                throw new InvalidOperationException(
                    "No sprite data provider is available for this texture importer.");
            dataProvider.InitSpriteEditorDataProvider();

            SpriteRect[] spriteRects = new SpriteRect[columns * rows];
            int index = 0;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                spriteRects[index] = new SpriteRect
                {
                    name = $"{baseName}_{row:00}_{column:00}",
                    rect = new Rect(column * TileSize, row * TileSize, TileSize, TileSize),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = GUID.Generate()
                };
                index++;
            }

            dataProvider.SetSpriteRects(spriteRects);
            dataProvider.Apply();

            sliced = true;
            tileCount = spriteRects.Length;
        }
        else
        {
            importer.spriteImportMode = SpriteImportMode.Single;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);
        }

        importer.SaveAndReimport();
        return true;
    }

    private static int CreatePalettes()
    {
        int created = 0;

        foreach (string theme in ThemeFolders)
        {
            string paletteName = $"{theme}_Palette";
            string palettePath = $"{PalettesFolder}/{paletteName}.prefab";

            // Rebuild for idempotency. GenerateUniqueAssetPath would otherwise
            // produce "Name 1.prefab" on every run.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null)
                AssetDatabase.DeleteAsset(palettePath);

            GridPaletteUtility.CreateNewPalette(
                PalettesFolder,
                paletteName,
                GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Automatic,
                new Vector3(1f, 1f, 0f),
                GridLayout.CellSwizzle.XYZ
            );

            if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) != null)
                created++;
        }

        AssetDatabase.SaveAssets();
        return created;
    }

    private static int CreateRoomPrefabs()
    {
        TileBase floorMandatory = LoadGrayboxTile("tile_floor_mandatory");
        TileBase floorOptional = LoadGrayboxTile("tile_floor_optional");
        TileBase floorBoss = LoadGrayboxTile("tile_floor_boss");
        TileBase floorCorridor = LoadGrayboxTile("tile_floor_corridor");
        TileBase wallTile = LoadGrayboxTile("tile_wall");

        if (floorMandatory == null || wallTile == null)
        {
            Debug.LogWarning(
                "MapTileSetup: graybox tiles are missing. Run " +
                "Blackout Below > Map > Build Graybox Outline first so room " +
                "templates can be painted with placeholder floor and wall tiles."
            );
        }

        int created = 0;
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");

        foreach (RoomThemeDef room in Rooms)
        {
            string prefabName = "Room_" + SanitizeName(room.Name);
            string prefabPath = $"{RoomPrefabFolder}/{prefabName}.prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                AssetDatabase.DeleteAsset(prefabPath);

            GameObject root = new GameObject(prefabName);

            GameObject gridObject = new GameObject("Grid");
            gridObject.transform.SetParent(root.transform, false);
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 1f);

            GameObject floorObject = new GameObject("Floor");
            floorObject.transform.SetParent(gridObject.transform, false);
            Tilemap floor = floorObject.AddComponent<Tilemap>();
            TilemapRenderer floorRenderer = floorObject.AddComponent<TilemapRenderer>();
            floorRenderer.mode = TilemapRenderer.Mode.Chunk;
            floorRenderer.sortingOrder = 0;

            GameObject wallObject = new GameObject("Walls");
            wallObject.transform.SetParent(gridObject.transform, false);
            if (obstacleLayer >= 0) wallObject.layer = obstacleLayer;

            Tilemap walls = wallObject.AddComponent<Tilemap>();
            TilemapRenderer wallRenderer = wallObject.AddComponent<TilemapRenderer>();
            wallRenderer.mode = TilemapRenderer.Mode.Chunk;
            wallRenderer.sortingOrder = 2;

            TileBase floorTile = room.Kind switch
            {
                RoomKind.Optional => floorOptional,
                RoomKind.Boss => floorBoss,
                RoomKind.Corridor => floorCorridor,
                _ => floorMandatory
            };

            if (floorTile != null)
            {
                PaintRect(floor, 0, 0, room.Rect.width, room.Rect.height, floorTile);
                floor.CompressBounds();
            }

            if (wallTile != null)
            {
                PaintWallRing(walls, room.Rect.width, room.Rect.height, wallTile);
                walls.CompressBounds();
            }

            Rigidbody2D wallBody = wallObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D wallCollider = wallObject.AddComponent<TilemapCollider2D>();
            wallCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            CompositeCollider2D composite = wallObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            created++;
        }

        AssetDatabase.SaveAssets();
        return created;
    }

    private static TileBase LoadGrayboxTile(string assetName)
    {
        return AssetDatabase.LoadAssetAtPath<TileBase>($"{GrayboxFolder}/{assetName}.asset");
    }

    private static void PaintRect(
        Tilemap tilemap,
        int xMin,
        int yMin,
        int width,
        int height,
        TileBase tile)
    {
        for (int x = xMin; x < xMin + width; x++)
        for (int y = yMin; y < yMin + height; y++)
            tilemap.SetTile(new Vector3Int(x, y, 0), tile);
    }

    private static void PaintWallRing(Tilemap tilemap, int width, int height, TileBase tile)
    {
        for (int x = -1; x <= width; x++)
        {
            tilemap.SetTile(new Vector3Int(x, -1, 0), tile);
            tilemap.SetTile(new Vector3Int(x, height, 0), tile);
        }

        for (int y = 0; y < height; y++)
        {
            tilemap.SetTile(new Vector3Int(-1, y, 0), tile);
            tilemap.SetTile(new Vector3Int(width, y, 0), tile);
        }
    }

    private static string SanitizeName(string name)
    {
        return Regex.Replace(name, "[^A-Za-z0-9]+", "_").Trim('_');
    }

    private static void LogReport(TileImportReport report, int palettes, int prefabs)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("=== Blackout Below - Tile Setup Report ===");
        builder.AppendLine($"Tile textures configured: {report.Configured}");
        builder.AppendLine($"Sprite sheets sliced: {report.Sheets} ({report.SlicedTiles} tiles)");
        builder.AppendLine($"Skipped: {report.Skipped}   Failed: {report.Failed}");
        builder.AppendLine($"Theme folders ready: {ThemeFolders.Length}");
        builder.AppendLine($"Palette prefabs ready: {palettes}/{ThemeFolders.Length}");
        builder.AppendLine($"Room template prefabs created: {prefabs}/{Rooms.Length}");
        builder.AppendLine();
        builder.AppendLine("Room placement (world position of the prefab root):");

        foreach (RoomThemeDef room in Rooms)
        {
            builder.AppendLine(
                $"  {("Room_" + SanitizeName(room.Name)),-30} " +
                $"at ({room.Rect.xMin}, {room.Rect.yMin})   theme {room.Theme}"
            );
        }

        if (report.Configured == 0)
        {
            builder.AppendLine();
            builder.AppendLine("No tile PNGs found under Assets/_Project/Art/Tilemaps/Tiles.");
            builder.AppendLine("Copy artist tiles into the theme folders, or run:");
            builder.AppendLine("Blackout Below > Tiles > Copy Example Tiles From Docs");
        }

        Debug.Log(builder.ToString());
    }

    private enum RoomKind
    {
        Mandatory,
        Optional,
        Boss,
        Corridor
    }

    private readonly struct RoomThemeDef
    {
        public readonly string Name;
        public readonly RectInt Rect;
        public readonly RoomKind Kind;
        public readonly string Theme;

        public RoomThemeDef(string name, RectInt rect, RoomKind kind, string theme)
        {
            Name = name;
            Rect = rect;
            Kind = kind;
            Theme = theme;
        }
    }

    private sealed class TileImportReport
    {
        public int Configured;
        public int Sheets;
        public int SlicedTiles;
        public int Skipped;
        public int Failed;
    }
}
