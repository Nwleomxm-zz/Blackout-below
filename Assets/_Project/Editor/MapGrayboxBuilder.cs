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

    // TEMPORARY: visual walls are turned off so the compact floor layout can be
    // inspected clearly. Flip back to true to restore the room + corridor
    // visual wall pass (the wall-planner code below is untouched).
    private static readonly bool EnableVisualWalls = false;

    private static readonly Vector2 PlayerSpawn = new Vector2(5f, 5f);

    // Layout follows Docs/new propose map/Blackout_Below_Map_v3 (2).png (v3-2)
    // as a compact mini version (smaller room sizes, same topology). Rooms get
    // a visual-only themed north wall band, 3 tiles tall. Corridors are included
    // first: horizontal corridors and the Hub get a 3-tile north band, while
    // vertical corridors get thin 1-tile side walls along their long edges. Wall
    // cells that would overlap existing floor are skipped, which keeps openings
    // clear. There are no wall colliders; an invisible boundary collider still
    // traces the outer floor edge.
    private static readonly RoomDef[] Rooms =
    {
        new RoomDef("Entrance",              new RectInt(1, 1, 10, 8),    RoomKind.Mandatory, "Office_Control"),
        new RoomDef("Locker Room",           new RectInt(12, 9, 10, 6),   RoomKind.Optional,  "Locker_Decon"),
        new RoomDef("Crate Room",            new RectInt(29, 1, 10, 7),   RoomKind.Mandatory, "Locker_Decon"),
        new RoomDef("S1 Intake & Cooling",   new RectInt(22, 16, 16, 8),  RoomKind.Mandatory, "Lab_Medical"),
        new RoomDef("S2 Generator Hall",     new RectInt(1, 16, 14, 8),   RoomKind.Mandatory, "Industrial_Generator"),
        new RoomDef("Infirmary",             new RectInt(15, 21, 6, 5),   RoomKind.Optional,  "Lab_Medical"),
        new RoomDef("Utility Room",          new RectInt(1, 27, 10, 8),   RoomKind.Mandatory, "Industrial_Generator"),
        new RoomDef("Maintenance Office",    new RectInt(12, 33, 12, 5),  RoomKind.Optional,  "Office_Control"),
        new RoomDef("Hub Corridor",          new RectInt(11, 27, 52, 3),  RoomKind.Corridor,  "Corridor_Hub"),
        new RoomDef("S3 Control Wing",       new RectInt(13, 41, 16, 6),  RoomKind.Mandatory, "Office_Control"),
        new RoomDef("Workshop",              new RectInt(31, 35, 6, 5),   RoomKind.Optional,  "Industrial_Generator"),
        new RoomDef("S4 Lab",                new RectInt(47, 41, 14, 8),  RoomKind.Mandatory, "Lab_Medical"),
        new RoomDef("S5 Radio Room",         new RectInt(49, 12, 10, 8),  RoomKind.Mandatory, "Office_Control"),
        new RoomDef("S6 Main Reactor",       new RectInt(65, 16, 22, 12), RoomKind.Boss,      "Industrial_Generator")
    };

    private const int NorthWallHeight = 3;
    private const int CorridorSideWallThickness = 1;
    private const string CorridorWallTheme = "Corridor_Hub";

    private static readonly RectInt[] Corridors =
    {
        new RectInt(11, 3, 18, 3),    // Entrance -> Locker stem -> Crate (west bottom corridor)
        new RectInt(24, 6, 3, 10),    // Crate / bottom corridor -> S1 branch
        new RectInt(39, 3, 28, 3),    // Crate -> L4 bottom -> Reactor-bottom shaft
        new RectInt(67, 3, 3, 13),    // Reactor-bottom shaft into Reactor south wall
        new RectInt(15, 17, 7, 3),    // S2 -> L1 -> S1
        new RectInt(6, 24, 3, 3),     // S2 -> L2 -> Utility
        new RectInt(29, 43, 18, 3),   // S3 -> L3 Poison -> S4
        new RectInt(43, 36, 10, 3),   // Service Duct horizontal
        new RectInt(53, 36, 3, 5),    // Service Duct -> S4
        new RectInt(40, 30, 3, 9),    // Hub -> L3 Service -> Service Duct
        new RectInt(25, 30, 3, 11),   // Hub -> S3 right connector
        new RectInt(14, 38, 3, 3),    // Maintenance -> S3 left connector
        new RectInt(33, 30, 3, 5),    // Hub -> Workshop
        new RectInt(44, 16, 3, 11),   // Hub -> S5 Radio vertical shaft
        new RectInt(44, 13, 5, 3),    // S5 Radio left-wall stub
        new RectInt(60, 21, 3, 6),    // Hub -> L4 -> Reactor-left vertical shaft
        new RectInt(60, 18, 5, 3)     // Reactor-left bottom bar into Reactor west wall
    };

    private static readonly RectInt[] DoorFloors =
    {
        // Locker Room 3-tile entrance stem: x=16..18 runs north
        // from the west bottom corridor (row y=5) through three corridor-tiled
        // rows y=6..8 to the Locker Room floor at y=9. The Locker Room is
        // (12, 9, 10, 6), so the stem is a full 3 tiles long between corridor
        // and room (same 3-tile gap as the Maintenance stubs).
        new RectInt(16, 6, 3, 3),     // Locker Room 3-tile entrance stem

        // Two 3-tile-long stubs linking the Hub Corridor top (row y=30) to the
        // Maintenance Office bottom edge (row y=33), which is (12, 33, 12, 5).
        new RectInt(13, 30, 3, 3),    // Maintenance Office west entrance stub
        new RectInt(19, 30, 3, 3)     // Maintenance Office east entrance stub
    };

    private static readonly GateDef[] Gates =
    {
        new GateDef("L1_Crowbar",         "L1  CROWBAR",       new RectInt(21, 17, 1, 3), new Color(0.95f, 0.55f, 0.18f)),
        new GateDef("L2_Generator",       "L2  GENERATOR",     new RectInt(6, 25, 3, 1), new Color(0.95f, 0.78f, 0.20f)),
        new GateDef("L3_Control_Poison",  "L3  CONTROL PANEL", new RectInt(31, 43, 2, 3), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L3_Control_Service", "L3  CONTROL PANEL", new RectInt(40, 34, 3, 1), new Color(0.25f, 0.65f, 0.95f)),
        new GateDef("L4_Radio_Hub",       "L4  RADIO",         new RectInt(59, 27, 1, 3), new Color(0.85f, 0.35f, 0.80f)),
        new GateDef("L4_Radio_Crate",     "L4  RADIO",         new RectInt(50, 3, 1, 3),  new Color(0.85f, 0.35f, 0.80f))
    };

    private static readonly MarkerDef[] Markers =
    {
        new MarkerDef("PlayerSpawn",         new Vector2(5f, 5f),         MarkerKind.Player),

        // Machine repair points (green diamonds on the mini v3-2 map).
        new MarkerDef("Machine_S3_A",        new Vector2(18f, 42f),       MarkerKind.Machine),
        new MarkerDef("Machine_S3_B",        new Vector2(24f, 43f),       MarkerKind.Machine),
        new MarkerDef("Machine_Utility",     new Vector2(6f, 30f),        MarkerKind.Machine),
        new MarkerDef("Machine_S2",          new Vector2(8f, 19f),        MarkerKind.Machine),
        new MarkerDef("Machine_S5",          new Vector2(54f, 15f),       MarkerKind.Machine),
        new MarkerDef("Machine_S1",          new Vector2(30f, 19f),       MarkerKind.Machine),
        new MarkerDef("Machine_Reactor",     new Vector2(76f, 26f),       MarkerKind.Machine),

        // Checkpoints (blue rounded labels on the mini v3-2 map).
        new MarkerDef("Checkpoint_CP1",      new Vector2(12f, 17f),       MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP2",      new Vector2(26f, 45f),       MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP3",      new Vector2(58f, 47f),       MarkerKind.Checkpoint),
        new MarkerDef("Checkpoint_CP4",      new Vector2(69f, 23f),       MarkerKind.Checkpoint),

        // Swarm patrols (coral triangles on the mini v3-2 map).
        new MarkerDef("Patrol_L1",           new Vector2(16f, 18f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_Maintenance_A", new Vector2(16f, 35f),      MarkerKind.Patrol),
        new MarkerDef("Patrol_Maintenance_B", new Vector2(20f, 35f),      MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_A",        new Vector2(21f, 28f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_B",        new Vector2(32f, 28f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_C",        new Vector2(37f, 28f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_Hub_D",        new Vector2(51f, 28f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_S3Hub",        new Vector2(26f, 36f),       MarkerKind.Patrol),
        new MarkerDef("Patrol_Service",      new Vector2(48f, 37f),       MarkerKind.Patrol),

        // Poison bats (lime) and the Reactor Bat Boss (purple).
        new MarkerDef("PoisonBat_01",        new Vector2(35f, 44f),       MarkerKind.PoisonBat),
        new MarkerDef("PoisonBat_02",        new Vector2(39f, 44f),       MarkerKind.PoisonBat),
        new MarkerDef("PoisonBat_03",        new Vector2(43f, 44f),       MarkerKind.PoisonBat),
        new MarkerDef("BatBoss_Reactor",     new Vector2(80f, 19f),       MarkerKind.BatBoss),

        // Item / log / supply markers (all 17 white ? markers on the mini v3-2 map).
        new MarkerDef("Item_Locker_A",       new Vector2(13f, 11f),       MarkerKind.Item),
        new MarkerDef("Item_Locker_B",       new Vector2(20f, 11f),       MarkerKind.Item),
        new MarkerDef("Item_Crate",          new Vector2(35f, 4f),        MarkerKind.Item),
        new MarkerDef("Item_S1",             new Vector2(25f, 22f),       MarkerKind.Item),
        new MarkerDef("Item_S2",             new Vector2(4f, 17f),        MarkerKind.Item),
        new MarkerDef("Item_Infirmary",      new Vector2(18f, 23f),       MarkerKind.Item),
        new MarkerDef("Item_Utility",        new Vector2(9f, 28f),        MarkerKind.Item),
        new MarkerDef("Item_Maintenance_A",  new Vector2(14f, 34f),       MarkerKind.Item),
        new MarkerDef("Item_Maintenance_B",  new Vector2(21f, 36f),       MarkerKind.Item),
        new MarkerDef("Item_Maintenance_C",  new Vector2(22f, 35f),       MarkerKind.Item),
        new MarkerDef("Item_S3",             new Vector2(27f, 42f),       MarkerKind.Item),
        new MarkerDef("Item_Workshop_A",     new Vector2(32f, 37f),       MarkerKind.Item),
        new MarkerDef("Item_Workshop_B",     new Vector2(36f, 38f),       MarkerKind.Item),
        new MarkerDef("Item_S4_A",           new Vector2(51f, 43f),       MarkerKind.Item),
        new MarkerDef("Item_S4_B",           new Vector2(55f, 43f),       MarkerKind.Item),
        new MarkerDef("Item_S4_C",           new Vector2(59f, 43f),       MarkerKind.Item),
        new MarkerDef("Item_S5",             new Vector2(52f, 13f),       MarkerKind.Item),

        // Noise markers stay for the audio owner (Eds); positions moved onto
        // the mini v3-2 corridors/rooms.
        new MarkerDef("NoiseNode_S2_01",     new Vector2(8f, 21f),        MarkerKind.Noise),
        new MarkerDef("NoiseNode_Hub_01",    new Vector2(25f, 28f),       MarkerKind.Noise),
        new MarkerDef("NoiseNode_Hub_02",    new Vector2(42f, 28f),       MarkerKind.Noise)
    };

    private static readonly Vector2Int[] Crates =
    {
        new Vector2Int(30, 3),
        new Vector2Int(33, 3),
        new Vector2Int(36, 6),
        new Vector2Int(18, 11),
        new Vector2Int(4, 28),
        new Vector2Int(3, 19)
    };

    private static readonly Color FloorMandatory = new Color32(52, 62, 74, 255);
    private static readonly Color FloorOptional = new Color32(64, 54, 49, 255);
    private static readonly Color FloorBoss = new Color32(67, 40, 44, 255);
    private static readonly Color FloorCorridor = new Color32(42, 49, 58, 255);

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

    public static void Build()
    {
        EnsureFolders();
        EnsureLayersAndTags();
        EnsureTargetScene();

        TileBase floorMandatory = CreateFloorTile("floor_mandatory", FloorMandatory);
        TileBase floorOptional = CreateFloorTile("floor_optional", FloorOptional);
        TileBase floorBoss = CreateFloorTile("floor_boss", FloorBoss);
        TileBase floorCorridor = CreateFloorTile("floor_corridor", FloorCorridor);

        Sprite marcoSprite = CreateMarcoSprite();
        Sprite squareSprite = CreateSquareSprite();
        Sprite diamondSprite = CreateMarkerSprite("marker_diamond", true);
        Sprite circleSprite = CreateMarkerSprite("marker_circle", false);
        Sprite triangleSprite = CreateTriangleMarkerSprite("marker_triangle");
        PhysicsMaterial2D playerMaterial = CreatePlayerPhysicsMaterial();

        // The restored wall-art library regenerates the themed 32x32 wall
        // tiles (and prepared decor sprites) under Art/Graybox/WallArt.
        WallArtTileLibrary.RebuildArt();

        CleanGeneratedObjects();
        RemoveBrokenLightComponents();

        MapLayout layout = BuildLayout();
        CreateMap(layout, floorMandatory, floorOptional, floorBoss, floorCorridor, squareSprite);
        int boundaryRuns = CreateBoundaryCollision(layout);
        CreateCrates(squareSprite);
        CreateMarkers(diamondSprite, circleSprite, squareSprite, triangleSprite);
        CreateMapLabels(layout);
        SetupPlayer(marcoSprite, playerMaterial);
        SetupCamera();
        GeneratePreview(layout);
        ValidateLayout(layout, boundaryRuns);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Blackout Below graybox built (room + corridor visual walls). " +
            $"Floor cells: {layout.Floor.Count}, wall cells: {layout.Walls.Count}, " +
            $"rooms/labeled areas: {Rooms.Length}, gates: {Gates.Length}, " +
            $"boundary collider runs: {boundaryRuns}. " +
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
            AddFloorRect(layout, room.Rect);

        foreach (RectInt corridor in Corridors)
            AddFloorRect(layout, corridor);

        foreach (RectInt door in DoorFloors)
            AddFloorRect(layout, door);

        layout.Rooms.AddRange(Rooms);
        if (EnableVisualWalls)
            BuildWallPlans(layout);
        return layout;
    }

    // Visual-only walls. Corridors are generated first so their cells win where
    // a corridor band touches a room band:
    //   1. Hub Corridor + horizontal corridors: 3-tile north band.
    //   2. Vertical corridors: thin 1-tile side walls along the long edges.
    //   3. Rooms: 3-tile north band.
    // Any cell that would cover existing floor is skipped, and cells already
    // claimed by an earlier zone are counted as overlaps and skipped. No wall
    // colliders are created.
    private static void BuildWallPlans(MapLayout layout)
    {
        HashSet<Vector2Int> claimed = new HashSet<Vector2Int>();

        RoomDef hub = Rooms.First(room => room.Kind == RoomKind.Corridor);
        AddNorthWallBand(layout, claimed, hub.Name, true, hub.Rect, hub.WallTheme);

        foreach (RectInt corridor in Corridors)
        {
            if (corridor.height > corridor.width) continue;

            AddNorthWallBand(
                layout,
                claimed,
                CorridorZoneName(corridor),
                true,
                corridor,
                CorridorWallTheme
            );
        }

        foreach (RectInt corridor in Corridors)
        {
            if (corridor.height <= corridor.width) continue;

            AddVerticalSideWalls(
                layout,
                claimed,
                CorridorZoneName(corridor),
                corridor,
                CorridorWallTheme
            );
        }

        foreach (RoomDef room in Rooms)
        {
            if (room.Kind == RoomKind.Corridor) continue;

            AddNorthWallBand(layout, claimed, room.Name, false, room.Rect, room.WallTheme);
        }
    }

    private static void AddNorthWallBand(
        MapLayout layout,
        HashSet<Vector2Int> claimed,
        string zone,
        bool isCorridor,
        RectInt rect,
        string theme)
    {
        for (int dy = 0; dy < NorthWallHeight; dy++)
        {
            int y = rect.yMax + dy;
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                string role = dy == 0 ? "S" : "FILLER";
                AddWallPlan(layout, claimed, zone, isCorridor, theme, x, y, role);
            }
        }
    }

    private static void AddVerticalSideWalls(
        MapLayout layout,
        HashSet<Vector2Int> claimed,
        string zone,
        RectInt rect,
        string theme)
    {
        for (int thickness = 0; thickness < CorridorSideWallThickness; thickness++)
        {
            int westX = rect.xMin - 1 - thickness;
            int eastX = rect.xMax + thickness;

            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                // West wall has corridor floor to its east; east wall has floor
                // to its west. The wall-art roles encode the floor direction.
                AddWallPlan(layout, claimed, zone, true, theme, westX, y, "E");
                AddWallPlan(layout, claimed, zone, true, theme, eastX, y, "W");
            }
        }
    }

    private static void AddWallPlan(
        MapLayout layout,
        HashSet<Vector2Int> claimed,
        string zone,
        bool isCorridor,
        string theme,
        int x,
        int y,
        string role)
    {
        Vector2Int cell = new Vector2Int(x, y);

        if (layout.Floor.Contains(cell))
        {
            Increment(layout.WallSkippedFloor, zone);
            return;
        }

        if (!claimed.Add(cell))
        {
            Increment(layout.WallSkippedClaimed, zone);
            return;
        }

        int variantCount = WallArtCatalog.VariantCount(role);
        int variant = variantCount > 1
            ? WallHash(x, y, 17) % variantCount
            : 0;

        layout.Walls.Add(
            cell,
            new WallPlan(cell, zone, isCorridor, theme, role, variant)
        );
    }

    private static void Increment(Dictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out int count);
        counts[key] = count + 1;
    }

    private static string CorridorZoneName(RectInt rect)
    {
        return $"Corridor ({rect.x},{rect.y})";
    }

    private static int WallHash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (int)((uint)h >> 13)) * 1274126177;
            return (h ^ (int)((uint)h >> 16)) & 0x7fffffff;
        }
    }

    private static void AddFloorRect(MapLayout layout, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
        for (int y = rect.yMin; y < rect.yMax; y++)
            layout.Floor.Add(new Vector2Int(x, y));
    }

    private static void CreateMap(
        MapLayout layout,
        TileBase floorMandatory,
        TileBase floorOptional,
        TileBase floorBoss,
        TileBase floorCorridor,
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

        floor.CompressBounds();
        floor.RefreshAllTiles();

        // Visual walls for rooms and corridors. The Walls tilemap has no
        // collider, no TilemapCollider2D, and no Rigidbody2D: movement and fog
        // rays still use the invisible outer boundary collider built below.
        if (EnableVisualWalls)
        {
            GameObject wallObject = new GameObject("Walls");
            wallObject.transform.SetParent(gridObject.transform, false);
            Tilemap walls = wallObject.AddComponent<Tilemap>();
            TilemapRenderer wallRenderer = wallObject.AddComponent<TilemapRenderer>();
            wallRenderer.mode = TilemapRenderer.Mode.Chunk;
            wallRenderer.sortingOrder = 2;

            foreach (WallPlan plan in layout.Walls.Values
                         .OrderBy(plan => plan.Cell.y)
                         .ThenBy(plan => plan.Cell.x))
            {
                TileBase wallTile = WallArtTileLibrary.GetTile(
                    plan.Theme,
                    plan.Role,
                    plan.Variant
                );
                if (wallTile != null)
                    walls.SetTile(new Vector3Int(plan.Cell.x, plan.Cell.y, 0), wallTile);
            }

            walls.CompressBounds();
            walls.RefreshAllTiles();
        }

        CreateLockedDoors(root.transform, squareSprite);
    }

    // Collision pass: trace the outer edge of the floor union with thin static
    // colliders on the Obstacle layer. Only exposed floor edges get a collider,
    // so rooms and corridors stay open to each other while Marco cannot leave
    // the map. The visual room/corridor walls do not add any collision of their own.
    private static int CreateBoundaryCollision(MapLayout layout)
    {
        GameObject root = FindSceneObject(RootName);
        if (root == null) return 0;

        const float thickness = 0.2f;
        Dictionary<int, List<Vector2Int>> northEdges = new Dictionary<int, List<Vector2Int>>();
        Dictionary<int, List<Vector2Int>> southEdges = new Dictionary<int, List<Vector2Int>>();
        Dictionary<int, List<Vector2Int>> eastEdges = new Dictionary<int, List<Vector2Int>>();
        Dictionary<int, List<Vector2Int>> westEdges = new Dictionary<int, List<Vector2Int>>();

        foreach (Vector2Int cell in layout.Floor)
        {
            int x = cell.x;
            int y = cell.y;

            if (!layout.Floor.Contains(new Vector2Int(x, y + 1)))
                AddEdgeSpan(northEdges, y + 1, x);
            if (!layout.Floor.Contains(new Vector2Int(x, y - 1)))
                AddEdgeSpan(southEdges, y, x);
            if (!layout.Floor.Contains(new Vector2Int(x + 1, y)))
                AddEdgeSpan(eastEdges, x + 1, y);
            if (!layout.Floor.Contains(new Vector2Int(x - 1, y)))
                AddEdgeSpan(westEdges, x, y);
        }

        GameObject boundary = new GameObject("BOUNDARY_COLLISION");
        boundary.transform.SetParent(root.transform, false);
        boundary.layer = Layer("Obstacle");

        int runCount = 0;
        foreach (BoundaryRun run in MergeEdgeRuns(northEdges))
        {
            AddBoundaryBox(boundary, new Rect(run.Start, run.Line, run.End - run.Start, thickness));
            runCount++;
        }

        foreach (BoundaryRun run in MergeEdgeRuns(southEdges))
        {
            AddBoundaryBox(boundary, new Rect(run.Start, run.Line - thickness, run.End - run.Start, thickness));
            runCount++;
        }

        foreach (BoundaryRun run in MergeEdgeRuns(eastEdges))
        {
            AddBoundaryBox(boundary, new Rect(run.Line, run.Start, thickness, run.End - run.Start));
            runCount++;
        }

        foreach (BoundaryRun run in MergeEdgeRuns(westEdges))
        {
            AddBoundaryBox(boundary, new Rect(run.Line - thickness, run.Start, thickness, run.End - run.Start));
            runCount++;
        }

        return runCount;
    }

    private static void AddEdgeSpan(Dictionary<int, List<Vector2Int>> edges, int line, int start)
    {
        if (!edges.TryGetValue(line, out List<Vector2Int> spans))
        {
            spans = new List<Vector2Int>();
            edges[line] = spans;
        }

        spans.Add(new Vector2Int(start, start + 1));
    }

    private static List<BoundaryRun> MergeEdgeRuns(Dictionary<int, List<Vector2Int>> edges)
    {
        List<BoundaryRun> runs = new List<BoundaryRun>();

        foreach (KeyValuePair<int, List<Vector2Int>> entry in edges)
        {
            List<Vector2Int> spans = entry.Value;
            spans.Sort((a, b) => a.x.CompareTo(b.x));

            int start = spans[0].x;
            int end = spans[0].y;
            for (int i = 1; i < spans.Count; i++)
            {
                if (spans[i].x == end)
                {
                    end = spans[i].y;
                }
                else
                {
                    runs.Add(new BoundaryRun(entry.Key, start, end));
                    start = spans[i].x;
                    end = spans[i].y;
                }
            }

            runs.Add(new BoundaryRun(entry.Key, start, end));
        }

        return runs;
    }

    private static void AddBoundaryBox(GameObject boundary, Rect rect)
    {
        BoxCollider2D collider = boundary.AddComponent<BoxCollider2D>();
        collider.size = rect.size;
        collider.offset = rect.center;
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
            // L1 is a real gameplay door built by Stage1Builder at the S1 left
            // boundary, so the graybox slab is skipped here.
            if (gate.Id == "L1_Crowbar") continue;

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

    private static void CreateMarkers(Sprite diamond, Sprite circle, Sprite square, Sprite triangle)
    {
        GameObject root = FindSceneObject(RootName);
        if (root == null) return;

        GameObject markerRoot = new GameObject("MARKERS");
        markerRoot.transform.SetParent(root.transform, false);
        // Markers stay visible in the Scene view for editing but disappear in
        // Play mode; real interactable models replace them in gameplay.
        markerRoot.AddComponent<EditorOnlyVisual>();

        foreach (MarkerDef marker in Markers)
        {
            GameObject go = new GameObject(marker.Name);
            go.transform.SetParent(markerRoot.transform, false);
            go.transform.position = new Vector3(marker.Position.x, marker.Position.y, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = marker.Kind switch
            {
                MarkerKind.Checkpoint => square,
                MarkerKind.Patrol => triangle,
                MarkerKind.PoisonBat => triangle,
                MarkerKind.BatBoss => triangle,
                MarkerKind.Item => circle,
                MarkerKind.Noise => circle,
                MarkerKind.Machine => diamond,
                _ => diamond
            };
            renderer.color = marker.Kind switch
            {
                MarkerKind.Player => new Color(0.25f, 0.95f, 0.50f),
                MarkerKind.Machine => new Color(0.24f, 0.86f, 0.35f),
                MarkerKind.Patrol => new Color(0.94f, 0.28f, 0.33f),
                MarkerKind.PoisonBat => new Color(0.66f, 0.88f, 0.22f),
                MarkerKind.BatBoss => new Color(0.61f, 0.32f, 0.78f),
                MarkerKind.Checkpoint => new Color(0.30f, 0.55f, 0.95f),
                MarkerKind.Item => new Color(0.95f, 0.96f, 0.98f),
                MarkerKind.Noise => new Color(0.35f, 0.85f, 0.95f),
                _ => Color.white
            };
            renderer.sortingOrder = 6;

            go.transform.localScale = marker.Kind switch
            {
                MarkerKind.Checkpoint => new Vector3(1.6f, 1.6f, 1f),
                MarkerKind.Player => new Vector3(1.5f, 1.5f, 1f),
                MarkerKind.Machine => new Vector3(1.35f, 1.35f, 1f),
                MarkerKind.BatBoss => new Vector3(1.8f, 1.8f, 1f),
                MarkerKind.Item => new Vector3(1.25f, 1.25f, 1f),
                MarkerKind.Noise => new Vector3(1.0f, 1.0f, 1f),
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

        int minX = layout.Floor.Min(cell => cell.x);
        int maxX = layout.Floor.Max(cell => cell.x);
        int minY = layout.Floor.Min(cell => cell.y);
        int maxY = layout.Floor.Max(cell => cell.y);
        foreach (Vector2Int wallCell in layout.Walls.Keys)
        {
            minX = Math.Min(minX, wallCell.x);
            maxX = Math.Max(maxX, wallCell.x);
            minY = Math.Min(minY, wallCell.y);
            maxY = Math.Max(maxY, wallCell.y);
        }
        // maxY is the exclusive top edge of the topmost cell row, matching
        // room rects / gate rects used by the SVG coordinate helpers below.
        maxY += 1;

        const int cellSize = 10;
        const int padding = 34;
        const int legendHeight = 211;
        int width = (maxX - minX + 1) * cellSize + padding * 2;
        int height = (maxY - minY) * cellSize + padding + legendHeight;

        StringBuilder svg = new StringBuilder();
        svg.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">");
        svg.AppendLine("<rect width=\"100%\" height=\"100%\" fill=\"#0b0f15\"/>");
        svg.AppendLine($"<text x=\"{padding}\" y=\"24\" fill=\"#e8eef7\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"18\" font-weight=\"700\">BLACKOUT BELOW - MAP OUTLINE v3-2 COMPACT</text>");
        svg.AppendLine($"<text x=\"{padding}\" y=\"45\" fill=\"#8ea0b8\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"11\">Tiles: 32×32 · PPU 32 · Marco: 32×64 · Doorways: 3 tiles · Corridors: 3 tiles · Hub: 3 tiles · 14 labeled areas · 6 gates · visual walls: rooms + corridors (north bands, thin vertical side walls)</text>");

        int offsetY = 60;
        int mapHeight = (maxY - minY) * cellSize;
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

        foreach (WallPlan plan in layout.Walls.Values
                     .OrderBy(plan => plan.Cell.y)
                     .ThenBy(plan => plan.Cell.x))
        {
            int x = originX + (plan.Cell.x - minX) * cellSize;
            int y = originY + (maxY - (plan.Cell.y + 1)) * cellSize;
            string fill = WallPreviewFill(plan.Theme, IsWallFaceRole(plan.Role));
            svg.AppendLine($"<rect x=\"{x}\" y=\"{y}\" width=\"{cellSize}\" height=\"{cellSize}\" fill=\"{fill}\"/>");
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
                case MarkerKind.Machine:
                    svg.AppendLine($"<polygon points=\"{mx:F1},{my - 5:F1} {mx + 5:F1},{my:F1} {mx:F1},{my + 5:F1} {mx - 5:F1},{my:F1}\" fill=\"#3ddc5a\" stroke=\"#e8eef7\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.Patrol:
                    svg.AppendLine($"<polygon points=\"{mx:F1},{my - 5:F1} {mx + 5:F1},{my + 4:F1} {mx - 5:F1},{my + 4:F1}\" fill=\"#ef4753\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.PoisonBat:
                    svg.AppendLine($"<polygon points=\"{mx:F1},{my - 4:F1} {mx + 4:F1},{my + 3.5:F1} {mx - 4:F1},{my + 3.5:F1}\" fill=\"#a8e038\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.BatBoss:
                    svg.AppendLine($"<polygon points=\"{mx:F1},{my - 8:F1} {mx + 8:F1},{my + 6:F1} {mx - 8:F1},{my + 6:F1}\" fill=\"#9c52c7\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.Noise:
                    svg.AppendLine($"<circle cx=\"{mx:F1}\" cy=\"{my:F1}\" r=\"5\" fill=\"none\" stroke=\"#59d9f2\" stroke-width=\"2\"/>");
                    break;
                case MarkerKind.Checkpoint:
                    svg.AppendLine($"<rect x=\"{mx - 5:F1}\" y=\"{my - 3:F1}\" width=\"10\" height=\"6\" rx=\"2\" fill=\"#4d8cf2\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    break;
                case MarkerKind.Item:
                    svg.AppendLine($"<circle cx=\"{mx:F1}\" cy=\"{my:F1}\" r=\"5\" fill=\"#f2f5fa\" stroke=\"#0b0f15\" stroke-width=\"1\"/>");
                    svg.AppendLine($"<text x=\"{mx:F1}\" y=\"{my + 2.7:F1}\" fill=\"#14181f\" text-anchor=\"middle\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"8\" font-weight=\"700\">?</text>");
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
            "Blue-gray = mandatory room    Brown = optional room    Red = boss arena    Slate = Hub Corridor",
            "Orange slabs = 6 gates: L1 Crowbar (real Stage 1 door) · L2 Generator · L3 Poison / Service · L4 Hub / Bottom",
            "Markers: green machine diamond · coral swarm patrol · lime poison bats · purple Bat Boss · blue checkpoint · white ? item/log/supply · cyan noise ring",
            "Visual walls: 3-tile north bands for rooms + horizontal corridors/Hub (S bottom, FILLER above) and thin 1-tile side walls for vertical corridors; no wall colliders - outer boundary collider stays",
            "Stage 1 flow: Entrance → Locker Room (unlocked lower door, Crowbar) → Crate Room → S1 Intake & Cooling → L1 → S2",
            "Later flow: S2 → L2 → Utility → Hub → S3 → L3 (Poison Corridor or Service Duct) → S4 Lab; Hub → S5 Radio, Workshop, Maintenance",
            "Reactor links: Hub → L4 → Reactor-left bar; Crate → L4 bottom corridor → Reactor-bottom shaft. Infirmary opens east off S2."
        };

        for (int i = 0; i < legend.Length; i++)
        {
            svg.AppendLine($"<text x=\"{padding}\" y=\"{legendY + i * 19}\" fill=\"#aab9cc\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"11\">{EscapeXml(legend[i])}</text>");
        }

        svg.AppendLine("</svg>");
        File.WriteAllText(Path.Combine(docsFolder, "MapOutline_Preview.svg"), svg.ToString());
    }

    private static bool IsWallFaceRole(string role)
    {
        return role == "S" || role == "E" || role == "W";
    }

    private static string WallPreviewFill(string theme, bool floorFacing)
    {
        switch (theme)
        {
            case "Office_Control":        return floorFacing ? "#6a7d98" : "#3e4c60";
            case "Locker_Decon":          return floorFacing ? "#947a5c" : "#554636";
            case "Lab_Medical":           return floorFacing ? "#5e9a94" : "#345754";
            case "Industrial_Generator":  return floorFacing ? "#98714a" : "#573f2b";
            case "Corridor_Hub":          return floorFacing ? "#60738a" : "#384452";
            default:                      return floorFacing ? "#5c6c82" : "#36404e";
        }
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

    private static void ValidateLayout(MapLayout layout, int boundaryRuns)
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

        report.AppendLine("BLACKOUT BELOW - MAP OUTLINE VALIDATION (v3-2 compact, room + corridor visual walls pass)");
        report.AppendLine($"Rooms/labeled areas: {Rooms.Length} (13 rooms + Hub Corridor)");
        report.AppendLine($"Gates: {Gates.Length}");
        report.AppendLine($"Floor cells: {layout.Floor.Count}");
        report.AppendLine($"Floor bounds: x={layout.Floor.Min(cell => cell.x)}..{layout.Floor.Max(cell => cell.x)}, " +
                          $"y={layout.Floor.Min(cell => cell.y)}..{layout.Floor.Max(cell => cell.y)}");
        report.AppendLine($"Wall cells: {layout.Walls.Count} (visual-only; room north bands + corridor bands/side walls; no colliders)");
        report.AppendLine("Wall collision: none (no TilemapCollider2D, no composite collider, no per-cell blockers; Walls tilemap is visual-only)");
        report.AppendLine($"Invisible boundary collider runs: {boundaryRuns}");
        report.AppendLine();

        if (boundaryRuns <= 0)
            ReportError("No boundary collision runs were generated.");

        foreach (KeyValuePair<Vector2Int, WallPlan> entry in layout.Walls)
        {
            if (layout.Floor.Contains(entry.Key))
                ReportError($"Wall cell {entry.Key} ({entry.Value.Zone}) overlaps floor.");
        }

        report.AppendLine("Visual walls by zone:");
        foreach (IGrouping<string, WallPlan> group in layout.Walls.Values
                     .GroupBy(plan => plan.Zone)
                     .OrderBy(group => group.Key))
        {
            WallPlan sample = group.First();
            layout.WallSkippedFloor.TryGetValue(group.Key, out int skippedFloor);
            layout.WallSkippedClaimed.TryGetValue(group.Key, out int skippedClaimed);
            string source = sample.IsCorridor ? "corridor" : "room";
            report.AppendLine(
                $"  {group.Key,-30} {source,-8} theme={sample.Theme,-22} " +
                $"cells={group.Count()} skippedFloor={skippedFloor} overlapSkipped={skippedClaimed}"
            );
        }

        report.AppendLine("Wall themes:");
        foreach (IGrouping<string, WallPlan> group in layout.Walls.Values.GroupBy(plan => plan.Theme))
            report.AppendLine($"  {group.Key,-24} cells={group.Count()}");

        report.AppendLine("Wall roles:");
        foreach (IGrouping<string, WallPlan> group in layout.Walls.Values.GroupBy(plan => plan.Role))
            report.AppendLine($"  {group.Key,-24} cells={group.Count()}");
        report.AppendLine();

        Vector2Int spawnCell = new Vector2Int(
            Mathf.FloorToInt(PlayerSpawn.x),
            Mathf.FloorToInt(PlayerSpawn.y)
        );

        if (!layout.Floor.Contains(spawnCell))
            ReportError($"Player spawn cell {spawnCell} is not floor.");
        else
            report.AppendLine($"Player spawn: {spawnCell} (floor)");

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
        report.AppendLine("Crates:");
        foreach (Vector2Int crate in Crates)
        {
            bool floor = layout.Floor.Contains(crate);
            report.AppendLine($"  Crate ({crate.x}, {crate.y}) floor={floor}");

            if (!floor)
                ReportError($"Crate is not on floor at {crate}.");
        }

        report.AppendLine();
        report.AppendLine("Marker counts:");
        foreach (IGrouping<MarkerKind, MarkerDef> group in Markers.GroupBy(marker => marker.Kind))
            report.AppendLine($"  {group.Key,-12} {group.Count()}");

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

    private static Sprite CreateTriangleMarkerSprite(string name)
    {
        string path = $"{PlaceholderFolder}/{name}.png";
        Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color clear = new Color(0f, 0f, 0f, 0f);

        Vector2 a = new Vector2(7.5f, 14.5f);
        Vector2 b = new Vector2(1.5f, 1.5f);
        Vector2 c = new Vector2(13.5f, 1.5f);

        for (int x = 0; x < 16; x++)
        for (int y = 0; y < 16; y++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
            float d1 = TriangleEdge(p, a, b);
            float d2 = TriangleEdge(p, b, c);
            float d3 = TriangleEdge(p, c, a);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            texture.SetPixel(x, y, (!hasNeg || !hasPos) ? Color.white : clear);
        }

        texture.Apply();
        WriteTexture(path, texture);
        SetSpriteImport(path, SpriteAlignment.Center, false);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static float TriangleEdge(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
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
        Machine,
        Patrol,
        PoisonBat,
        BatBoss,
        Checkpoint,
        Item,
        Noise
    }

    private readonly struct RoomDef
    {
        public readonly string Name;
        public readonly RectInt Rect;
        public readonly RoomKind Kind;
        public readonly string WallTheme;
        public readonly Vector2 LabelOffset;

        public RoomDef(string name, RectInt rect, RoomKind kind, string wallTheme, Vector2 labelOffset = default)
        {
            Name = name;
            Rect = rect;
            Kind = kind;
            WallTheme = wallTheme;
            LabelOffset = labelOffset;
        }
    }

    private readonly struct WallPlan
    {
        public readonly Vector2Int Cell;
        public readonly string Zone;
        public readonly bool IsCorridor;
        public readonly string Theme;
        public readonly string Role;
        public readonly int Variant;

        public WallPlan(Vector2Int cell, string zone, bool isCorridor, string theme, string role, int variant)
        {
            Cell = cell;
            Zone = zone;
            IsCorridor = isCorridor;
            Theme = theme;
            Role = role;
            Variant = variant;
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

    private readonly struct BoundaryRun
    {
        public readonly int Line;
        public readonly int Start;
        public readonly int End;

        public BoundaryRun(int line, int start, int end)
        {
            Line = line;
            Start = start;
            End = end;
        }
    }

    private sealed class MapLayout
    {
        public readonly HashSet<Vector2Int> Floor = new HashSet<Vector2Int>();
        public readonly List<RoomDef> Rooms = new List<RoomDef>();
        public readonly Dictionary<Vector2Int, WallPlan> Walls = new Dictionary<Vector2Int, WallPlan>();
        public readonly Dictionary<string, int> WallSkippedFloor = new Dictionary<string, int>();
        public readonly Dictionary<string, int> WallSkippedClaimed = new Dictionary<string, int>();
    }
}
