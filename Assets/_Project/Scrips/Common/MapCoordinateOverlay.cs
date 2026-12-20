using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
// Play-mode coordinate debugger for map planning.
//
// Auto-creates itself in Play mode (editor / development builds) and shows:
//   - a large cursor-following tag with the tile coordinate under the mouse
//     pointer and the tile's cell type (e.g. "floor_corridor", "wall", "empty")
//   - a top-left readout panel with the cursor tile + world position, Marco's
//     current tile, and a click-two-corners tile rectangle (RectInt(x, y, w, h))
//   - an optional 1-tile grid over the camera view (F2)
//
// The hover readout is refreshed from both the Input System mouse device and
// the OnGUI event stream every frame, so it follows the pointer while hovering
// and does not depend on the player moving.
//
// Controls: F1 toggle overlay, F2 toggle grid, F3 clear selection,
// Left click: set corner A, then corner B, then start a new selection.
// Nothing here changes gameplay state or touches the sound system.
[DefaultExecutionOrder(10000)]
public class MapCoordinateOverlay : MonoBehaviour
{
    private const string PlayerName = "Marco";
    private const string MapRootName = "MAP_GRAYBOX";

    private const float PanelBaseWidth = 560f;
    private const float PanelBaseHeight = 212f;

    private static readonly Color PanelColor = new Color(0.025f, 0.04f, 0.065f, 0.94f);
    private static readonly Color PanelBorderColor = new Color(0.45f, 0.85f, 0.95f, 0.85f);
    private static readonly Color TooltipColor = new Color(0.02f, 0.035f, 0.055f, 0.95f);
    private static readonly Color TitleColor = new Color(1f, 0.90f, 0.62f, 1f);
    private static readonly Color TextColor = new Color(0.90f, 0.93f, 0.97f, 1f);
    private static readonly Color AccentColor = new Color(0.48f, 0.90f, 1f, 1f);
    private static readonly Color HintColor = new Color(0.64f, 0.73f, 0.84f, 1f);
    private static readonly Color GridMinorColor = new Color(1f, 1f, 1f, 0.07f);
    private static readonly Color GridMajorColor = new Color(1f, 1f, 1f, 0.18f);
    private static readonly Color GridMaxColor = new Color(1f, 1f, 1f, 0.30f);
    private static readonly Color CursorFillColor = new Color(0.35f, 0.90f, 1f, 0.12f);
    private static readonly Color CursorLineColor = new Color(0.45f, 0.92f, 1f, 0.98f);
    private static readonly Color CornerFillColor = new Color(1f, 0.74f, 0.25f, 0.10f);
    private static readonly Color CornerLineColor = new Color(1f, 0.80f, 0.30f, 0.95f);
    private static readonly Color RectFillColor = new Color(1f, 0.74f, 0.25f, 0.10f);
    private static readonly Color RectLineColor = new Color(1f, 0.80f, 0.30f, 0.95f);

    private static MapCoordinateOverlay instance;

    private bool visible = true;
    private bool showGrid = true;

    private Camera cam;
    private Transform player;
    private Tilemap floorTilemap;
    private Tilemap wallTilemap;

    private Vector2 playerWorld;
    private Vector2Int playerTile;
    private bool hasPlayer;

    private Vector2 cursorGui;
    private Vector2 cursorWorld;
    private Vector2Int cursorTile;
    private bool hasCursor;

    private bool hasCornerA;
    private bool hasCornerB;
    private Vector2Int cornerA;
    private Vector2Int cornerB;

    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle titleHintStyle;
    private GUIStyle bigStyle;
    private GUIStyle textStyle;
    private GUIStyle selectedTextStyle;
    private GUIStyle hintStyle;
    private GUIStyle buttonStyle;
    private GUIStyle tooltipStyle;
    private Texture2D panelTexture;
    private Texture2D tooltipTexture;

    private int lastF1Frame = -1;
    private int lastF2Frame = -1;
    private int lastF3Frame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("MAP_COORDINATE_OVERLAY");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<MapCoordinateOverlay>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        if (panelTexture != null)
            Destroy(panelTexture);
        if (tooltipTexture != null)
            Destroy(tooltipTexture);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.f1Key.wasPressedThisFrame)
                HotkeyF1();
            else if (visible && keyboard.f2Key.wasPressedThisFrame)
                HotkeyF2();
            else if (visible && keyboard.f3Key.wasPressedThisFrame)
                HotkeyF3();
        }

        if (!visible)
            return;

        RefreshPlayer();
        RefreshCamera();

        Mouse mouse = Mouse.current;
        if (mouse != null)
            SetCursorFromScreen(mouse.position.ReadValue());
    }

    private void HotkeyF1()
    {
        if (lastF1Frame == Time.frameCount)
            return;
        lastF1Frame = Time.frameCount;
        visible = !visible;
    }

    private void HotkeyF2()
    {
        if (lastF2Frame == Time.frameCount)
            return;
        lastF2Frame = Time.frameCount;
        showGrid = !showGrid;
    }

    private void HotkeyF3()
    {
        if (lastF3Frame == Time.frameCount)
            return;
        lastF3Frame = Time.frameCount;
        ClearSelection();
    }

    private void RefreshCamera()
    {
        if (cam != null && cam.isActiveAndEnabled)
            return;

        cam = Camera.main;
        if (cam == null)
            cam = FindAnyObjectByType<Camera>();
    }

    private void RefreshPlayer()
    {
        if (player == null)
        {
            GameObject marco = GameObject.Find(PlayerName);
            if (marco != null)
                player = marco.transform;
        }

        hasPlayer = player != null;
        if (!hasPlayer)
            return;

        playerWorld = player.position;
        playerTile = WorldToTile(playerWorld);
    }

    private void SetCursorFromScreen(Vector2 screen)
    {
        RefreshCamera();

        if (cam == null
            || screen.x < 0f || screen.x > Screen.width
            || screen.y < 0f || screen.y > Screen.height)
        {
            hasCursor = false;
            return;
        }

        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
        cursorWorld = new Vector2(world.x, world.y);
        cursorGui = new Vector2(screen.x, Screen.height - screen.y);
        cursorTile = WorldToTile(cursorWorld);
        hasCursor = true;
    }

    private void SetCursorFromGui(Vector2 gui)
    {
        if (gui.x < 0f || gui.x > Screen.width || gui.y < 0f || gui.y > Screen.height)
        {
            hasCursor = false;
            return;
        }

        SetCursorFromScreen(new Vector2(gui.x, Screen.height - gui.y));
    }

    private void HandleSelectionClick()
    {
        if (!hasCornerA || hasCornerB)
        {
            cornerA = cursorTile;
            hasCornerA = true;
            hasCornerB = false;
            return;
        }

        cornerB = cursorTile;
        hasCornerB = true;
    }

    private void ClearSelection()
    {
        hasCornerA = false;
        hasCornerB = false;
    }

    private static Vector2Int WorldToTile(Vector2 world)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
    }

    private RectInt GetSelectedRect()
    {
        int xMin = Mathf.Min(cornerA.x, cornerB.x);
        int yMin = Mathf.Min(cornerA.y, cornerB.y);
        int xMax = Mathf.Max(cornerA.x, cornerB.x);
        int yMax = Mathf.Max(cornerA.y, cornerB.y);
        return new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
    }

    private float PanelScale
    {
        get { return Mathf.Clamp(Screen.height / 900f, 0.9f, 2.5f); }
    }

    private Rect GetPanelRect(float scale)
    {
        return new Rect(
            14f * scale,
            14f * scale,
            PanelBaseWidth * scale,
            PanelBaseHeight * scale
        );
    }

    private void EnsureStyles()
    {
        if (panelStyle != null)
            return;

        panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        panelTexture.SetPixel(0, 0, PanelColor);
        panelTexture.Apply();
        panelTexture.hideFlags = HideFlags.HideAndDontSave;

        tooltipTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tooltipTexture.SetPixel(0, 0, TooltipColor);
        tooltipTexture.Apply();
        tooltipTexture.hideFlags = HideFlags.HideAndDontSave;

        panelStyle = new GUIStyle();
        panelStyle.normal.background = panelTexture;
        panelStyle.padding = new RectOffset(4, 4, 4, 4);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.normal.textColor = TitleColor;

        titleHintStyle = new GUIStyle(GUI.skin.label);
        titleHintStyle.alignment = TextAnchor.MiddleRight;
        titleHintStyle.normal.textColor = HintColor;

        bigStyle = new GUIStyle(GUI.skin.label);
        bigStyle.fontStyle = FontStyle.Bold;
        bigStyle.alignment = TextAnchor.MiddleLeft;
        bigStyle.normal.textColor = AccentColor;

        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.alignment = TextAnchor.MiddleLeft;
        textStyle.normal.textColor = TextColor;

        selectedTextStyle = new GUIStyle(textStyle);
        selectedTextStyle.fontStyle = FontStyle.Bold;
        selectedTextStyle.normal.textColor = TitleColor;

        hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.alignment = TextAnchor.MiddleLeft;
        hintStyle.normal.textColor = HintColor;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontStyle = FontStyle.Bold;

        tooltipStyle = new GUIStyle(GUI.skin.label);
        tooltipStyle.fontStyle = FontStyle.Bold;
        tooltipStyle.alignment = TextAnchor.MiddleLeft;
        tooltipStyle.normal.textColor = Color.white;
    }

    private void OnGUI()
    {
        EnsureStyles();

        Event current = Event.current;
        float scale = PanelScale;
        HandleGuiEvents(current, scale);

        if (!visible)
            return;

        bool repaint = current != null && current.type == EventType.Repaint;
        if (repaint && cam != null)
        {
            if (showGrid)
                DrawGrid(cam);

            if (hasCursor)
                DrawTileHighlight(cam, cursorTile, CursorFillColor, CursorLineColor, 2f * scale);

            if (hasCornerA)
            {
                if (hasCornerB)
                    DrawRectHighlight(cam, GetSelectedRect(), RectFillColor, RectLineColor, 2f * scale);
                else
                    DrawTileHighlight(cam, cornerA, CornerFillColor, CornerLineColor, 2f * scale);
            }
        }

        DrawPanel(scale);

        if (repaint)
            DrawCursorTooltip(scale);
    }

    private void HandleGuiEvents(Event current, float scale)
    {
        if (current == null)
            return;

        if (current.type == EventType.KeyDown)
        {
            if (current.keyCode == KeyCode.F1)
            {
                HotkeyF1();
                current.Use();
            }
            else if (current.keyCode == KeyCode.F2 && visible)
            {
                HotkeyF2();
                current.Use();
            }
            else if (current.keyCode == KeyCode.F3 && visible)
            {
                HotkeyF3();
                current.Use();
            }
            return;
        }

        bool carriesMouse =
            current.type == EventType.Repaint
            || current.type == EventType.MouseMove
            || current.type == EventType.MouseDown
            || current.type == EventType.MouseUp
            || current.type == EventType.MouseDrag
            || current.type == EventType.ScrollWheel;

        if (carriesMouse && visible)
            SetCursorFromGui(current.mousePosition);

        if (visible
            && current.type == EventType.MouseDown
            && current.button == 0
            && !GetPanelRect(scale).Contains(current.mousePosition))
        {
            if (hasCursor)
            {
                HandleSelectionClick();
                current.Use();
            }
        }
    }

    private void DrawPanel(float scale)
    {
        Rect panel = GetPanelRect(scale);
        float border = 2f * scale;

        if (Event.current != null && Event.current.type == EventType.Repaint)
        {
            DrawSolidRect(
                new Rect(panel.x - border, panel.y - border, panel.width + border * 2f, panel.height + border * 2f),
                PanelBorderColor
            );
        }

        GUI.Box(panel, GUIContent.none, panelStyle);

        float pad = 14f * scale;
        float x = panel.x + pad;
        float width = panel.width - pad * 2f;
        float y = panel.y + 10f * scale;

        titleStyle.fontSize = Mathf.RoundToInt(22f * scale);
        titleHintStyle.fontSize = Mathf.RoundToInt(13f * scale);
        bigStyle.fontSize = Mathf.RoundToInt(22f * scale);
        textStyle.fontSize = Mathf.RoundToInt(15f * scale);
        selectedTextStyle.fontSize = Mathf.RoundToInt(15f * scale);
        hintStyle.fontSize = Mathf.RoundToInt(13f * scale);
        buttonStyle.fontSize = Mathf.RoundToInt(14f * scale);
        tooltipStyle.fontSize = Mathf.RoundToInt(18f * scale);

        float titleRow = 27f * scale;
        GUI.Label(new Rect(x, y, width * 0.46f, titleRow), "MAP COORDINATES", titleStyle);
        GUI.Label(
            new Rect(x + width * 0.42f, y, width * 0.58f, titleRow),
            $"F1 hide  ·  F2 grid {(showGrid ? "ON" : "OFF")}  ·  F3 clear",
            titleHintStyle
        );
        y += titleRow + 1f * scale;

        string cursorLine = hasCursor
            ? $"MOUSE  ({cursorTile.x}, {cursorTile.y})   {DescribeCell(cursorTile)}"
            : "MOUSE  —  hover the pointer over the map";
        GUI.Label(new Rect(x, y, width, 30f * scale), cursorLine, bigStyle);
        y += 32f * scale;

        string worldLine = hasCursor
            ? $"world ({cursorWorld.x:0.00}, {cursorWorld.y:0.00})  ·  1 tile = 1 unit = 32 px"
            : "world (—, —)  ·  1 tile = 1 unit = 32 px";
        GUI.Label(new Rect(x, y, width, 22f * scale), worldLine, hintStyle);
        y += 22f * scale;

        string playerLine = hasPlayer
            ? $"Player tile  ({playerTile.x}, {playerTile.y})   world ({playerWorld.x:0.00}, {playerWorld.y:0.00})"
            : "Player tile  —  Marco not found";
        GUI.Label(new Rect(x, y, width, 22f * scale), playerLine, textStyle);
        y += 22f * scale;

        GUI.Label(
            new Rect(x, y, width, 22f * scale),
            GetSelectionText(),
            hasCornerA && hasCornerB ? selectedTextStyle : textStyle
        );
        y += 24f * scale;

        GUI.Label(
            new Rect(x, y, width, 20f * scale),
            "LMB: corner A → corner B → new selection   (clicks on this panel are ignored)",
            hintStyle
        );
        y += 22f * scale;

        float buttonHeight = 32f * scale;
        float gap = 8f * scale;
        float small = width * 0.23f;
        float big = width - small * 2f - gap * 2f;

        GUI.enabled = hasCornerA && hasCornerB;
        if (GUI.Button(new Rect(x, y, big, buttonHeight), "Copy RectInt(x, y, w, h)", buttonStyle))
            GUIUtility.systemCopyBuffer = GetRectIntText();
        GUI.enabled = true;

        if (GUI.Button(new Rect(x + big + gap, y, small, buttonHeight), "Copy player tile", buttonStyle))
            GUIUtility.systemCopyBuffer = $"({playerTile.x}, {playerTile.y})";

        if (GUI.Button(new Rect(x + big + gap * 2f + small, y, small, buttonHeight), "Clear (F3)", buttonStyle))
            ClearSelection();
    }

    private void DrawCursorTooltip(float scale)
    {
        if (!hasCursor)
            return;

        Rect panel = GetPanelRect(scale);
        if (panel.Contains(cursorGui))
            return;

        tooltipStyle.fontSize = Mathf.RoundToInt(18f * scale);

        string text = $"tile ({cursorTile.x}, {cursorTile.y})  ·  {DescribeCell(cursorTile)}";
        Vector2 textSize = tooltipStyle.CalcSize(new GUIContent(text));
        float padX = 10f * scale;
        float padY = 6f * scale;
        float boxWidth = textSize.x + padX * 2f;
        float boxHeight = Mathf.Max(textSize.y, 20f * scale) + padY * 2f;

        float boxX = cursorGui.x + 22f * scale;
        float boxY = cursorGui.y + 20f * scale;

        if (boxX + boxWidth > Screen.width - 4f)
            boxX = cursorGui.x - boxWidth - 14f * scale;
        if (boxY + boxHeight > Screen.height - 4f)
            boxY = cursorGui.y - boxHeight - 12f * scale;

        boxX = Mathf.Clamp(boxX, 4f, Mathf.Max(4f, Screen.width - boxWidth - 4f));
        boxY = Mathf.Clamp(boxY, 4f, Mathf.Max(4f, Screen.height - boxHeight - 4f));

        Rect box = new Rect(boxX, boxY, boxWidth, boxHeight);
        float border = 2f * scale;

        DrawSolidRect(
            new Rect(box.x - border, box.y - border, box.width + border * 2f, box.height + border * 2f),
            CursorLineColor
        );
        DrawSolidRect(box, TooltipColor);
        GUI.Label(
            new Rect(box.x + padX, box.y + padY, textSize.x, box.height - padY * 2f),
            text,
            tooltipStyle
        );
    }

    private string GetSelectionText()
    {
        if (!hasCornerA)
            return "Rect: click a tile to set corner A";

        if (!hasCornerB)
            return $"Rect A: ({cornerA.x}, {cornerA.y})  —  click corner B";

        RectInt r = GetSelectedRect();
        return $"RectInt({r.x}, {r.y}, {r.width}, {r.height})   x={r.xMin}..{r.xMax - 1}, y={r.yMin}..{r.yMax - 1}";
    }

    private string GetRectIntText()
    {
        if (!hasCornerA || !hasCornerB)
            return "";

        RectInt r = GetSelectedRect();
        return $"RectInt({r.x}, {r.y}, {r.width}, {r.height})";
    }

    private void EnsureTilemaps()
    {
        if (floorTilemap != null && wallTilemap != null)
            return;

        GameObject root = GameObject.Find(MapRootName);
        if (root == null)
            return;

        Transform grid = root.transform.Find("Grid");
        if (grid == null)
            return;

        if (floorTilemap == null)
        {
            Transform floor = grid.Find("Floor");
            if (floor != null)
                floorTilemap = floor.GetComponent<Tilemap>();
        }

        if (wallTilemap == null)
        {
            Transform walls = grid.Find("Walls");
            if (walls != null)
                wallTilemap = walls.GetComponent<Tilemap>();
        }
    }

    private string DescribeCell(Vector2Int tile)
    {
        EnsureTilemaps();

        Vector3Int cell = new Vector3Int(tile.x, tile.y, 0);

        if (wallTilemap != null)
        {
            TileBase wall = wallTilemap.GetTile(cell);
            if (wall != null)
                return "wall";
        }

        if (floorTilemap != null)
        {
            TileBase floor = floorTilemap.GetTile(cell);
            if (floor != null)
                return floor.name;
        }

        return "empty";
    }

    private static float ScreenX(Camera camera, float worldX)
    {
        return camera.WorldToScreenPoint(new Vector3(worldX, 0f, 0f)).x;
    }

    private static float ScreenY(Camera camera, float worldY)
    {
        return Screen.height - camera.WorldToScreenPoint(new Vector3(0f, worldY, 0f)).y;
    }

    private void DrawGrid(Camera camera)
    {
        Vector3 bottomLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector3 topRight = camera.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        int minX = Mathf.FloorToInt(bottomLeft.x);
        int maxX = Mathf.CeilToInt(topRight.x);
        int minY = Mathf.FloorToInt(bottomLeft.y);
        int maxY = Mathf.CeilToInt(topRight.y);

        for (int x = minX; x <= maxX; x++)
        {
            float sx = ScreenX(camera, x);
            if (sx < 0f || sx > Screen.width)
                continue;

            Color color = x % 10 == 0 ? GridMaxColor : (x % 5 == 0 ? GridMajorColor : GridMinorColor);
            float thickness = x % 5 == 0 ? 2f : 1f;
            DrawSolidRect(new Rect(Mathf.Round(sx), 0f, thickness, Screen.height), color);
        }

        for (int y = minY; y <= maxY; y++)
        {
            float sy = ScreenY(camera, y);
            if (sy < 0f || sy > Screen.height)
                continue;

            Color color = y % 10 == 0 ? GridMaxColor : (y % 5 == 0 ? GridMajorColor : GridMinorColor);
            float thickness = y % 5 == 0 ? 2f : 1f;
            DrawSolidRect(new Rect(0f, Mathf.Round(sy), Screen.width, thickness), color);
        }
    }

    private static void DrawTileHighlight(Camera camera, Vector2Int tile, Color fill, Color line, float thickness)
    {
        DrawWorldRect(camera, tile.x, tile.y, 1f, 1f, fill, line, thickness);
    }

    private static void DrawRectHighlight(Camera camera, RectInt cells, Color fill, Color line, float thickness)
    {
        DrawWorldRect(camera, cells.xMin, cells.yMin, cells.width, cells.height, fill, line, thickness);
    }

    private static void DrawWorldRect(Camera camera, float worldX, float worldY, float worldWidth, float worldHeight, Color fill, Color line, float thickness)
    {
        float left = ScreenX(camera, worldX);
        float right = ScreenX(camera, worldX + worldWidth);
        float top = ScreenY(camera, worldY + worldHeight);
        float bottom = ScreenY(camera, worldY);

        Rect rect = Rect.MinMaxRect(left, top, right, bottom);

        DrawSolidRect(rect, fill);

        DrawSolidRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), line);
        DrawSolidRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), line);
        DrawSolidRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), line);
        DrawSolidRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), line);
    }

    private static void DrawSolidRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
#endif
