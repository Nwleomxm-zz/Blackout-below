using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Blackout Below - Stage 1 gameplay setup (v3-2 map layout).
//
// Menu: Blackout Below > Stage 1
//   - Rebuild Stage 1 (Graybox + Interactables): rebuilds the graybox layout,
//       then builds the Stage 1 interactables, Locker Room passage door, and fog.
//   - Build Stage 1 Interactables: rebuilds only STAGE1_INTERACTABLES and
//       STAGE1_VISIBILITY in SampleScene.
//   - Clear Stage 1 Interactables: removes the Stage 1 roots.
//
// Stage 1 flow (GDD 6.1):
//   Entrance -> west bottom corridor -> Locker Room doorway (open the unlocked
//   lower door, walk the 3-tile stem north into the room, open lockers,
//   find Crowbar) -> Crate Room -> S1 Intake & Cooling (Cooling System machine
//   + Technician Log) -> L1 metal door at S1's left edge -> S2. Trying
//   L1 without the Crowbar plays the Marco / Mayor radio exchange.
//
// Sound is intentionally untouched; doors, lockers, and machines expose
// UnityEvents so the audio owner can hook noise cues later.
public static class Stage1Builder
{
    private const string ScenePath = "Assets/_Project/Scenes/SampleScene.unity";
    private const string ArtFolder = "Assets/_Project/Art/Interactables";
    private const string StageRootName = "STAGE1_INTERACTABLES";
    private const string VisibilityRootName = "STAGE1_VISIBILITY";
    private const string LegacyFacadeRootName = "STAGE1_WALL_FACADES";
    private const int PixelsPerUnit = 32;
    private static readonly Vector2 LockerRoomPassageDoorPosition = new Vector2(17.5f, 6.5f);

    // L1 fills the 1-tile corridor-tip column flush against S1 Intake & Cooling.
    // L1 corridor cells x=15..21 (y=17..19) meet S1 floor at x=22..; the gate
    // cell x=21 is the last corridor column, directly touching S1's left edge.
    private static readonly RectInt L1GateCells = new RectInt(21, 17, 1, 3);

    // Locker Room floor is x=12..21, y=9..14; its 3-tile-long corridor-tiled
    // entrance stem is (16, 6, 3, 3) (x=16..18, y=6..8). Three lockers line the
    // room's north edge, fully inside the room: each 1x2 locker covers floor
    // rows y=12..13 (center y=13.0).
    private static readonly int[] LockerCellsX = { 16, 17, 18 };
    private const int CrowbarLockerX = 17; // Locker_02 (middle locker)
    private const float LockerCenterY = 13.0f;

    // Stage 1 props follow the mini v3-2 S1 markers: cooling machine at the
    // green machine diamond (30, 19), desk/log near the white ? marker
    // (25, 22). S1 is (22, 16, 16, 8).
    private static readonly Vector2 CoolingMachinePosition = new Vector2(30f, 19f);
    private static readonly Vector2 DeskPosition = new Vector2(25f, 22f);
    private static readonly Vector2 NotePosition = new Vector2(25f, 22.05f);

    private const string MarcoLockedLine = "The door is sealed and locked. I can't open it.";
    private const string MayorReplyLine =
        "Try the Locker Room. Find something in there you can use to open it.";

    private const string TechnicianLogTitle = "TECHNICIAN LOG — 03:12";
    private const string TechnicianLogBody =
        "Cooling intake is clogged again. Guano packed into the filters overnight, and something " +
        "has been chewing through the cable trays along the north wall.\n\n" +
        "The fans keep this hall cool enough that the bats stay in the ducts. If the cooling " +
        "system stops again, we lose the whole wing.\n\n" +
        "— R. Santos, Maintenance";

    [MenuItem("Blackout Below/Stage 1/Build Stage 1 Interactables")]
    public static void BuildFromMenu()
    {
        if (!EditorUtility.DisplayDialog(
                "Build Stage 1 Interactables",
                "This rebuilds STAGE1_INTERACTABLES (L1 door, Locker Room lower " +
                "passage door, lockers with crowbar, cooling machine, technician log), " +
                "and STAGE1_VISIBILITY (smooth prop/boundary-based fog) in SampleScene.\n\n" +
                "Existing Stage 1 objects are replaced. Continue?",
                "Build",
                "Cancel"))
            return;

        BuildStage1();
    }

    [MenuItem("Blackout Below/Stage 1/Rebuild Stage 1 (Graybox + Interactables)")]
    public static void RebuildAllFromMenu()
    {
        if (!EditorUtility.DisplayDialog(
                "Rebuild Stage 1",
                "This rebuilds MAP_GRAYBOX and MAP_LABELS (mini v3-2 layout with compact " +
                "room sizes, visual room + corridor walls, and invisible boundary collision), then " +
                "builds the Stage 1 interactables, the single lower passage door, and smooth fog.\n\n" +
                "Manual edits inside those generated roots will be replaced. Continue?",
                "Rebuild",
                "Cancel"))
            return;

        MapGrayboxBuilder.Build();
        BuildStage1();
    }

    [MenuItem("Blackout Below/Stage 1/Clear Stage 1 Interactables")]
    public static void ClearFromMenu()
    {
        EnsureTargetScene();
        DestroyRoot(StageRootName);
        DestroyRoot(VisibilityRootName);
        DestroyRoot(LegacyFacadeRootName);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("Stage 1 interactables and visibility cleared (legacy wall facade root removed).");
    }

    public static void BuildStage1()
    {
        EnsureTargetScene();
        EnsureLayers();
        EnsureAssetFolder(ArtFolder);

        Sprite doorSprite = SaveSprite("door_l1", CreateDoorCanvas());
        Sprite passageDoorSprite = SaveSprite("door_locker_passage", CreatePassageDoorCanvas());
        Sprite crowbarSprite = SaveSprite("crowbar", CreateCrowbarCanvas());
        Sprite lockerBodySprite = SaveSprite("locker_body", CreateLockerBodyCanvas());
        Sprite lockerDoorSprite = SaveSprite("locker_door", CreateLockerDoorCanvas());
        Sprite coolingSprite = SaveSprite("cooling_machine", CreateCoolingMachineCanvas());
        Sprite deskSprite = SaveSprite("desk", CreateDeskCanvas());
        Sprite noteSprite = SaveSprite("note_clipboard", CreateNoteCanvas());
        Sprite statusLightSprite = SaveSprite("status_light", CreateStatusLightCanvas());

        DestroyRoot(StageRootName);
        DestroyRoot(VisibilityRootName);
        DestroyRoot(LegacyFacadeRootName);
        PatchExistingGraybox();

        GameObject stageRoot = new GameObject(StageRootName);

        CreateL1Door(stageRoot.transform, doorSprite);
        CreateLockerRoomPassageDoor(stageRoot.transform, passageDoorSprite);
        CreateLockers(stageRoot.transform, lockerBodySprite, lockerDoorSprite, crowbarSprite);
        CreateCoolingMachine(stageRoot.transform, coolingSprite, statusLightSprite);
        CreateDeskAndNote(stageRoot.transform, deskSprite, noteSprite);
        CreateVisibility();

        EnsurePlayerComponents();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Vector2 doorCenter = new Vector2(
            L1GateCells.x + L1GateCells.width * 0.5f,
            L1GateCells.y + L1GateCells.height * 0.5f
        );

        Debug.Log(
            "Blackout Below Stage 1 built.\n" +
            $"  L1 door:          {doorCenter} (flush against S1's left edge, cells {L1GateCells})\n" +
            $"  Passage door:     {LockerRoomPassageDoorPosition} (single lower unlocked toggle door at Locker Room doorway x=16..18, row y=6)\n" +
            $"  Entrance stem:    Locker Room stem x=16..18, y=6..8 (3-tile-long corridor-tiled entrance from the west bottom corridor)\n" +
            $"  Lockers:          {LockerCellsX.Length} in Locker Room; Crowbar hidden in Locker at x={CrowbarLockerX}\n" +
            $"  Cooling machine:  {CoolingMachinePosition} (S1 Intake & Cooling)\n" +
            $"  Technician log:   {NotePosition} (S1 desk)\n" +
            "  Walls:            visual room + corridor walls (13 rooms + Hub + 17 corridors; 3-tile north bands, 1-tile side walls on vertical corridors; no wall colliders; invisible boundary collider traces the outer floor edge)\n" +
            "  Visibility:       smooth fog over floor + obstacle props; structures revealed whole\n" +
            "Playtest: WASD/left stick to move, E / gamepad South to interact, E/South to advance dialogue."
        );
    }

    private static void EnsureTargetScene()
    {
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    private static void DestroyRoot(string objectName)
    {
        GameObject existing = GameObject.Find(objectName);
        if (existing != null)
            Object.DestroyImmediate(existing);
    }

    private static void PatchExistingGraybox()
    {
        // Older graybox builds made a colored L1 slab; the real Door replaces it.
        GameObject oldDoor = GameObject.Find("MAP_GRAYBOX/LOCKED_DOORS/L1_Crowbar");
        if (oldDoor != null)
            Object.DestroyImmediate(oldDoor);

        // Older Stage 1 build placed the standalone crowbar in the Crate Room;
        // it now hides inside a Locker Room locker instead.
        GameObject oldPickup = GameObject.Find($"{StageRootName}/Pickup_Crowbar");
        if (oldPickup != null)
            Object.DestroyImmediate(oldPickup);

        // Move the editor-only L1 label with the door if the graybox was not rebuilt.
        GameObject label = GameObject.Find("MAP_LABELS/LABEL_L1_Crowbar");
        if (label != null)
        {
            Vector3 position = label.transform.position;
            position.x = L1GateCells.x + L1GateCells.width * 0.5f;
            position.y = L1GateCells.y + L1GateCells.height * 0.5f
                + L1GateCells.height * 0.5f + 0.55f;
            label.transform.position = position;
        }

        // Hide leftover markers at runtime if the graybox was not rebuilt.
        GameObject markers = GameObject.Find("MAP_GRAYBOX/MARKERS");
        if (markers != null && markers.GetComponent<EditorOnlyVisual>() == null)
            markers.AddComponent<EditorOnlyVisual>();
    }

    private static void EnsurePlayerComponents()
    {
        GameObject player = GameObject.Find("Marco");
        if (player == null)
        {
            Debug.LogError("Marco not found. Run Blackout Below > Stage 1 > Rebuild Stage 1 first.");
            return;
        }

        if (player.GetComponent<PlayerInventory>() == null)
            player.AddComponent<PlayerInventory>();

        if (player.GetComponent<PlayerInteractor>() == null)
            player.AddComponent<PlayerInteractor>();
    }

    private static void CreateL1Door(Transform parent, Sprite doorSprite)
    {
        Vector2 center = new Vector2(
            L1GateCells.x + L1GateCells.width * 0.5f,
            L1GateCells.y + L1GateCells.height * 0.5f
        );

        GameObject door = new GameObject("Door_L1");
        door.transform.SetParent(parent, false);
        door.transform.position = new Vector3(center.x, center.y, 0f);
        door.layer = Layer("Interactable");
        door.AddComponent<FogReveal>();

        BoxCollider2D trigger = door.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.8f, 3.4f);

        Door doorScript = door.AddComponent<Door>();
        doorScript.SetDisplayName("L1 Metal Door");
        doorScript.Configure(
            "crowbar",
            "Crowbar",
            true,
            "Locked — find a way to open it",
            "Locked tight. Maybe something back in the Locker Room can pry it open."
        );
        doorScript.SetLockedDialogue(
            new DialogueLine("Marco", MarcoLockedLine),
            new DialogueLine("Mayor — Radio", MayorReplyLine)
        );

        GameObject visual = CreateChild("Visual", door.transform, Vector2.zero);
        AddSprite(visual, doorSprite, 5);

        GameObject blocker = CreateChild("Blocker", door.transform, Vector2.zero);
        blocker.layer = Layer("Obstacle");
        BoxCollider2D blockerCollider = blocker.AddComponent<BoxCollider2D>();
        blockerCollider.size = new Vector2(1f, 3f);
    }

    // Single visual passage door: an unlocked placeholder steel door across
    // the Locker Room doorway (no upper header/door visual). It starts closed
    // and toggles open/closed: opening slides it up while fading fast and
    // disables the Obstacle blocker (walking + fog LOS), so the Locker Room
    // stays reachable before the Crowbar as required by the L1 radio hint.
    private static void CreateLockerRoomPassageDoor(Transform parent, Sprite doorSprite)
    {
        GameObject door = new GameObject("Door_LockerRoomPassage");
        door.transform.SetParent(parent, false);
        door.transform.position = new Vector3(
            LockerRoomPassageDoorPosition.x,
            LockerRoomPassageDoorPosition.y,
            0f
        );
        door.layer = Layer("Interactable");
        door.AddComponent<FogReveal>();

        BoxCollider2D trigger = door.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(3.1f, 3f);

        Door doorScript = door.AddComponent<Door>();
        doorScript.SetDisplayName("Locker Room Passage Door");
        doorScript.Configure("", "", false, "Locked", "It's locked.", false);
        doorScript.SetMotion(new Vector2(0f, 1.25f), 0.35f);

        GameObject visual = CreateChild("Visual", door.transform, Vector2.zero);
        AddSprite(visual, doorSprite, 6);

        GameObject blocker = CreateChild("Blocker", door.transform, Vector2.zero);
        blocker.layer = Layer("Obstacle");
        BoxCollider2D blockerCollider = blocker.AddComponent<BoxCollider2D>();
        blockerCollider.size = new Vector2(3f, 1.25f);
    }

    private static void CreateLockers(Transform parent, Sprite bodySprite, Sprite doorSprite, Sprite crowbarSprite)
    {
        for (int i = 0; i < LockerCellsX.Length; i++)
        {
            int cellX = LockerCellsX[i];
            bool hasCrowbar = cellX == CrowbarLockerX;

            GameObject locker = new GameObject($"Locker_{i + 1:00}");
            locker.transform.SetParent(parent, false);
            locker.transform.position = new Vector3(cellX + 0.5f, LockerCenterY, 0f);
            locker.layer = Layer("Interactable");
            locker.AddComponent<FogReveal>();

            BoxCollider2D trigger = locker.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.3f, 1.8f);
            trigger.offset = new Vector2(0f, -0.4f);

            Locker lockerScript = locker.AddComponent<Locker>();
            lockerScript.SetDisplayName("Locker");
            lockerScript.Configure(hasCrowbar, "crowbar", "Crowbar");

            GameObject body = CreateChild("Body", locker.transform, Vector2.zero);
            AddSprite(body, bodySprite, 3);

            if (hasCrowbar)
            {
                GameObject item = CreateChild("Item", locker.transform, new Vector2(0f, -0.15f));
                item.transform.localScale = Vector3.one * 0.7f;
                AddSprite(item, crowbarSprite, 4);
            }

            GameObject door = CreateChild("Door", locker.transform, Vector2.zero);
            AddSprite(door, doorSprite, 5);

            // Blocks both floor rows the 1x2 cabinet occupies (y=12..13), so
            // Marco stops in front of it instead of walking through the body.
            GameObject blocker = CreateChild("Blocker", locker.transform, Vector2.zero);
            blocker.layer = Layer("LowObstacle");
            BoxCollider2D blockerCollider = blocker.AddComponent<BoxCollider2D>();
            blockerCollider.size = new Vector2(0.9f, 1.9f);
        }
    }

    private static void CreateCoolingMachine(Transform parent, Sprite machineSprite, Sprite statusLightSprite)
    {
        GameObject machine = new GameObject("Machine_CoolingSystem");
        machine.transform.SetParent(parent, false);
        machine.transform.position = new Vector3(CoolingMachinePosition.x, CoolingMachinePosition.y, 0f);
        machine.layer = Layer("Interactable");
        machine.AddComponent<FogReveal>();

        BoxCollider2D trigger = machine.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(3.2f, 2.2f);

        Machine machineScript = machine.AddComponent<Machine>();
        machineScript.SetDisplayName("Cooling System");
        machineScript.Configure("cooling_s1", "Cooling System");

        GameObject visual = CreateChild("Visual", machine.transform, Vector2.zero);
        AddSprite(visual, machineSprite, 4);

        GameObject blocker = CreateChild("Blocker", machine.transform, Vector2.zero);
        blocker.layer = Layer("Obstacle");
        BoxCollider2D blockerCollider = blocker.AddComponent<BoxCollider2D>();
        blockerCollider.size = new Vector2(2.9f, 1.9f);

        GameObject statusLight = CreateChild("StatusLight", machine.transform, new Vector2(-0.2f, 0f));
        AddSprite(statusLight, statusLightSprite, 6, new Color(0.95f, 0.25f, 0.20f, 1f));
    }

    private static void CreateDeskAndNote(Transform parent, Sprite deskSprite, Sprite noteSprite)
    {
        GameObject desk = new GameObject("Prop_Desk_CoolingLogs");
        desk.transform.SetParent(parent, false);
        desk.transform.position = new Vector3(DeskPosition.x, DeskPosition.y, 0f);
        desk.layer = Layer("LowObstacle");
        desk.AddComponent<FogReveal>();
        AddSprite(desk, deskSprite, 3);

        GameObject deskBlocker = CreateChild("Blocker", desk.transform, Vector2.zero);
        deskBlocker.layer = Layer("LowObstacle");
        BoxCollider2D deskCollider = deskBlocker.AddComponent<BoxCollider2D>();
        deskCollider.size = new Vector2(2f, 0.9f);
        deskCollider.offset = new Vector2(0f, -0.05f);

        GameObject note = new GameObject("Note_TechnicianLog");
        note.transform.SetParent(parent, false);
        note.transform.position = new Vector3(NotePosition.x, NotePosition.y, 0f);
        note.layer = Layer("Interactable");
        note.AddComponent<FogReveal>();

        BoxCollider2D trigger = note.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.1f, 1.1f);

        Note noteScript = note.AddComponent<Note>();
        noteScript.SetDisplayName("Technician Log");
        noteScript.Configure(TechnicianLogTitle, TechnicianLogBody);

        GameObject visual = CreateChild("Visual", note.transform, Vector2.zero);
        AddSprite(visual, noteSprite, 6);
    }

    private static void CreateVisibility()
    {
        GameObject visibilityRoot = new GameObject(VisibilityRootName);

        Transform playerTarget = null;
        GameObject player = GameObject.Find("Marco");
        if (player != null)
            playerTarget = player.transform;

        Tilemap floorTilemap = null;
        GameObject mapGrid = GameObject.Find("MAP_GRAYBOX/Grid");
        if (mapGrid != null)
        {
            Transform floorTransform = mapGrid.transform.Find("Floor");
            if (floorTransform != null)
                floorTilemap = floorTransform.GetComponent<Tilemap>();
        }

        if (floorTilemap == null)
        {
            Debug.LogWarning(
                "Stage1Builder: MAP_GRAYBOX/Grid/Floor not found; " +
                "fog will skip floor reveal until the graybox is rebuilt."
            );
        }

        // Visual-only walls: pass the Walls tilemap so FogOfWar reveals
        // connected wall bands/side walls next to visible floor. The tilemap
        // has no collider, so line of sight and movement still use only the
        // Obstacle layer (props, closed doors, and the invisible outer
        // boundary colliders).
        Tilemap wallTilemap = null;
        if (mapGrid != null)
        {
            Transform wallsTransform = mapGrid.transform.Find("Walls");
            if (wallsTransform != null)
                wallTilemap = wallsTransform.GetComponent<Tilemap>();
        }

        FogOfWar fogOfWar = visibilityRoot.AddComponent<FogOfWar>();
        fogOfWar.Configure(
            playerTarget,
            Camera.main,
            floorTilemap,
            wallTilemap,
            LayerMask.GetMask("Obstacle")
        );
    }

    private static GameObject CreateChild(string name, Transform parent, Vector2 localPosition)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
        return child;
    }

    private static SpriteRenderer AddSprite(GameObject target, Sprite sprite, int sortingOrder)
    {
        SpriteRenderer renderer = target.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private static SpriteRenderer AddSprite(GameObject target, Sprite sprite, int sortingOrder, Color color)
    {
        SpriteRenderer renderer = AddSprite(target, sprite, sortingOrder);
        renderer.color = color;
        return renderer;
    }

    private static int Layer(string name)
    {
        int layer = LayerMask.NameToLayer(name);
        return layer >= 0 ? layer : 0;
    }

    private static void EnsureLayers()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
            return;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        string[] requiredLayers = { "Obstacle", "LowObstacle", "Interactable", "Pickup" };

        foreach (string layerName in requiredLayers)
        {
            if (FindLayerIndex(layers, layerName) >= 0)
                continue;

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

    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Sprite SaveSprite(string name, PixelCanvas canvas)
    {
        string assetPath = $"{ArtFolder}/{name}.png";
        Texture2D texture = canvas.ToTexture();

        string absolutePath = Path.Combine(
            Application.dataPath,
            assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar)
        );
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        ConfigureSpriteImport(assetPath);
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void ConfigureSpriteImport(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.isReadable = false;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    // ---------------------------------------------------------------------
    // Procedural pixel art (32x32 tiles, PPU 32)
    // ---------------------------------------------------------------------

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }

    private static PixelCanvas CreateDoorCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(32, 96);

        Color frame = Hex("#10141a");
        Color body = Hex("#2c3540");
        Color bodyDark = Hex("#222a33");
        Color highlight = Hex("#3f4b58");
        Color seam = Hex("#171c23");
        Color rivet = Hex("#6a7684");
        Color rust = Hex("#7d4526");
        Color rustLight = Hex("#a35c2f");
        Color yellow = Hex("#c9a12f");
        Color yellowDark = Hex("#201f1a");
        Color glass = Hex("#234852");
        Color glassLight = Hex("#4e93a1");
        Color text = Hex("#d8e0ea");

        canvas.Fill(0, 0, 32, 96, frame);
        canvas.Fill(2, 2, 28, 92, body);
        canvas.Fill(2, 2, 2, 92, highlight);
        canvas.Fill(28, 2, 2, 92, bodyDark);

        // Panel seams.
        canvas.Fill(4, 30, 24, 2, seam);
        canvas.Fill(4, 68, 24, 2, seam);
        canvas.Fill(4, 2, 24, 3, seam);

        // Inset panel borders.
        canvas.RectOutline(6, 34, 20, 32, bodyDark);
        canvas.RectOutline(6, 72, 20, 18, bodyDark);

        // Reinforced window with a crack.
        canvas.Fill(10, 76, 12, 12, seam);
        canvas.Fill(11, 77, 10, 10, glass);
        canvas.Fill(12, 78, 3, 3, glassLight);
        canvas.Line(14.5f, 82f, 19f, 86f, glassLight, 1);
        canvas.Line(17f, 85f, 18f, 80f, glassLight, 1);

        // Rivets.
        for (int y = 8; y <= 88; y += 8)
        {
            canvas.Set(4, y, rivet);
            canvas.Set(27, y, rivet);
        }

        // Hazard stripes along the bottom.
        for (int y = 4; y < 10; y++)
        for (int x = 2; x < 30; x++)
        {
            bool stripe = ((x + y) / 3) % 2 == 0;
            canvas.Set(x, y, stripe ? yellow : yellowDark);
        }

        // Crowbar pry slot.
        canvas.Fill(4, 46, 4, 6, frame);
        canvas.Fill(5, 47, 2, 4, seam);

        // Stenciled L1.
        DrawGlyph(canvas, "L", 9, 45, 2, text);
        DrawGlyph(canvas, "1", 17, 45, 2, text);

        // Rust streaks below the window and near the base.
        DrawRustStreak(canvas, 8, 75, 14, rust, rustLight);
        DrawRustStreak(canvas, 23, 75, 10, rust, rustLight);
        DrawRustStreak(canvas, 5, 30, 9, rust, rustLight);
        DrawRustStreak(canvas, 26, 30, 12, rust, rustLight);

        return canvas;
    }

    private static PixelCanvas CreateCrowbarCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(32, 32);

        Color outline = Hex("#3a1810");
        Color main = Hex("#c8522f");
        Color highlight = Hex("#f08356");

        Vector2[] points =
        {
            new Vector2(7f, 7f),
            new Vector2(25f, 24f),
            new Vector2(27f, 27f),
            new Vector2(24f, 29f),
            new Vector2(21f, 28f)
        };

        Vector2[] lowerHook =
        {
            new Vector2(7f, 7f),
            new Vector2(4f, 5f),
            new Vector2(3f, 8f),
            new Vector2(5f, 10f)
        };

        DrawPolyline(canvas, points, outline, 5);
        DrawPolyline(canvas, lowerHook, outline, 5);
        DrawPolyline(canvas, points, main, 3);
        DrawPolyline(canvas, lowerHook, main, 3);

        canvas.Line(8.5f, 8.5f, 23.5f, 22.5f, highlight, 1);
        canvas.Line(25f, 25f, 26f, 26.5f, highlight, 1);

        return canvas;
    }

    private static PixelCanvas CreateLockerBodyCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(32, 64);

        Color frame = Hex("#0d1319");
        Color frameLight = Hex("#3c4d5a");
        Color frameMid = Hex("#2b3b47");
        Color frameDark = Hex("#17212a");
        Color interior = Hex("#070b10");
        Color interiorPanel = Hex("#0c131a");
        Color shelf = Hex("#1f2a34");
        Color shelfLight = Hex("#384754");
        Color rod = Hex("#596774");
        Color rust = Hex("#7d4526");
        Color rustLight = Hex("#a35c2f");

        // Feet.
        canvas.Fill(3, 0, 6, 2, frameDark);
        canvas.Fill(23, 0, 6, 2, frameDark);

        // Cabinet outer frame.
        canvas.Fill(2, 1, 28, 62, frame);
        canvas.Fill(2, 1, 2, 62, frameMid);
        canvas.Fill(3, 1, 1, 62, frameLight);
        canvas.Fill(28, 1, 2, 62, frameDark);
        canvas.Fill(4, 61, 24, 2, frameLight);
        canvas.Fill(4, 1, 24, 2, frameDark);

        // Open interior recess.
        canvas.Fill(5, 5, 22, 54, interior);
        canvas.Fill(10, 5, 1, 54, interiorPanel);
        canvas.Fill(21, 5, 1, 54, interiorPanel);
        canvas.Fill(5, 5, 1, 54, frameDark);
        canvas.Fill(26, 5, 1, 54, frameDark);

        // Hanging rod with hooks.
        canvas.Fill(7, 51, 18, 1, rod);
        for (int x = 9; x <= 23; x += 7)
        {
            canvas.Fill(x, 49, 1, 2, rod);
            canvas.Fill(x - 1, 48, 3, 1, frameMid);
        }

        // Upper shelf.
        canvas.Fill(6, 36, 20, 2, shelf);
        canvas.Fill(6, 38, 20, 1, shelfLight);

        // Lower compartment base / kick plate.
        canvas.Fill(6, 7, 20, 3, frameDark);
        canvas.Fill(6, 10, 20, 1, shelfLight);

        // Faded marks on the back panel.
        canvas.Fill(12, 30, 7, 1, frameMid);
        canvas.Fill(12, 28, 4, 1, frameMid);

        // Rust inside bottom corners.
        DrawRustStreak(canvas, 7, 16, 7, rust, rustLight);
        DrawRustStreak(canvas, 24, 18, 8, rust, rustLight);

        return canvas;
    }

    private static PixelCanvas CreateLockerDoorCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(32, 64);

        Color edge = Hex("#0c1117");
        Color body = Hex("#33444f");
        Color bodyLight = Hex("#4a5f6c");
        Color bodyMid = Hex("#3b4e5a");
        Color bodyDark = Hex("#22303a");
        Color recess = Hex("#0a1015");
        Color ventLight = Hex("#4f6370");
        Color metal = Hex("#8e9ca8");
        Color metalDark = Hex("#56646f");
        Color plate = Hex("#9aa7b2");
        Color brass = Hex("#c9a12f");
        Color rust = Hex("#7d4526");
        Color rustLight = Hex("#a35c2f");

        // Outer silhouette matching the cabinet frame.
        canvas.Fill(2, 1, 28, 62, edge);
        // Door face.
        canvas.Fill(4, 3, 24, 58, body);
        // Bevels.
        canvas.Fill(4, 3, 2, 58, bodyLight);
        canvas.Fill(26, 3, 2, 58, bodyDark);
        canvas.Fill(4, 59, 24, 2, bodyLight);
        canvas.Fill(4, 3, 24, 2, bodyDark);

        // Mid panel.
        canvas.Fill(6, 10, 20, 46, bodyMid);
        canvas.RectOutline(7, 11, 18, 44, bodyDark);
        canvas.Fill(8, 53, 16, 1, Hex("#435865"));

        // Louvers / vents near the top.
        for (int i = 0; i < 4; i++)
        {
            int y = 44 + i * 4;
            canvas.Fill(10, y, 12, 2, recess);
            canvas.Fill(10, y + 2, 12, 1, ventLight);
        }

        // Number plate.
        canvas.Fill(9, 38, 9, 4, metalDark);
        canvas.Fill(10, 39, 7, 2, plate);
        canvas.Set(12, 40, bodyDark);
        canvas.Set(14, 40, bodyDark);

        // Handle recess, bar, and lock.
        canvas.Fill(19, 22, 5, 14, recess);
        canvas.Fill(20, 23, 3, 12, metalDark);
        canvas.Fill(21, 24, 1, 10, metal);
        canvas.Disc(21.5f, 29.5f, 1.3f, brass);
        canvas.Set(21, 29, recess);

        // Hinges on the left edge.
        for (int hy = 12; hy <= 51; hy += 13)
        {
            canvas.Fill(4, hy, 3, 4, metalDark);
            canvas.Fill(5, hy + 1, 1, 2, metal);
        }

        // Bottom kick seam.
        canvas.Fill(6, 5, 20, 1, bodyDark);

        // Scratches.
        canvas.Line(9f, 20f, 14f, 10f, bodyLight, 1);
        canvas.Line(22f, 8f, 25f, 12f, bodyDark, 1);

        // Rust streaks.
        DrawRustStreak(canvas, 7, 18, 9, rust, rustLight);
        DrawRustStreak(canvas, 24, 14, 8, rust, rustLight);
        DrawRustStreak(canvas, 16, 8, 4, rust, rustLight);

        return canvas;
    }

    private static int PixelNoise(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 255;
        }
    }


    // Single-leaf placeholder steel door (96x40 px = 3 x 1.25 tiles, PPU 32)
    // across the Locker Room doorway. One hinged slab, one slit window, one
    // deadbolt bar, one pull handle and lock housing keep it reading as one
    // lower door with no upper header or second leaf.
    private static PixelCanvas CreatePassageDoorCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(96, 40);

        Color frame = Hex("#070b10");
        Color shadow = Hex("#0a1016");
        Color trimDark = Hex("#131b23");
        Color trim = Hex("#24313d");
        Color trimLight = Hex("#405262");
        Color bodyDark = Hex("#1c2630");
        Color body = Hex("#2f3d49");
        Color bodyMid = Hex("#374856");
        Color bodyLight = Hex("#4e6272");
        Color highlight = Hex("#738997");
        Color steelDark = Hex("#556877");
        Color steel = Hex("#91a3b0");
        Color seam = Hex("#0c1118");
        Color hazard = Hex("#c9a12f");
        Color hazardLight = Hex("#dcb63f");
        Color hazardDark = Hex("#1b1a15");
        Color rust = Hex("#7d4526");
        Color rustLight = Hex("#a35c2f");
        Color glassDark = Hex("#132b34");
        Color glass = Hex("#214d59");
        Color glassLight = Hex("#4b94a1");
        Color amber = Hex("#e6a84f");
        Color amberCore = Hex("#ffe8a3");
        Color text = Hex("#c3ced8");

        // Dark outer housing and threshold.
        canvas.Fill(0, 0, 96, 40, frame);
        canvas.Fill(0, 1, 96, 1, shadow);
        canvas.Fill(2, 2, 92, 2, trimDark);
        canvas.Fill(3, 4, 90, 5, trim);

        // Hazard-striped kick band along the bottom.
        for (int py = 4; py < 9; py++)
        for (int px = 3; px < 93; px++)
        {
            bool stripe = ((px + py) / 4) % 2 == 0;
            Color hz = stripe ? hazard : hazardDark;
            if (stripe && PixelNoise(px, py, 113) % 12 == 0) hz = hazardLight;
            if (PixelNoise(px, py, 127) % 15 == 0) hz = Color.Lerp(hz, shadow, 0.8f);
            canvas.Set(px, py, hz);
        }
        canvas.Fill(3, 3, 90, 1, trimLight);

        // One steel door leaf across the full doorway.
        canvas.Fill(4, 9, 87, 25, body);
        canvas.Fill(4, 10, 1, 23, bodyLight);
        canvas.Fill(90, 10, 1, 23, bodyDark);
        canvas.Fill(4, 33, 87, 1, bodyMid);

        // Single recessed mid panel.
        canvas.Fill(9, 12, 77, 12, bodyDark);
        canvas.RectOutline(9, 12, 77, 12, seam);
        canvas.Fill(10, 13, 75, 10, bodyMid);
        canvas.Fill(10, 22, 75, 1, bodyLight);

        // Horizontal trim rib between the mid panel and window strip.
        canvas.Fill(4, 24, 87, 1, bodyDark);
        canvas.Fill(4, 25, 87, 1, bodyLight);

        // One armored slit window centered on the leaf.
        DrawDoorWindow(canvas, 34, 26, 28, 7, frame, trimDark, glassDark, glass, glassLight);

        // Top beam.
        canvas.Fill(4, 31, 87, 7, bodyDark);
        canvas.Fill(4, 37, 87, 1, bodyMid);
        canvas.Fill(4, 31, 87, 1, trim);

        // Single continuous deadbolt bar across the leaf.
        canvas.Fill(7, 18, 82, 4, seam);
        canvas.Fill(8, 19, 80, 2, steelDark);
        canvas.Fill(8, 20, 80, 1, steel);

        // One pull handle near the strike edge.
        DrawPullHandle(canvas, 84, 13, 13, frame, steelDark, steel, highlight);

        // Heavy lock housing.
        canvas.Fill(64, 10, 17, 19, frame);
        canvas.Fill(66, 12, 13, 15, trim);
        canvas.RectOutline(66, 12, 13, 15, trimLight);
        canvas.Fill(69, 15, 7, 8, trimDark);
        canvas.Disc(72f, 19f, 4.6f, frame);
        canvas.Disc(72f, 19f, 3.7f, steelDark);
        canvas.Disc(72f, 19f, 2.4f, steel);
        canvas.Disc(72f, 19f, 1.1f, bodyDark);
        canvas.Line(72f, 19f, 72f, 22f, trimDark, 1);
        canvas.Line(72f, 19f, 74.5f, 18f, trimDark, 1);
        // Status lens (closed / unlocked placeholder).
        canvas.Disc(72f, 25f, 2.1f, frame);
        canvas.Disc(72f, 25f, 1.5f, amber);
        canvas.Set(72, 25, amberCore);
        canvas.Fill(67, 13, 1, 1, boltColor());
        canvas.Fill(77, 13, 1, 1, boltColor());
        canvas.Fill(67, 26, 1, 1, boltColor());
        canvas.Fill(77, 26, 1, 1, boltColor());

        // Stencilled room label across the top beam.
        DrawStencilText(canvas, "LOCKER", 36, 32, 1, text);

        // Hinges on the left edge only.
        int[] hingeYs = { 11, 19, 27 };
        for (int i = 0; i < hingeYs.Length; i++)
        {
            int hy = hingeYs[i];
            canvas.Fill(1, hy, 6, 5, frame);
            canvas.Fill(2, hy + 1, 4, 3, trim);
            canvas.Fill(2, hy + 3, 4, 1, trimLight);
            canvas.Fill(3, hy + 1, 1, 3, steelDark);
        }

        // Rivets along the leaf edges and top beam.
        for (int y = 12; y <= 31; y += 6)
        {
            canvas.Set(6, y, steelDark);
            canvas.Set(88, y, steelDark);
        }
        for (int x = 12; x <= 84; x += 12)
        {
            if (x >= 32 && x <= 62) continue; // keep the stencil label clear
            canvas.Set(x, 36, steelDark);
        }

        // Weathered wear, scratches and rust.
        DrawRustStreak(canvas, 6, 27, 9, rust, rustLight);
        DrawRustStreak(canvas, 89, 27, 10, rust, rustLight);
        DrawRustStreak(canvas, 15, 22, 8, rust, rustLight);
        DrawRustStreak(canvas, 61, 12, 7, rust, rustLight);
        DrawRustStreak(canvas, 86, 18, 8, rust, rustLight);
        DrawRustStreak(canvas, 28, 9, 4, rust, rustLight);
        DrawRustStreak(canvas, 76, 9, 5, rust, rustLight);
        DrawRustStreak(canvas, 44, 21, 7, rust, rustLight);
        canvas.Line(17f, 28f, 21f, 30f, bodyLight, 1);
        canvas.Line(68f, 29f, 72f, 28f, glassLight, 1);
        canvas.Line(50f, 14f, 55f, 16f, steam(trimLight, body, 0.45f), 1);
        canvas.Line(24f, 15f, 29f, 13f, bodyLight, 1);
        canvas.Set(40, 17, bodyDark);
        canvas.Set(41, 18, bodyDark);
        canvas.Set(18, 22, bodyDark);
        canvas.Set(58, 13, bodyDark);
        canvas.Set(83, 22, bodyDark);

        // Final dark silhouette frame.
        canvas.Fill(0, 38, 96, 2, frame);
        canvas.Fill(0, 0, 96, 2, frame);
        canvas.Fill(0, 0, 2, 40, frame);
        canvas.Fill(94, 0, 2, 40, frame);

        return canvas;
    }

    private static Color boltColor() { return Hex("#6b7d8e"); }
    private static Color steam(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

    private static void DrawDoorWindow(PixelCanvas canvas, int x, int y, int w, int h, Color frame, Color trim, Color glassDark, Color glass, Color glassLight)
    {
        canvas.Fill(x, y, w, h, frame);
        canvas.Fill(x + 1, y + 1, w - 2, h - 2, trim);
        canvas.Fill(x + 2, y + 2, w - 4, h - 4, glassDark);
        canvas.Fill(x + 2, y + h - 4, w - 4, 2, glass);
        canvas.Fill(x + 3, y + h - 4, w - 9, 1, glassLight);
        canvas.Line(x + w - 8, y + 2, x + w - 5, y + 5, glassLight, 1);
        canvas.Line(x + 6, y + 2, x + 4, y + 4, trim, 1);
        canvas.Set(x + 1, y + h - 2, steelRivet());
        canvas.Set(x + w - 2, y + h - 2, steelRivet());
    }

    private static Color steelRivet() { return Hex("#556877"); }

    private static void DrawPullHandle(PixelCanvas canvas, int x, int y, int h, Color frame, Color steelDark, Color steel, Color highlight)
    {
        canvas.Fill(x, y, 3, h, frame);
        canvas.Fill(x + 1, y + 1, 1, h - 2, steelDark);
        canvas.Fill(x + 1, y + 1, 1, h - 3, steel);
        canvas.Fill(x + 1, y + h - 2, 1, 1, highlight);
        canvas.Set(x, y + 1, frame);
        canvas.Set(x + 2, y + 1, frame);
        canvas.Set(x, y + h - 2, frame);
        canvas.Set(x + 2, y + h - 2, frame);
    }

    private static void DrawStencilText(PixelCanvas canvas, string text, int x, int y, int scale, Color color)
    {
        int cursor = x;
        for (int i = 0; i < text.Length; i++)
        {
            DrawStencilGlyph(canvas, text[i], cursor, y, scale, color);
            cursor += 4 * scale;
        }
    }

    private static void DrawStencilGlyph(PixelCanvas canvas, char glyph, int x, int y, int scale, Color color)
    {
        string[] rows;
        switch (glyph)
        {
            case 'L': rows = new[] { "X..", "X..", "X..", "X..", "XXX" }; break;
            case 'O': rows = new[] { "XXX", "X.X", "X.X", "X.X", "XXX" }; break;
            case 'C': rows = new[] { "XXX", "X..", "X..", "X..", "XXX" }; break;
            case 'K': rows = new[] { "X.X", "X.X", "XX.", "X.X", "X.X" }; break;
            case 'E': rows = new[] { "XXX", "X..", "XX.", "X..", "XXX" }; break;
            case 'R': rows = new[] { "XX.", "X.X", "XX.", "X.X", "X.X" }; break;
            default: rows = new[] { "...", "...", "...", "...", "..." }; break;
        }

        for (int row = 0; row < rows.Length; row++)
        for (int col = 0; col < rows[row].Length; col++)
        {
            if (rows[row][col] != 'X') continue;
            int py = y + (rows.Length - 1 - row) * scale;
            canvas.Fill(x + col * scale, py, scale, scale, color);
        }
    }


    private static PixelCanvas CreateCoolingMachineCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(96, 64);

        Color frame = Hex("#10151b");
        Color body = Hex("#2e3944");
        Color bodyLight = Hex("#3d4b58");
        Color bodyDark = Hex("#222a34");
        Color panel = Hex("#1a2129");
        Color vent = Hex("#465361");
        Color ventLight = Hex("#5d6d7d");
        Color pipe = Hex("#3c6570");
        Color pipeLight = Hex("#74b6c2");
        Color rust = Hex("#7d4526");
        Color rustLight = Hex("#a35c2f");
        Color yellow = Hex("#c9a12f");
        Color yellowDark = Hex("#1d1f22");
        Color red = Hex("#b33a2e");
        Color green = Hex("#45b06a");
        Color gauge = Hex("#dfe6ee");

        canvas.Fill(1, 1, 94, 62, frame);
        canvas.Fill(3, 3, 90, 58, body);
        canvas.Fill(3, 52, 90, 9, bodyLight);
        canvas.Fill(3, 49, 90, 2, bodyDark);

        // Hazard stripe base.
        for (int y = 3; y < 9; y++)
        for (int x = 3; x < 93; x++)
        {
            bool stripe = ((x + y) / 4) % 2 == 0;
            canvas.Set(x, y, stripe ? yellow : yellowDark);
        }

        // Left pipe bay.
        canvas.Fill(6, 12, 20, 36, panel);
        for (int i = 0; i < 3; i++)
        {
            int pipeX = 9 + i * 6;
            canvas.Fill(pipeX, 14, 4, 30, pipe);
            canvas.Fill(pipeX, 14, 1, 30, pipeLight);
            canvas.Fill(pipeX - 1, 40, 6, 4, bodyLight);
            canvas.Set(pipeX + 2, 43, red);
        }
        canvas.Fill(7, 13, 18, 1, bodyDark);

        // Center top vent grille.
        canvas.Fill(29, 37, 22, 14, panel);
        for (int y = 39; y < 50; y += 3)
            canvas.Fill(31, y, 18, 1, vent);

        // Center control panel.
        canvas.Fill(29, 14, 22, 20, panel);
        canvas.RectOutline(31, 16, 18, 16, bodyLight);
        canvas.Disc(35f, 28f, 1.4f, red);
        canvas.Disc(40f, 28f, 1.4f, yellow);
        canvas.Disc(45f, 28f, 1.4f, green);
        canvas.Fill(34, 19, 12, 5, bodyDark);
        canvas.Fill(35, 20, 7, 3, gauge);

        // Right fan housing.
        canvas.Disc(72f, 32f, 20f, frame);
        canvas.Disc(72f, 32f, 18f, panel);
        canvas.Disc(72f, 32f, 14f, bodyDark);

        for (int i = 0; i < 4; i++)
        {
            float angle = (i * 90f + 25f) * Mathf.Deg2Rad;
            float x = 72f + Mathf.Cos(angle) * 12f;
            float y = 32f + Mathf.Sin(angle) * 12f;
            canvas.Line(72f, 32f, x, y, vent, 5);
            canvas.Line(72f, 32f, x, y, ventLight, 1);
        }

        canvas.Disc(72f, 32f, 4f, bodyLight);
        canvas.Disc(72f, 32f, 2f, panel);

        // Housing bolts.
        canvas.Disc(56f, 16f, 1.6f, bodyLight);
        canvas.Disc(88f, 16f, 1.6f, bodyLight);
        canvas.Disc(56f, 48f, 1.6f, bodyLight);
        canvas.Disc(88f, 48f, 1.6f, bodyLight);

        // Rust streaks.
        DrawRustStreak(canvas, 7, 12, 7, rust, rustLight);
        DrawRustStreak(canvas, 88, 51, 8, rust, rustLight);
        DrawRustStreak(canvas, 52, 49, 6, rust, rustLight);

        return canvas;
    }

    private static PixelCanvas CreateDeskCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(64, 32);

        Color frame = Hex("#10151b");
        Color top = Hex("#3b444e");
        Color topLight = Hex("#4c5865");
        Color topDark = Hex("#2a3139");
        Color leg = Hex("#1b2128");

        canvas.Fill(2, 2, 10, 10, leg);
        canvas.Fill(52, 2, 10, 10, leg);
        canvas.Fill(2, 8, 60, 22, frame);
        canvas.Fill(3, 9, 58, 20, top);
        canvas.Fill(3, 26, 58, 3, topLight);
        canvas.Fill(3, 9, 58, 2, topDark);
        canvas.Fill(16, 10, 2, 14, topDark);
        canvas.Fill(36, 10, 2, 14, topDark);
        canvas.Fill(24, 22, 4, 1, topLight);
        canvas.Fill(44, 13, 5, 1, topDark);

        return canvas;
    }

    private static PixelCanvas CreateNoteCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(32, 32);

        Color shadow = new Color(0f, 0f, 0f, 0.35f);
        Color board = Hex("#6b4a30");
        Color boardDark = Hex("#3c291b");
        Color boardLight = Hex("#8c6442");
        Color paper = Hex("#d9d3bf");
        Color paperDark = Hex("#b8b29e");
        Color ink = Hex("#4f4d45");
        Color clip = Hex("#9aa3ad");
        Color clipDark = Hex("#5c646d");
        Color pin = Hex("#c0463a");

        canvas.Fill(6, 3, 20, 27, shadow);
        canvas.Fill(4, 4, 22, 26, boardDark);
        canvas.Fill(5, 5, 20, 24, board);
        canvas.Fill(5, 5, 20, 2, boardLight);
        canvas.Fill(8, 7, 14, 19, paper);
        canvas.Fill(8, 25, 14, 1, paperDark);

        for (int i = 0; i < 5; i++)
            canvas.Fill(10, 20 - i * 3, i == 4 ? 7 : 10, 1, ink);

        canvas.Fill(11, 25, 10, 4, clipDark);
        canvas.Fill(12, 26, 8, 3, clip);
        canvas.Fill(14, 27, 4, 2, clipDark);
        canvas.Fill(17, 9, 3, 3, pin);

        return canvas;
    }

    private static PixelCanvas CreateStatusLightCanvas()
    {
        PixelCanvas canvas = new PixelCanvas(8, 8);
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            float dx = (x + 0.5f) - 4f;
            float dy = (y + 0.5f) - 4f;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            if (distance > 4f) continue;
            float alpha = Mathf.Clamp01(1f - distance / 4f);
            alpha *= alpha;
            canvas.Set(x, y, new Color(1f, 1f, 1f, alpha));
        }

        canvas.Fill(3, 3, 2, 2, Color.white);
        return canvas;
    }

    private static void DrawGlyph(PixelCanvas canvas, string glyph, int x, int y, int scale, Color color)
    {
        string[] rows = glyph switch
        {
            "L" => new[] { "X..", "X..", "X..", "X..", "XXX" },
            "1" => new[] { ".X.", "XX.", ".X.", ".X.", "XXX" },
            _ => new[] { "...", "...", "...", "...", "..." }
        };

        for (int row = 0; row < rows.Length; row++)
        for (int col = 0; col < rows[row].Length; col++)
        {
            if (rows[row][col] != 'X') continue;
            int py = y + (rows.Length - 1 - row) * scale;
            canvas.Fill(x + col * scale, py, scale, scale, color);
        }
    }

    private static void DrawPolyline(PixelCanvas canvas, Vector2[] points, Color color, int thickness)
    {
        for (int i = 0; i < points.Length - 1; i++)
            canvas.Line(points[i].x, points[i].y, points[i + 1].x, points[i + 1].y, color, thickness);
    }

    private static void DrawRustStreak(PixelCanvas canvas, int x, int topY, int length, Color rust, Color rustLight)
    {
        for (int i = 0; i < length; i++)
        {
            int y = topY - i;
            Color color = (i % 3 == 0) ? rustLight : rust;
            canvas.Set(x, y, color);
            if (i % 4 == 0) canvas.Set(x + 1, y, rust);
            if (i % 5 == 2 && x > 0) canvas.Set(x - 1, y, rust);
        }
    }

    private sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        private readonly Color[] pixels;

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(0f, 0f, 0f, 0f);
        }

        public Color Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return Color.clear;
            return pixels[y * Width + x];
        }

        public void Set(int x, int y, Color color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return;
            pixels[y * Width + x] = color;
        }

        public void Fill(int x, int y, int width, int height, Color color)
        {
            for (int px = x; px < x + width; px++)
            for (int py = y; py < y + height; py++)
                Set(px, py, color);
        }

        public void RectOutline(int x, int y, int width, int height, Color color)
        {
            Fill(x, y, width, 1, color);
            Fill(x, y + height - 1, width, 1, color);
            Fill(x, y, 1, height, color);
            Fill(x + width - 1, y, 1, height, color);
        }

        public void Disc(float cx, float cy, float radius, Color color)
        {
            int minX = Mathf.FloorToInt(cx - radius);
            int maxX = Mathf.CeilToInt(cx + radius);
            int minY = Mathf.FloorToInt(cy - radius);
            int maxY = Mathf.CeilToInt(cy + radius);

            for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                float dx = (x + 0.5f) - cx;
                float dy = (y + 0.5f) - cy;
                if (dx * dx + dy * dy <= radius * radius)
                    Set(x, y, color);
            }
        }

        public void Line(float x0, float y0, float x1, float y1, Color color, int thickness = 1)
        {
            float distance = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance * 2f));
            float radius = Mathf.Max(0.5f, thickness * 0.5f);

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(x0, x1, t);
                float y = Mathf.Lerp(y0, y1, t);
                Disc(x, y, radius, color);
            }
        }

        public Texture2D ToTexture()
        {
            Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
