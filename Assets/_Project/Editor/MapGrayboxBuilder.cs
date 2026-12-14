using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class MapGrayboxBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/SampleScene.unity";
    private const string ArtFolder = "Assets/_Project/Art/Graybox";
    private const string PlaceholderFolder = "Assets/_Project/Art/Placeholders";
    private const string RootName = "MAP_GRAYBOX";
    private const string LabelsRootName = "MAP_LABELS";
    private const int PixelsPerUnit = 32;

    private static readonly Vector2 PlayerSpawn = new Vector2(7f, 9f);

    // Layout follows Docs/Memory/images/Blackout_Below_Map_v3.png.
    // Rooms are scaled so a 32x64 Marco has 3-tile corridors and 3-tile doorways.
    private static readonly RoomDef[] Rooms =
    {
        new RoomDef("Entrance",              new RectInt(2, 5, 14, 10),   RoomKind.Mandatory),
        new RoomDef("Locker Room",           new RectInt(23, 2, 15, 7),   RoomKind.Optional),
        new RoomDef("Crate Room",            new RectInt(47, 5, 15, 10),  RoomKind.Mandatory, new Vector2(0f, 2f)),
        new RoomDef("S1 Intake & Cooling",   new RectInt(35, 17, 21, 14), RoomKind.Mandatory),
        new RoomDef("S2 Generator Hall",     new RectInt(2, 19, 20, 14),  RoomKind.Mandatory),
        new RoomDef("Infirmary",             new RectInt(23, 23, 11, 9),  RoomKind.Optional),
        new RoomDef("Maintenance Office",    new RectInt(35, 34, 14, 10), RoomKind.Optional),
        new RoomDef("Utility Room",          new RectInt(2, 41, 17, 13),  RoomKind.Mandatory),
        new RoomDef("Hub Corridor",          new RectInt(20, 45, 66, 4),  RoomKind.Corridor),
        new RoomDef("S3 Control Wing",       new RectInt(21, 59, 32, 11), RoomKind.Mandatory),
        new RoomDef("Ventilation Hall",      new RectInt(21, 50, 27, 8),  RoomKind.Optional),
        new RoomDef("Workshop",              new RectInt(51, 34, 13, 10), RoomKind.Optional),
        new RoomDef("Dormitory",             new RectInt(52, 74, 22, 9),  RoomKind.Optional),
        new RoomDef("S4 Lab",                new RectInt(83, 57, 26, 14), RoomKind.Mandatory),
        new RoomDef("S5 Radio Room",         new RectInt(66, 17, 17, 16), RoomKind.Mandatory),
        new RoomDef("S6 Main Reactor",       new RectInt(87, 1, 25, 48),  RoomKind.Boss)
    };

    private static readonly RectInt[] Corridors =
    {
        new RectInt(16, 10, 31, 3),   // Entrance -> Locker -> Crate
        new RectInt(62, 10, 25, 3),   // Crate -> L4 -> Reactor (south door)
        new RectInt(47, 15, 3, 2),    // Crate -> S1
        new RectInt(22, 19, 13, 3),   // S2 -> L1 -> S1
        new RectInt(9, 33, 3, 8),     // S2 -> L2 -> Utility
        new RectInt(70, 33, 3, 12),   // Hub -> Radio
        new RectInt(56, 22, 10, 3),   // S1 -> L3 -> Radio
        new RectInt(53, 62, 30, 3),   // L3 -> Poison Corridor -> Lab
        new RectInt(50, 52, 47, 3),   // Service Duct
        new RectInt(50, 55, 3, 4),    // S3 -> Service Duct
        new RectInt(94, 55, 3, 2),    // Service Duct -> Lab
        new RectInt(75, 49, 3, 3),    // Service Duct -> L3 -> Hub
        new RectInt(31, 70, 3, 7),    // S3 -> L3 -> top corridor
        new RectInt(33, 77, 69, 3),   // top corridor: S3 -> Dormitory -> Lab
        new RectInt(98, 70, 3, 7)     // top corridor -> Lab
    };

    private static readonly RectInt[] DoorFloors =
    {
        new RectInt(29, 9, 3, 1),     // Locker Room doorway
        new RectInt(27, 22, 3, 1),    // Infirmary doorway
        new RectInt(31, 58, 3, 1),    // Ventilation Hall doorway
        new RectInt(19, 45, 1, 4),    // Utility -> Hub
        new RectInt(40, 44, 3, 1),    // Maintenance Office doorway
        new RectInt(56, 44, 3, 1),    // Workshop doorway
        new RectInt(86, 45, 1, 4)     // Hub -> L4 -> Reactor (east door)
    };

    private static readonly GateDef[] Gates =
    {
        new GateDef("L1_Crowbar",        "L1  CROWBAR",       new RectInt(28, 19, 2, 3), new Color(0.95f, 0.55f, 0.18f)),
        new GateDef("L2_Generator",      "L2  GENERATOR",     new RectInt(9, 36, 3, 1),  new Color(0.95f, 0.78f, 0.20f)),
        new GateDef("L3_Control_S3",     "L3  CONTROL PANEL", new RectInt(31, 72, 3, 1), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L3_Control_Poison", "L3  CONTROL PANEL", new RectInt(55, 62, 2, 3), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L3_Control_Radio",  "L3  CONTROL PANEL", new RectInt(60, 22, 2, 3), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L3_Control_Service","L3  CONTROL PANEL", new RectInt(75, 50, 3, 1), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L4_Radio_Hub",      "L4  RADIO",         new RectInt(86, 45, 1, 4), new Color(0.85f, 0.35f, 0.80f)),
        new GateDef("L4_Radio_Crate",    "L4  RADIO",         new RectInt(80, 10, 1, 3), new Color(0.85f, 0.35f, 0.80f))
    };

    private static readonly MarkerDef[] Markers =
    {
        new MarkerDef("PlayerSpawn",       new Vector2(7f, 9f),      MarkerKind.Player),
        new MarkerDef("BatSpawn_01",       new Vector2(7f, 27f),     MarkerKind.Bat),
        new MarkerDef("BatSpawn_02",       new Vector2(30f, 53f),    MarkerKind.Bat),
        new MarkerDef("BatSpawn_03",       new Vector2(100f, 23f),   MarkerKind.Bat),
        new MarkerDef("Patrol_S2_A",       new Vector2(6f, 30f),     MarkerKind.Patrol),
        new MarkerDef("Patrol_S2_B",       new Vector2(17f, 22f),    MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_A",      new Vector2(32f, 47f),    MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_B",      new Vector2(72f, 47f),    MarkerKind.Patrol),
        new MarkerDef("Patrol_Lab_A",      new Vector2(100f, 60f),   MarkerKind.Patrol),
        new MarkerDef("Patrol_Reactor_A",  new Vector2(100f, 10f),   MarkerKind.Patrol),
        new MarkerDef("NoiseNode_S2_01",   new Vector2(13f, 25f),    MarkerKind.Noise),
        new MarkerDef("NoiseNode_Hub_01",  new Vector2(40f, 47f),    MarkerKind.Noise),
        new MarkerDef("NoiseNode_Hub_02",  new Vector2(60f, 47f),    MarkerKind.Noise),
        new MarkerDef("Checkpoint_CP1",    new Vector2(7f, 23f),     MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP2",    new Vector2(42f, 65f),    MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP3",    new Vector2(100f, 66f),   MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP4",    new Vector2(98f, 38f),    MarkerKind.Checkpoint)
    };

    private static readonly Vector2Int[] Crates =
    {
        new Vector2Int(50, 8),
        new Vector2Int(53, 8),
        new Vector2Int(56, 11),
        new Vector2Int(30, 5),
        new Vector2Int(6, 44),
        new Vector2Int(5, 22)
    };

    private static readonly Color FloorMandatory = new Color32(52, 62, 74, 255);
    private static readonly Color FloorOptional = new Color32(64, 54, 49, 255);
    private static readonly Color FloorBoss = new Color32(67, 40, 44, 255);
    private static readonly Color FloorCorridor = new Color32(42, 49, 58, 255);
    private static readonly Color WallColor = new Color32(20, 24, 31, 255);

    private const string AutoBuildFlagPath = "Temp/auto-build-graybox.flag";

    [MenuItem("Blackout Below/Map/Build Graybox Outline")]
    public static void BuildFromMenu()
    {
        if (!EditorUtility.DisplayDialog(
                "Build Graybox Outline",
                "This rebuilds the generated MAP_GRAYBOX and MAP_LABELS objects in SampleScene.\n\n" +
                "Manual edits inside those generated objects will be replaced. Continue?",
                "Build",
                "Cancel"))
            return;

        Build();
    }

    // Lets the editor apply the map once after the project is opened from a script/agent.
    // Create Temp/auto-build-graybox.flag, then launch Unity normally. The flag stays until
    // a build succeeds, so a domain reload during startup cannot swallow the request.
    [InitializeOnLoadMethod]
    private static void AutoBuildIfFlagged()
    {
        if (!File.Exists(AutoBuildFlagPath)) return;
        EditorApplication.delayCall += TryAutoBuildFromFlag;
    }

    private static void TryAutoBuildFromFlag()
    {
        if (!File.Exists(AutoBuildFlagPath)) return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoBuildFromFlag;
            return;
        }

        try
        {
            Build();
            File.Delete(AutoBuildFlagPath);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    // Used by Unity batch mode:
    // Unity.exe -batchmode -quit -projectPath . -executeMethod MapGrayboxBuilder.BuildBatch
    public static void BuildBatch()
    {
        try
        {
            Build();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void Build()
    {
        EnsureFolders();
        EnsureLayersAndTags();
        EnsureTargetScene();

        TileBase floorMandatory = CreateFloorTile("floor_mandatory", FloorMandatory);
        TileBase floorOptional = CreateFloorTile("floor_optional", FloorOptional);
        TileBase floorBoss = CreateFloorTile("floor_boss", FloorBoss);
        TileBase floorCorridor = CreateFloorTile("floor_corridor", FloorCorridor);
        TileBase wallTile = CreateWallTile();

        Sprite marcoSprite = CreateMarcoSprite();
        Sprite squareSprite = CreateSquareSprite();
        Sprite diamondSprite = CreateMarkerSprite("marker_diamond", true);
        Sprite circleSprite = CreateMarkerSprite("marker_circle", false);
        PhysicsMaterial2D playerMaterial = CreatePlayerPhysicsMaterial();

        CleanGeneratedObjects();
        RemoveBrokenLightComponents();

        MapLayout layout = BuildLayout();
        CreateMap(layout, floorMandatory, floorOptional, floorBoss, floorCorridor, wallTile, squareSprite);
        CreateCrates(squareSprite);
        CreateMarkers(diamondSprite, circleSprite, squareSprite);
        CreateMapLabels(layout);
        SetupPlayer(marcoSprite, playerMaterial);
        SetupCamera();
        GeneratePreview(layout);
        ValidateLayout(layout);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Blackout Below graybox built. " +
            $"Floor cells: {layout.Floor.Count}, wall cells: {layout.Walls.Count}, " +
            $"rooms: {Rooms.Length}, gates: {Gates.Length}. " +
            "Preview: Docs/MapOutline_Preview.svg"
        );
    }

    private static void EnsureFolders()
    {
        EnsureAssetFolder("Assets/_Project/Art");
        EnsureAssetFolder(ArtFolder);
        EnsureAssetFolder(PlaceholderFolder);
        EnsureAssetFolder("Assets/_Project/Editor");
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

    private static void EnsureTargetScene()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    private static void EnsureLayersAndTags()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        string[] requiredLayers =
        {
            "Player", "Bat", "Obstacle", "LowObstacle", "Interactable", "Pickup", "HidingSpot"
        };

        foreach (string layerName in requiredLayers)
        {
            if (FindLayerIndex(layers, layerName) >= 0) continue;

            int emptyIndex = -1;
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    emptyIndex = i;
                    break;
                }
            }

            if (emptyIndex < 0)
            {
                Debug.LogWarning($"No empty Unity layer available for '{layerName}'.");
                continue;
            }

            layers.GetArrayElementAtIndex(emptyIndex).stringValue = layerName;
        }

        SerializedProperty tags = tagManager.FindProperty("tags");
        if (!HasTag(tags, "Player"))
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
        }

        tagManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    private static int FindLayerIndex(SerializedProperty layers, string layerName)
    {
        for (int i = 0; i < layers.arraySize; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                return i;
        }

        return -1;
    }

    private static bool HasTag(SerializedProperty tags, string tagName)
    {
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tagName)
                return true;
        }

        return false;
    }

    private static int Layer(string name)
    {
        int layer = LayerMask.NameToLayer(name);
        return layer >= 0 ? layer : 0;
    }

    private static void CleanGeneratedObjects()
    {
        DestroyObjectImmediate(RootName);
        DestroyObjectImmediate(LabelsRootName);
    }

    private static void DestroyObjectImmediate(string objectName)
    {
        GameObject existing = FindSceneObject(objectName);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        GameObject[] allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(
            FindObjectsInactive.Include
        );

        foreach (GameObject go in allObjects)
        {
            if (go.name == objectName && go.transform.parent == null)
                return go;
        }

        return null;
    }

    private static void RemoveBrokenLightComponents()
    {
        GameObject[] allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(
            FindObjectsInactive.Include
        );

        foreach (GameObject go in allObjects)
        {
            if (go.name != "Global Light 2D") continue;

            PlayerMovement movement = go.GetComponent<PlayerMovement>();
            if (movement != null)
                UnityEngine.Object.DestroyImmediate(movement);

            Rigidbody2D body = go.GetComponent<Rigidbody2D>();
            if (body != null)
                UnityEngine.Object.DestroyImmediate(body);
        }
    }

    private static MapLayout BuildLayout()
    {
        MapLayout layout = new MapLayout();

        foreach (RoomDef room in Rooms)
        {
            for (int x = room.Rect.xMin; x < room.Rect.xMax; x++)
            for (int y = room.Rect.yMin; y < room.Rect.yMax; y++)
                layout.Floor.Add(new Vector2Int(x, y));
        }

        foreach (RectInt corridor in Corridors)
        {
            for (int x = corridor.xMin; x < corridor.xMax; x++)
            for (int y = corridor.yMin; y < corridor.yMax; y++)
                layout.Floor.Add(new Vector2Int(x, y));
        }

        foreach (RectInt door in DoorFloors)
        {
            for (int x = door.xMin; x < door.xMax; x++)
            for (int y = door.yMin; y < door.yMax; y++)
                layout.Floor.Add(new Vector2Int(x, y));
        }

        foreach (Vector2Int cell in layout.Floor)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                Vector2Int neighbor = new Vector2Int(cell.x + dx, cell.y + dy);
                if (!layout.Floor.Contains(neighbor))
                    layout.Walls.Add(neighbor);
            }
        }

        layout.Rooms.AddRange(Rooms);
        return layout;
    }

    private static void CreateMap(
        MapLayout layout,
        TileBase floorMandatory,
        TileBase floorOptional,
        TileBase floorBoss,
        TileBase floorCorridor,
        TileBase wallTile,
        Sprite squareSprite)
    {
        GameObject root = new GameObject(RootName);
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
        wallObject.layer = Layer("Obstacle");
        Tilemap walls = wallObject.AddComponent<Tilemap>();
        TilemapRenderer wallRenderer = wallObject.AddComponent<TilemapRenderer>();
        wallRenderer.mode = TilemapRenderer.Mode.Chunk;
        wallRenderer.sortingOrder = 2;

        foreach (RoomDef room in Rooms)
        {
            TileBase tile = room.Kind switch
            {
                RoomKind.Optional => floorOptional,
                RoomKind.Boss => floorBoss,
                RoomKind.Corridor => floorCorridor,
                _ => floorMandatory
            };

            PaintRect(floor, room.Rect, tile);
        }

        foreach (RectInt corridor in Corridors)
            PaintRect(floor, corridor, floorCorridor);

        foreach (RectInt door in DoorFloors)
            PaintRect(floor, door, floorCorridor);

        foreach (Vector2Int cell in layout.Walls)
            walls.SetTile(new Vector3Int(cell.x, cell.y, 0), wallTile);

        floor.CompressBounds();
        walls.CompressBounds();
        floor.RefreshAllTiles();
        walls.RefreshAllTiles();

        Rigidbody2D wallBody = wallObject.AddComponent<Rigidbody2D>();
        wallBody.bodyType = RigidbodyType2D.Static;

        TilemapCollider2D wallCollider = wallObject.AddComponent<TilemapCollider2D>();
        wallCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

        CompositeCollider2D composite = wallObject.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
        composite.GenerateGeometry();

        CreateLockedDoors(root.transform, squareSprite);
    }

    private static void PaintRect(Tilemap tilemap, RectInt rect, TileBase tile)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
        for (int y = rect.yMin; y < rect.yMax; y++)
            tilemap.SetTile(new Vector3Int(x, y, 0), tile);
    }

    private static void CreateLockedDoors(Transform root, Sprite squareSprite)
    {
        GameObject doorRoot = new GameObject("LOCKED_DOORS");
        doorRoot.transform.SetParent(root, false);

        foreach (GateDef gate in Gates)
        {
            Vector2 center = gate.Cells.center;
            Vector2 size = new Vector2(gate.Cells.width, gate.Cells.height);

            GameObject door = new GameObject(gate.Id);
            door.transform.SetParent(doorRoot.transform, false);
            door.transform.position = new Vector3(center.x, center.y, 0f);
            door.layer = Layer("Obstacle");

            SpriteRenderer renderer = door.AddComponent<SpriteRenderer>();
            renderer.sprite = squareSprite;
            renderer.color = gate.Color;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.sortingOrder = 5;

            BoxCollider2D collider = door.AddComponent<BoxCollider2D>();
            collider.size = size;

            // Graybox walkthrough pass: gates are visual placeholders for now, so the
            // whole map can be inspected on foot. Lock behavior gets enabled with gameplay.
            collider.enabled = false;
        }
    }

    private static void CreateCrates(Sprite squareSprite)
    {
        GameObject root = FindSceneObject(RootName);
        if (root == null) return;

        GameObject crateRoot = new GameObject("LOW_OBSTACLES");
        crateRoot.transform.SetParent(root.transform, false);

        for (int i = 0; i < Crates.Length; i++)
        {
            Vector2Int cell = Crates[i];
            GameObject crate = new GameObject($"Crate_{i + 1:00}");
            crate.transform.SetParent(crateRoot.transform, false);
            crate.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
            crate.layer = Layer("LowObstacle");

            SpriteRenderer renderer = crate.AddComponent<SpriteRenderer>();
            renderer.sprite = squareSprite;
            renderer.color = new Color(0.45f, 0.30f, 0.18f);
            renderer.sortingOrder = 4;

            BoxCollider2D collider = crate.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }
    }

    private static void CreateMarkers(Sprite diamond, Sprite circle, Sprite square)
    {
        GameObject root = FindSceneObject(RootName);
        if (root == null) return;

        GameObject markerRoot = new GameObject("MARKERS");
        markerRoot.transform.SetParent(root.transform, false);

        foreach (MarkerDef marker in Markers)
        {
            GameObject go = new GameObject(marker.Name);
            go.transform.SetParent(markerRoot.transform, false);
            go.transform.position = new Vector3(marker.Position.x, marker.Position.y, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = marker.Kind switch
            {
                MarkerKind.Checkpoint => square,
                MarkerKind.Patrol => circle,
                _ => diamond
            };
            renderer.color = marker.Kind switch
            {
                MarkerKind.Player => new Color(0.25f, 0.95f, 0.50f),
                MarkerKind.Bat => new Color(0.95f, 0.28f, 0.28f),
                MarkerKind.Patrol => new Color(0.95f, 0.78f, 0.20f),
                MarkerKind.Noise => new Color(0.35f, 0.85f, 0.95f),
                MarkerKind.Checkpoint => new Color(0.30f, 0.55f, 0.95f),
                _ => Color.white
            };
            renderer.sortingOrder = 6;

            go.transform.localScale = marker.Kind switch
            {
                MarkerKind.Checkpoint => new Vector3(1.6f, 1.6f, 1f),
                MarkerKind.Player => new Vector3(1.5f, 1.5f, 1f),
                _ => new Vector3(1.2f, 1.2f, 1f)
            };

            if (marker.Kind == MarkerKind.Checkpoint)
            {
                CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 0.85f;
                go.layer = Layer("Interactable");
            }
        }

    }

    private static void CreateMapLabels(MapLayout layout)
    {
        GameObject labelsRoot = new GameObject(LabelsRootName);
        labelsRoot.AddComponent<EditorOnlyVisual>();

        int labelIndex = 0;
        foreach (RoomDef room in layout.Rooms)
        {
            Vector2 center = room.Rect.center + room.LabelOffset;
            string label = room.Name;
            Color color = room.Kind switch
            {
                RoomKind.Optional => new Color(0.88f, 0.78f, 0.66f, 0.90f),
                RoomKind.Boss => new Color(1.00f, 0.55f, 0.58f, 0.95f),
                RoomKind.Corridor => new Color(0.70f, 0.78f, 0.88f, 0.80f),
                _ => new Color(0.82f, 0.90f, 1.00f, 0.92f)
            };

            CreateWorldText(
                labelsRoot.transform,
                $"LABEL_Room_{labelIndex++:00}",
                label,
                new Vector3(center.x, center.y, -1f),
                0.115f,
                color
            );
        }

        foreach (GateDef gate in Gates)
        {
            Vector2 center = gate.Cells.center;
            CreateWorldText(
                labelsRoot.transform,
                $"LABEL_{gate.Id}",
                gate.Label,
                new Vector3(center.x, center.y + (gate.Cells.height * 0.5f) + 0.55f, -1f),
                0.085f,
                new Color(1f, 0.90f, 0.62f, 1f)
            );
        }

        CreateWorldText(
            labelsRoot.transform,
            "LABEL_PlayerSpawn",
            "START",
            new Vector3(PlayerSpawn.x, PlayerSpawn.y - 1.1f, -1f),
            0.075f,
            new Color(0.45f, 1f, 0.62f, 1f)
        );
    }

    private static void CreateWorldText(
        Transform parent,
        string name,
        string text,
        Vector3 position,
        float characterSize,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        TextMesh textMesh = go.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = 64;
        textMesh.characterSize = characterSize;
        textMesh.color = color;
        textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (textMesh.font != null)
            renderer.sharedMaterial = textMesh.font.material;
        renderer.sortingOrder = 100;
    }

    private static void SetupPlayer(Sprite marcoSprite, PhysicsMaterial2D playerMaterial)
    {
        GameObject player = GameObject.Find("Marco");
        if (player == null)
        {
            player = new GameObject("Marco");
            player.AddComponent<PlayerMovement>();
        }

        player.transform.position = new Vector3(PlayerSpawn.x, PlayerSpawn.y, 0f);
        player.transform.localScale = Vector3.one;
        player.layer = Layer("Player");
        try
        {
            player.tag = "Player";
        }
        catch (UnityException)
        {
            // The tag is created by EnsureLayersAndTags; this is only a safety net.
        }

        SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = player.AddComponent<SpriteRenderer>();
        renderer.sprite = marcoSprite;
        renderer.color = Color.white;
        renderer.flipX = false;
        renderer.sortingOrder = 10;

        BoxCollider2D collider = player.GetComponent<BoxCollider2D>();
        if (collider == null) collider = player.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.70f, 0.25f);
        collider.offset = new Vector2(0f, 0.125f);
        collider.edgeRadius = 0.02f;
        collider.sharedMaterial = playerMaterial;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body == null) body = player.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private static void SetupCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.orthographic = true;
        camera.orthographicSize = 5.625f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.015f, 0.020f, 0.028f, 1f);
        camera.transform.position = new Vector3(PlayerSpawn.x, PlayerSpawn.y + 1f, -10f);

        GameObject player = GameObject.Find("Marco");
        CameraFollow follow = camera.GetComponent<CameraFollow>();
        if (follow == null) follow = camera.gameObject.AddComponent<CameraFollow>();
        if (player != null)
            follow.SetTarget(player.transform);
    }

    private static void GeneratePreview(MapLayout layout)
    {
        string docsFolder = Path.Combine(Application.dataPath, "..", "Docs");
        Directory.CreateDirectory(docsFolder);

        int minX = layout.Walls.Min(cell => cell.x);
        int maxX = layout.Walls.Max(cell => cell.x);
        int minY = layout.Walls.Min(cell => cell.y);
        int maxY = layout.Walls.Max(cell => cell.y);
        const int cellSize = 10;
        const int padding = 34;
        const int legendHeight = 148;
        int width = (maxX - minX + 1) * cellSize + padding * 2;
        int height = (maxY - minY + 1) * cellSize + padding + legendHeight;

        StringBuilder svg = new StringBuilder();
        svg.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">");
        svg.AppendLine("<rect width=\"100%\" height=\"100%\" fill=\"#0b0f15\"/>");
        svg.AppendLine($"<text x=\"{padding}\" y=\"24\" fill=\"#e8eef7\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"18\" font-weight=\"700\">BLACKOUT BELOW — MAP OUTLINE v2</text>");
        svg.AppendLine($"<text x=\"{padding}\" y=\"45\" fill=\"#8ea0b8\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"11\">Tiles: 32×32 · PPU 32 · Marco: 32×64 · Doorways: 3 tiles · Branch corridors: 3 tiles · Hub: 4 tiles</text>");

        int offsetY = 60;
        int mapHeight = (maxY - minY + 1) * cellSize;
        int originX = padding;
        int originY = offsetY;

        foreach (RoomDef room in Rooms)
        {
            string fill = room.Kind switch
            {
                RoomKind.Optional => "#40362f",
                RoomKind.Boss => "#43282c",
                RoomKind.Corridor => "#2a313a",
                _ => "#343e4a"
            };

            AppendRect(svg, room.Rect, cellSize, originX, originY, minX, maxY, fill);
        }

        foreach (RectInt corridor in Corridors)
            AppendRect(svg, corridor, cellSize, originX, originY, minX, maxY, "#2a313a");

        foreach (RectInt door in DoorFloors)
            AppendRect(svg, door, cellSize, originX, originY, minX, maxY, "#394450");

        foreach (Vector2Int wall in layout.Walls)
        {
            int x = originX + (wall.x - minX) * cellSize;
            int y = originY + (maxY - wall.y) * cellSize;
            svg.AppendLine($"<rect x=\"{x}\" y=\"{y}\" width=\"{cellSize}\" height=\"{cellSize}\" fill=\"#14181f\"/>");
        }

        foreach (GateDef gate in Gates)
        {
            float x = originX + (gate.Cells.xMin - minX) * cellSize;
            float y = originY + (maxY - gate.Cells.yMax) * cellSize;
            float w = gate.Cells.width * cellSize;
            float h = gate.Cells.height * cellSize;
            string color = ColorUtility.ToHtmlStringRGB(gate.Color);
            svg.AppendLine($"<rect x=\"{x}\" y=\"{y}\" width=\"{w}\" height=\"{h}\" fill=\"#{color}\" stroke=\"#0b0f15\" stroke-width=\"2\"/>");
        }

        foreach (MarkerDef marker in Markers)
        {
            if (marker.Kind == MarkerKind.Player) continue;

            float mx = originX + (marker.Position.x - minX) * cellSize;
            float my = originY + (maxY - marker.Position.y) * cellSize;

            switch (marker.Kind)
            {
                case MarkerKind.Bat:
                    svg.AppendLine($"<polygon points=\"{mx:F1},{my - 5:F1} {mx + 5:F1},{my:F1} {mx:F1},{my + 5:F1} {mx - 5:F1},{my:F1}\" fill=\"#f24a4a\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.Patrol:
                    svg.AppendLine($"<circle cx=\"{mx:F1}\" cy=\"{my:F1}\" r=\"4\" fill=\"#f2c733\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.Noise:
                    svg.AppendLine($"<circle cx=\"{mx:F1}\" cy=\"{my:F1}\" r=\"5\" fill=\"none\" stroke=\"#59d9f2\" stroke-width=\"2\"/>");
                    break;
                case MarkerKind.Checkpoint:
                    svg.AppendLine($"<rect x=\"{mx - 4:F1}\" y=\"{my - 4:F1}\" width=\"8\" height=\"8\" fill=\"#4d8cf2\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
            }
        }

        foreach (RoomDef room in Rooms)
        {
            Vector2 labelPosition = room.Rect.center + room.LabelOffset;
            float cx = originX + ((labelPosition.x - minX) * cellSize);
            float cy = originY + ((maxY - labelPosition.y) * cellSize);
            string color = room.Kind switch
            {
                RoomKind.Optional => "#d7c1a8",
                RoomKind.Boss => "#ff9ba4",
                RoomKind.Corridor => "#b8c6da",
                _ => "#d7e8ff"
            };
            svg.AppendLine($"<text x=\"{cx:F1}\" y=\"{cy:F1}\" fill=\"{color}\" text-anchor=\"middle\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"11\" font-weight=\"600\">{EscapeXml(room.Name)}</text>");
        }

        foreach (GateDef gate in Gates)
        {
            float x = originX + (gate.Cells.xMin - minX) * cellSize;
            float y = originY + (maxY - gate.Cells.yMax) * cellSize;
            float w = gate.Cells.width * cellSize;
            float h = gate.Cells.height * cellSize;
            string color = ColorUtility.ToHtmlStringRGB(gate.Color);
            svg.AppendLine($"<text x=\"{x + w / 2f:F1}\" y=\"{y - 4}\" fill=\"#{color}\" text-anchor=\"middle\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"9\" font-weight=\"700\">{EscapeXml(gate.Id.Split('_')[0])}</text>");
        }

        float spawnX = originX + ((PlayerSpawn.x - minX) * cellSize);
        float spawnY = originY + ((maxY - PlayerSpawn.y) * cellSize);
        svg.AppendLine($"<circle cx=\"{spawnX:F1}\" cy=\"{spawnY:F1}\" r=\"7\" fill=\"#39e079\" stroke=\"#0b0f15\" stroke-width=\"2\"/>");
        svg.AppendLine($"<text x=\"{spawnX:F1}\" y=\"{spawnY + 17:F1}\" fill=\"#8ff0b4\" text-anchor=\"middle\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"10\" font-weight=\"700\">START</text>");

        int legendY = offsetY + mapHeight + 24;
        string[] legend =
        {
            "Blue-gray = mandatory room    Brown = optional room    Red = boss arena",
            "Colored slabs = L1 crowbar · L2 generator · L3 control panel · L4 radio",
            "Markers: green start · red diamond bat spawn · yellow patrol · cyan ring noise · blue checkpoint",
            "Flow: Entrance → Locker → Crate → S1 → L1 → S2 → L2 → Utility → Hub → S3 → L3 → Lab",
            "Hub → Radio → L4 → Reactor. Radio also links to S1. Dormitory bridges S3 and Lab."
        };

        for (int i = 0; i < legend.Length; i++)
        {
            svg.AppendLine($"<text x=\"{padding}\" y=\"{legendY + i * 19}\" fill=\"#aab9cc\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"11\">{EscapeXml(legend[i])}</text>");
        }

        svg.AppendLine("</svg>");
        File.WriteAllText(Path.Combine(docsFolder, "MapOutline_Preview.svg"), svg.ToString());
    }

    private static void AppendRect(
        StringBuilder svg,
        RectInt rect,
        int cellSize,
        int originX,
        int originY,
        int minX,
        int maxY,
        string fill)
    {
        int x = originX + (rect.xMin - minX) * cellSize;
        int y = originY + (maxY - rect.yMax) * cellSize;
        int w = rect.width * cellSize;
        int h = rect.height * cellSize;
        svg.AppendLine($"<rect x=\"{x}\" y=\"{y}\" width=\"{w}\" height=\"{h}\" fill=\"{fill}\"/>");
    }

    private static string EscapeXml(string text)
    {
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }

    private static void ValidateLayout(MapLayout layout)
    {
        StringBuilder report = new StringBuilder();
        int errorCount = 0;
        int warningCount = 0;

        void ReportError(string message)
        {
            errorCount++;
            report.AppendLine($"ERROR: {message}");
            Debug.LogError(message);
        }

        void ReportWarning(string message)
        {
            warningCount++;
            report.AppendLine($"WARNING: {message}");
            Debug.LogWarning(message);
        }

        report.AppendLine("BLACKOUT BELOW — MAP OUTLINE VALIDATION");
        report.AppendLine($"Floor cells: {layout.Floor.Count}");
        report.AppendLine($"Wall cells: {layout.Walls.Count}");
        report.AppendLine();

        Vector2Int spawnCell = new Vector2Int(
            Mathf.FloorToInt(PlayerSpawn.x),
            Mathf.FloorToInt(PlayerSpawn.y)
        );

        if (!layout.Floor.Contains(spawnCell))
            ReportError($"Player spawn cell {spawnCell} is not floor.");
        else
            report.AppendLine($"Player spawn: {spawnCell} (floor)");

        if (layout.Walls.Overlaps(layout.Floor))
            ReportError("Wall cells overlap floor cells.");

        report.AppendLine();
        report.AppendLine("Rooms:");
        foreach (RoomDef room in Rooms)
        {
            Vector2Int cell = new Vector2Int(
                Mathf.FloorToInt(room.Rect.center.x),
                Mathf.FloorToInt(room.Rect.center.y)
            );
            bool floor = layout.Floor.Contains(cell);
            report.AppendLine($"  {room.Name,-24} rect={room.Rect} center={cell} floor={floor}");

            if (!floor)
                ReportError($"Room center is not floor: {room.Name}");
        }

        for (int i = 0; i < Rooms.Length; i++)
        for (int j = i + 1; j < Rooms.Length; j++)
        {
            if (Rooms[i].Rect.Overlaps(Rooms[j].Rect))
                ReportError($"Rooms overlap: {Rooms[i].Name} and {Rooms[j].Name}");
        }

        HashSet<Vector2Int> visited = FloodFill(layout, spawnCell);
        int unreachable = layout.Floor.Count(cell => !visited.Contains(cell));

        report.AppendLine();
        report.AppendLine($"Reachable floor cells: {visited.Count}/{layout.Floor.Count}");
        report.AppendLine($"Unreachable floor cells: {unreachable}");

        if (unreachable > 0)
        {
            string sample = string.Join(
                ", ",
                layout.Floor.Where(cell => !visited.Contains(cell)).Take(12)
            );
            ReportWarning($"There are {unreachable} unreachable floor cells. First cells: {sample}");
        }

        report.AppendLine();
        report.AppendLine("Room reachability:");
        foreach (RoomDef room in Rooms)
        {
            Vector2Int cell = new Vector2Int(
                Mathf.FloorToInt(room.Rect.center.x),
                Mathf.FloorToInt(room.Rect.center.y)
            );
            bool reachable = visited.Contains(cell);
            report.AppendLine($"  {room.Name,-24} reachable={reachable}");

            if (!reachable)
                ReportError($"Room is not reachable from spawn: {room.Name}");
        }

        report.AppendLine();
        report.AppendLine("Gates:");
        foreach (GateDef gate in Gates)
        {
            report.AppendLine($"  {gate.Id,-18} cells={gate.Cells}");

            foreach (Vector2Int cell in EnumerateRect(gate.Cells))
            {
                if (!layout.Floor.Contains(cell))
                    ReportError($"Gate {gate.Id} covers a non-floor cell at {cell}.");
            }
        }

        for (int i = 0; i < Gates.Length; i++)
        for (int j = i + 1; j < Gates.Length; j++)
        {
            if (Gates[i].Cells.Overlaps(Gates[j].Cells))
                ReportError($"Gates overlap: {Gates[i].Id} and {Gates[j].Id}");
        }

        report.AppendLine();
        report.AppendLine("Door floors:");
        foreach (RectInt door in DoorFloors)
        {
            report.AppendLine($"  {door}");

            foreach (Vector2Int cell in EnumerateRect(door))
            {
                if (!layout.Floor.Contains(cell))
                    ReportError($"Door floor covers a non-floor cell at {cell}.");
            }
        }

        report.AppendLine();
        report.AppendLine("Markers:");
        foreach (MarkerDef marker in Markers)
        {
            Vector2Int cell = new Vector2Int(
                Mathf.FloorToInt(marker.Position.x),
                Mathf.FloorToInt(marker.Position.y)
            );
            bool floor = layout.Floor.Contains(cell);
            report.AppendLine($"  {marker.Name,-24} cell={cell} floor={floor}");

            if (!floor)
                ReportWarning($"Marker is not on floor: {marker.Name} at {marker.Position}");
        }

        report.AppendLine();
        report.AppendLine($"Summary: {errorCount} error(s), {warningCount} warning(s).");

        string docsFolder = Path.Combine(Application.dataPath, "..", "Docs");
        Directory.CreateDirectory(docsFolder);
        File.WriteAllText(Path.Combine(docsFolder, "MapOutline_Validation.txt"), report.ToString());
        Debug.Log(report.ToString());
    }

    private static IEnumerable<Vector2Int> EnumerateRect(RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
        for (int y = rect.yMin; y < rect.yMax; y++)
            yield return new Vector2Int(x, y);
    }

    private static HashSet<Vector2Int> FloodFill(MapLayout layout, Vector2Int start)
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        if (!layout.Floor.Contains(start)) return visited;

        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            Vector2Int[] neighbors =
            {
                cell + Vector2Int.up,
                cell + Vector2Int.down,
                cell + Vector2Int.left,
                cell + Vector2Int.right
            };

            foreach (Vector2Int neighbor in neighbors)
            {
                if (!layout.Floor.Contains(neighbor) || visited.Contains(neighbor)) continue;
                visited.Add(neighbor);
                queue.Enqueue(neighbor);
            }
        }

        return visited;
    }

    private static TileBase CreateFloorTile(string name, Color color)
    {
        string texturePath = $"{ArtFolder}/{name}.png";
        string tilePath = $"{ArtFolder}/tile_{name}.asset";
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);

        Color border = Color.Lerp(color, Color.black, 0.28f);
        Color inner = Color.Lerp(color, Color.white, 0.035f);

        for (int x = 0; x < 32; x++)
        for (int y = 0; y < 32; y++)
        {
            Color pixel = color;
            if (x == 0 || y == 0 || x == 31 || y == 31)
                pixel = border;
            else if (x == 1 || y == 1 || x == 30 || y == 30)
                pixel = inner;
            texture.SetPixel(x, y, pixel);
        }

        texture.Apply();
        WriteTexture(texturePath, texture);
        SetSpriteImport(texturePath, SpriteAlignment.Center, false);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, tilePath);
        }

        tile.sprite = sprite;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    private static TileBase CreateWallTile()
    {
        string texturePath = $"{ArtFolder}/wall.png";
        string tilePath = $"{ArtFolder}/tile_wall.asset";
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);

        Color baseColor = WallColor;
        Color border = new Color32(11, 14, 19, 255);
        Color topEdge = new Color32(34, 41, 52, 255);
        Color brickLine = new Color32(26, 32, 41, 255);

        for (int x = 0; x < 32; x++)
        for (int y = 0; y < 32; y++)
        {
            Color pixel = baseColor;
            if (x == 0 || y == 0 || x == 31 || y == 31)
                pixel = border;
            else if (y >= 28)
                pixel = topEdge;
            else if (y == 16 || (x == 16 && y > 16) || (x == 8 && y < 16) || (x == 24 && y < 16))
                pixel = brickLine;
            texture.SetPixel(x, y, pixel);
        }

        texture.Apply();
        WriteTexture(texturePath, texture);
        SetSpriteImport(texturePath, SpriteAlignment.Center, false);

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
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
        AssetDatabase.SaveAssets();
        return tile;
    }

    private static Sprite CreateSquareSprite()
    {
        string path = $"{PlaceholderFolder}/gate_square.png";
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);

        for (int x = 0; x < 32; x++)
        for (int y = 0; y < 32; y++)
        {
            Color pixel = Color.white;
            if (x == 0 || y == 0 || x == 31 || y == 31)
                pixel = new Color(0.10f, 0.11f, 0.13f, 1f);
            else if (x == 2 || y == 2 || x == 29 || y == 29)
                pixel = new Color(0.86f, 0.86f, 0.86f, 1f);
            texture.SetPixel(x, y, pixel);
        }

        texture.Apply();
        WriteTexture(path, texture);
        SetSpriteImport(path, SpriteAlignment.Center, false);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite CreateMarkerSprite(string name, bool diamond)
    {
        string path = $"{PlaceholderFolder}/{name}.png";
        Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);

        for (int x = 0; x < 16; x++)
        for (int y = 0; y < 16; y++)
        {
            bool inside;
            if (diamond)
                inside = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) <= 7f;
            else
                inside = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) <= 6.5f;

            texture.SetPixel(x, y, inside ? Color.white : clear);
        }

        texture.Apply();
        WriteTexture(path, texture);
        SetSpriteImport(path, SpriteAlignment.Center, false);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static PhysicsMaterial2D CreatePlayerPhysicsMaterial()
    {
        string path = $"{ArtFolder}/player_physics.physicsMaterial2D";
        PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);

        if (material == null)
        {
            material = new PhysicsMaterial2D("player_physics");
            AssetDatabase.CreateAsset(material, path);
        }

        material.friction = 0f;
        material.bounciness = 0f;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static Sprite CreateMarcoSprite()
    {
        string path = $"{PlaceholderFolder}/marco_placeholder.png";
        Texture2D texture = new Texture2D(32, 64, TextureFormat.RGBA32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);

        for (int x = 0; x < 32; x++)
        for (int y = 0; y < 64; y++)
            texture.SetPixel(x, y, clear);

        FillRect(texture, 10, 0, 5, 17, new Color32(35, 50, 67, 255));
        FillRect(texture, 18, 0, 5, 17, new Color32(28, 42, 57, 255));
        FillRect(texture, 8, 16, 17, 29, new Color32(38, 104, 105, 255));
        FillRect(texture, 10, 43, 13, 14, new Color32(210, 168, 125, 255));
        FillRect(texture, 8, 56, 17, 6, new Color32(24, 28, 35, 255));
        FillRect(texture, 7, 52, 4, 7, new Color32(24, 28, 35, 255));
        FillRect(texture, 22, 52, 4, 7, new Color32(24, 28, 35, 255));
        FillRect(texture, 7, 27, 3, 13, new Color32(28, 45, 56, 255));
        FillRect(texture, 23, 27, 3, 13, new Color32(28, 45, 56, 255));
        FillRect(texture, 24, 19, 5, 3, new Color32(240, 205, 70, 255));

        texture.Apply();
        WriteTexture(path, texture);
        SetSpriteImport(path, SpriteAlignment.BottomCenter, false);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void FillRect(Texture2D texture, int x, int y, int width, int height, Color color)
    {
        for (int px = x; px < x + width; px++)
        for (int py = y; py < y + height; py++)
        {
            if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                texture.SetPixel(px, py, color);
        }
    }

    private static void WriteTexture(string assetPath, Texture2D texture)
    {
        string absolutePath = Path.Combine(
            Application.dataPath,
            assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar)
        );

        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
    }

    private static void SetSpriteImport(string assetPath, SpriteAlignment alignment, bool readWrite)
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
        importer.isReadable = readWrite;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)alignment;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private enum RoomKind
    {
        Mandatory,
        Optional,
        Boss,
        Corridor
    }

    private enum MarkerKind
    {
        Player,
        Bat,
        Patrol,
        Noise,
        Checkpoint
    }

    private readonly struct RoomDef
    {
        public readonly string Name;
        public readonly RectInt Rect;
        public readonly RoomKind Kind;
        public readonly Vector2 LabelOffset;

        public RoomDef(string name, RectInt rect, RoomKind kind, Vector2 labelOffset = default)
        {
            Name = name;
            Rect = rect;
            Kind = kind;
            LabelOffset = labelOffset;
        }
    }

    private readonly struct GateDef
    {
        public readonly string Id;
        public readonly string Label;
        public readonly RectInt Cells;
        public readonly Color Color;

        public GateDef(string id, string label, RectInt cells, Color color)
        {
            Id = id;
            Label = label;
            Cells = cells;
            Color = color;
        }
    }

    private readonly struct MarkerDef
    {
        public readonly string Name;
        public readonly Vector2 Position;
        public readonly MarkerKind Kind;

        public MarkerDef(string name, Vector2 position, MarkerKind kind)
        {
            Name = name;
            Position = position;
            Kind = kind;
        }
    }

    private sealed class MapLayout
    {
        public readonly HashSet<Vector2Int> Floor = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> Walls = new HashSet<Vector2Int>();
        public readonly List<RoomDef> Rooms = new List<RoomDef>();
    }
}
