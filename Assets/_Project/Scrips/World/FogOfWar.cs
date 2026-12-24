using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Option A visibility with smooth fog:
// 360-degree line of sight with wall shadows, rendered as one soft black
// overlay. Visibility is sampled with an angular ray fan against the Obstacle
// layer, then softened into a smooth gradient mask (no tile-sized fog cells).
//
// Structures marked with FogReveal (doors, machines, lockers, notes, desks)
// are stamped clear as a whole once any part of them is logically visible,
// so sprites are never cut in half by the fog edge.
public class FogOfWar : MonoBehaviour
{
    private const int RayCount = 1440;
    private const float TwoPi = Mathf.PI * 2f;
    private static readonly float[] SampleFractions = { 0.12f, 0.5f, 0.88f };
    // Marco's collider sits at his feet (y 0..0.25). Keeping the vision origin
    // low inside that collider stops it from ending up inside an Obstacle (such
    // as the cooling machine) when he hugs it, which used to black out the room.
    private static readonly Vector2 VisionOriginOffset = new Vector2(0f, 0.15f);

    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Camera viewCamera;

    [Header("Vision")]
    [SerializeField] private float updateInterval = 0.1f;
    [SerializeField] private float texelsPerUnit = 5f;
    [SerializeField] private float viewPadding = 2f;
    [SerializeField] private float idleRefreshInterval = 0.25f;
    [SerializeField] private LayerMask blockerMask;

    [Header("Map")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallTilemap;

    [Header("Look")]
    [SerializeField] private Color fogColor = new Color(0.02f, 0.027f, 0.039f, 1f);
    [SerializeField] private int sortingOrder = 8;

    private static readonly Vector2Int[] WallNeighborOffsets =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };
    private readonly List<FogReveal> reveals = new List<FogReveal>();
    private readonly List<Vector2Int> postBlurWalls = new List<Vector2Int>();
    private readonly HashSet<Vector2Int> visitedWalls = new HashSet<Vector2Int>();
    private readonly Queue<Vector2Int> pendingWalls = new Queue<Vector2Int>();
    private readonly Rect[] hiddenFloorRects = new Rect[8];
    private readonly HashSet<Vector2Int> visibleFloor = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> wallSeeds = new HashSet<Vector2Int>();
    private readonly float[] rayClearance = new float[RayCount];

    private SpriteRenderer fogRenderer;
    private Texture2D fogTexture;
    private Sprite fogSprite;
    private Color32[] pixels;
    private float[] maskA;
    private float[] maskB;
    private int maskWidth;
    private int maskHeight;
    private float maskWorldMinX;
    private float maskWorldMinY;
    private Vector2 visionOrigin;

    private float nextUpdate;
    private float lastFullRefresh;
    private Vector3 lastCameraPosition;
    private Vector2 lastPlayerPosition;
    private bool hasRendered;

    private void Start()
    {
        if (target == null)
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            if (player != null)
                target = player.transform;
        }

        if (viewCamera == null)
            viewCamera = Camera.main;

        if (blockerMask.value == 0)
            blockerMask = LayerMask.GetMask("Obstacle");

        if (floorTilemap == null || wallTilemap == null)
            FindMapTilemaps();

        if (target == null || viewCamera == null)
        {
            enabled = false;
            return;
        }

        FogReveal[] found = FindObjectsByType<FogReveal>(FindObjectsInactive.Exclude);
        reveals.AddRange(found);

        Refresh();
        lastCameraPosition = viewCamera.transform.position;
        lastPlayerPosition = target.position;
        lastFullRefresh = Time.time;
        hasRendered = true;
    }

    private void OnDestroy()
    {
        if (fogSprite != null)
            Destroy(fogSprite);
        if (fogTexture != null)
            Destroy(fogTexture);
    }

    private void Update()
    {
        if (target == null || viewCamera == null)
            return;

        if (Time.time < nextUpdate)
            return;

        nextUpdate = Time.time + Mathf.Max(0.03f, updateInterval);

        bool moved = !hasRendered
            || (viewCamera.transform.position - lastCameraPosition).sqrMagnitude > 0.0001f
            || ((Vector2)target.position - lastPlayerPosition).sqrMagnitude > 0.0001f;

        if (!moved && Time.time - lastFullRefresh < Mathf.Max(0.05f, idleRefreshInterval))
            return;

        Refresh();
        lastCameraPosition = viewCamera.transform.position;
        lastPlayerPosition = target.position;
        lastFullRefresh = Time.time;
        hasRendered = true;
    }

    public void Configure(
        Transform visionTarget,
        Camera camera,
        Tilemap floorMap,
        Tilemap wallMap,
        LayerMask blockers
    )
    {
        target = visionTarget;
        viewCamera = camera;
        floorTilemap = floorMap;
        wallTilemap = wallMap;
        blockerMask = blockers;
    }

    private void FindMapTilemaps()
    {
        GameObject grid = GameObject.Find("MAP_GRAYBOX/Grid");
        if (grid == null)
            return;

        if (floorTilemap == null)
        {
            Transform floor = grid.transform.Find("Floor");
            if (floor != null)
                floorTilemap = floor.GetComponent<Tilemap>();
        }

        if (wallTilemap == null)
        {
            Transform walls = grid.transform.Find("Walls");
            if (walls != null)
                wallTilemap = walls.GetComponent<Tilemap>();
        }
    }

    private void Refresh()
    {
        Vector3 bottomLeft = viewCamera.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector3 topRight = viewCamera.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        float ppu = Mathf.Max(1f, texelsPerUnit);
        float viewMinX = bottomLeft.x - viewPadding;
        float viewMinY = bottomLeft.y - viewPadding;
        float viewMaxX = topRight.x + viewPadding;
        float viewMaxY = topRight.y + viewPadding;

        int width = Mathf.Clamp(Mathf.CeilToInt((viewMaxX - viewMinX) * ppu), 16, 512);
        int height = Mathf.Clamp(Mathf.CeilToInt((viewMaxY - viewMinY) * ppu), 16, 512);
        EnsureMask(width, height);

        maskWorldMinX = viewMinX;
        maskWorldMinY = viewMinY;
        visionOrigin = ResolveVisionOrigin();

        CastClearanceRays(maxRange: 512f);

        // 1. Fill the mask from the ray fan: beyond the first wall hit = fog.
        for (int y = 0; y < height; y++)
        {
            float worldY = maskWorldMinY + (y + 0.5f) / ppu;
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                float worldX = maskWorldMinX + (x + 0.5f) / ppu;
                maskA[row + x] = IsPointClear(worldX, worldY) ? 0f : 1f;
            }
        }

        // 2. Find the visible floor cells that seed wall and structure reveal.
        visibleFloor.Clear();
        wallSeeds.Clear();
        int cellMinX = Mathf.FloorToInt(maskWorldMinX) - 1;
        int cellMaxX = Mathf.CeilToInt(maskWorldMinX + width / ppu) + 1;
        int cellMinY = Mathf.FloorToInt(maskWorldMinY) - 1;
        int cellMaxY = Mathf.CeilToInt(maskWorldMinY + height / ppu) + 1;

        if (floorTilemap != null)
        {
            BoundsInt floorBounds = floorTilemap.cellBounds;
            int minX = Mathf.Max(cellMinX, floorBounds.xMin);
            int maxX = Mathf.Min(cellMaxX, floorBounds.xMax - 1);
            int minY = Mathf.Max(cellMinY, floorBounds.yMin);
            int maxY = Mathf.Min(cellMaxY, floorBounds.yMax - 1);

            for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!floorTilemap.HasTile(cell))
                    continue;

                Vector2 center = new Vector2(x + 0.5f, y + 0.5f);
                if (!IsPointClear(center.x, center.y))
                    continue;

                Vector2Int key = new Vector2Int(x, y);
                visibleFloor.Add(key);
                wallSeeds.Add(key);
            }
        }

        // 3. Structures: decide which ones are logically visible and let their
        //    footprint seed the wall reveal behind them.
        List<Bounds> visibleRevealBounds = new List<Bounds>();
        for (int i = reveals.Count - 1; i >= 0; i--)
        {
            FogReveal reveal = reveals[i];
            if (reveal == null)
            {
                reveals.RemoveAt(i);
                continue;
            }

            if (!reveal.TryGetWorldBounds(out Bounds bounds))
                continue;

            if (!IsRevealVisible(reveal, bounds))
                continue;

            visibleRevealBounds.Add(bounds);

            int x0 = Mathf.FloorToInt(bounds.min.x + 0.01f);
            int x1 = Mathf.FloorToInt(bounds.max.x - 0.01f);
            int y0 = Mathf.FloorToInt(bounds.min.y + 0.01f);
            int y1 = Mathf.FloorToInt(bounds.max.y - 0.01f);
            for (int cx = x0; cx <= x1; cx++)
            for (int cy = y0; cy <= y1; cy++)
                wallSeeds.Add(new Vector2Int(cx, cy));
        }

        // 4. Wall tiles orthogonally facing visible floor (or a visible
        //    structure) are added before the blur, so wall faces fade into the
        //    fog with the floor. From those seed walls, reveal follows connected
        //    wall tiles so multi-tile-tall wall bands (the 3-tile north bands)
        //    and thin vertical-corridor side walls show as a whole instead of
        //    only the row touching the floor.
        //    Walls that border hidden floor are the exception: clearing them
        //    before the blur would let the soft fog edge bleed through into the
        //    hidden room behind them (for example the Locker Room's north wall
        //    exposing the tops of its lockers from the corridor). Those walls
        //    are cleared after the blur instead.
        postBlurWalls.Clear();
        if (wallTilemap != null)
        {
            BoundsInt wallBounds = wallTilemap.cellBounds;
            int minX = Mathf.Max(cellMinX, wallBounds.xMin);
            int maxX = Mathf.Min(cellMaxX, wallBounds.xMax - 1);
            int minY = Mathf.Max(cellMinY, wallBounds.yMin);
            int maxY = Mathf.Min(cellMaxY, wallBounds.yMax - 1);

            postBlurWalls.Clear();
            visitedWalls.Clear();
            pendingWalls.Clear();
            for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!wallTilemap.HasTile(cell))
                    continue;

                if (!TouchesWallSeed(x, y))
                    continue;

                Vector2Int wallCell = new Vector2Int(x, y);
                if (visitedWalls.Add(wallCell))
                    pendingWalls.Enqueue(wallCell);
            }

            while (pendingWalls.Count > 0)
            {
                Vector2Int wallCell = pendingWalls.Dequeue();
                if (BordersHiddenFloor(wallCell))
                    postBlurWalls.Add(wallCell);
                else
                    ClearMaskRect(wallCell.x, wallCell.y, wallCell.x + 1, wallCell.y + 1, ppu);

                foreach (Vector2Int offset in WallNeighborOffsets)
                {
                    Vector2Int neighbor = wallCell + offset;
                    if (!wallTilemap.HasTile(new Vector3Int(neighbor.x, neighbor.y, 0)))
                        continue;
                    if (visitedWalls.Add(neighbor))
                        pendingWalls.Enqueue(neighbor);
                }
            }
        }

        // 5. Soften the hard visibility edge into smooth fog.
        BlurMask(width, height);

        // 5b. Occluding walls: clear their tile body after the blur. Sides
        //     facing visible floor stay flush so the wall meets the lit floor
        //     cleanly; sides facing hidden floor (or void) are inset by one
        //     texel so the soft edge never bleeds behind the wall.
        foreach (Vector2Int wallCell in postBlurWalls)
            ClearWallMaskCell(wallCell, ppu);

        // 6. Structures show whole: cut their full sprite bounds out after the
        //    blur so they are never sliced in half by the fog edge.
        foreach (Bounds bounds in visibleRevealBounds)
        {
            ClearMaskRect(bounds.min.x - 0.02f, bounds.min.y - 0.02f,
                          bounds.max.x + 0.02f, bounds.max.y + 0.02f, ppu);
        }

        // 7. Upload the soft mask to the overlay sprite.
        Color32 baseColor = fogColor;
        int alphaScale = baseColor.a;
        for (int i = 0; i < maskA.Length; i++)
        {
            Color32 pixel = baseColor;
            pixel.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(maskA[i]) * alphaScale);
            pixels[i] = pixel;
        }

        fogTexture.SetPixels32(pixels);
        fogTexture.Apply(false, false);

        float spanWidth = width / ppu;
        float spanHeight = height / ppu;
        fogRenderer.transform.position = new Vector3(
            maskWorldMinX + spanWidth * 0.5f,
            maskWorldMinY + spanHeight * 0.5f,
            transform.position.z
        );
    }

    private Vector2 ResolveVisionOrigin()
    {
        Vector2 desired = (Vector2)target.position + VisionOriginOffset;
        if (Physics2D.OverlapPoint(desired, blockerMask) == null)
            return desired;

        // Safety net: if physics ever leaves Marco's feet inside a blocker,
        // fall back to the root position rather than casting rays from inside
        // the collider (which would report zero clearance in every direction).
        Vector2 fallback = target.position;
        if (Physics2D.OverlapPoint(fallback, blockerMask) == null)
            return fallback;

        return desired;
    }

    private void CastClearanceRays(float maxRange)
    {
        for (int i = 0; i < RayCount; i++)
        {
            float angle = (i + 0.5f) / RayCount * TwoPi;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            RaycastHit2D hit = Physics2D.Linecast(
                visionOrigin,
                visionOrigin + direction * maxRange,
                blockerMask
            );
            rayClearance[i] = hit.collider == null ? float.PositiveInfinity : hit.distance;
        }
    }

    // True when the point is within line of sight from the fan origin
    // (closer than the first blocker along its direction).
    private bool IsPointClear(float worldX, float worldY)
    {
        float dx = worldX - visionOrigin.x;
        float dy = worldY - visionOrigin.y;
        float distanceSq = dx * dx + dy * dy;
        if (distanceSq < 0.0001f)
            return true;

        float angle = Mathf.Atan2(dy, dx);
        if (angle < 0f)
            angle += TwoPi;

        int index = Mathf.Clamp((int)(angle * RayCount / TwoPi), 0, RayCount - 1);
        return Mathf.Sqrt(distanceSq) <= rayClearance[index];
    }

    private void EnsureMask(int width, int height)
    {
        if (fogTexture != null && maskWidth == width && maskHeight == height)
            return;

        if (fogRenderer == null)
        {
            GameObject overlay = new GameObject("FogOverlay");
            overlay.transform.SetParent(transform, false);
            fogRenderer = overlay.AddComponent<SpriteRenderer>();
            fogRenderer.sortingOrder = sortingOrder;
        }

        if (fogSprite != null)
            Destroy(fogSprite);
        if (fogTexture != null)
            Destroy(fogTexture);

        maskWidth = width;
        maskHeight = height;

        fogTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        fogTexture.name = "RuntimeFogMask";
        fogTexture.filterMode = FilterMode.Bilinear;
        fogTexture.wrapMode = TextureWrapMode.Clamp;

        fogSprite = Sprite.Create(
            fogTexture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            texelsPerUnit,
            0,
            SpriteMeshType.FullRect
        );
        fogSprite.name = "RuntimeFogSprite";

        fogRenderer.sprite = fogSprite;
        fogRenderer.color = Color.white;

        pixels = new Color32[width * height];
        maskA = new float[width * height];
        maskB = new float[width * height];
    }

    private void BlurMask(int width, int height)
    {
        // Separable 5-tap blur (horizontal then vertical).
        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                float a = maskA[row + Mathf.Max(x - 2, 0)];
                float b = maskA[row + Mathf.Max(x - 1, 0)];
                float c = maskA[row + x];
                float d = maskA[row + Mathf.Min(x + 1, width - 1)];
                float e = maskA[row + Mathf.Min(x + 2, width - 1)];
                maskB[row + x] = (a + 4f * b + 6f * c + 4f * d + e) * 0.0625f;
            }
        }

        for (int y = 0; y < height; y++)
        {
            int row0 = Mathf.Max(y - 2, 0) * width;
            int row1 = Mathf.Max(y - 1, 0) * width;
            int row2 = y * width;
            int row3 = Mathf.Min(y + 1, height - 1) * width;
            int row4 = Mathf.Min(y + 2, height - 1) * width;

            for (int x = 0; x < width; x++)
            {
                maskA[row2 + x] =
                    (maskB[row0 + x] + 4f * maskB[row1 + x] + 6f * maskB[row2 + x]
                     + 4f * maskB[row3 + x] + maskB[row4 + x]) * 0.0625f;
            }
        }
    }

    private bool BordersHiddenFloor(Vector2Int wallCell)
    {
        if (floorTilemap == null)
            return false;

        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            if (dx == 0 && dy == 0) continue;

            Vector2Int neighbor = new Vector2Int(wallCell.x + dx, wallCell.y + dy);
            if (!floorTilemap.HasTile(new Vector3Int(neighbor.x, neighbor.y, 0)))
                continue;

            if (!visibleFloor.Contains(neighbor))
                return true;
        }

        return false;
    }

    // Clears a 1x1 occluding wall tile after the blur without letting its
    // cleared texels bleed into hidden floor cells. Because the overlay is
    // sampled with bilinear filtering, a cleared texel influences pixels up
    // to one mask texel away on every side. A texel is therefore skipped when
    // that support square touches any hidden floor cell in the wall's
    // 8-neighbourhood. Sides facing visible floor (or other walls) stay flush.
    private void ClearWallMaskCell(Vector2Int cell, float ppu)
    {
        int x = cell.x;
        int y = cell.y;
        float texel = 1f / ppu;

        int hiddenCount = 0;
        if (floorTilemap != null)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                Vector2Int neighbor = new Vector2Int(x + dx, y + dy);
                if (!floorTilemap.HasTile(new Vector3Int(neighbor.x, neighbor.y, 0)))
                    continue;

                if (visibleFloor.Contains(neighbor))
                    continue;

                hiddenFloorRects[hiddenCount++] =
                    new Rect(neighbor.x, neighbor.y, 1f, 1f);
            }
        }

        float worldMaxX = maskWorldMinX + maskWidth / ppu;
        float worldMaxY = maskWorldMinY + maskHeight / ppu;
        if (x + 1f <= maskWorldMinX || x >= worldMaxX
            || y + 1f <= maskWorldMinY || y >= worldMaxY)
            return;

        int minX = Mathf.Clamp(
            Mathf.CeilToInt((x - maskWorldMinX) * ppu - 0.5f), 0, maskWidth - 1);
        int maxX = Mathf.Clamp(
            Mathf.CeilToInt((x + 1f - maskWorldMinX) * ppu - 0.5f) - 1, 0, maskWidth - 1);
        int minY = Mathf.Clamp(
            Mathf.CeilToInt((y - maskWorldMinY) * ppu - 0.5f), 0, maskHeight - 1);
        int maxY = Mathf.Clamp(
            Mathf.CeilToInt((y + 1f - maskWorldMinY) * ppu - 0.5f) - 1, 0, maskHeight - 1);

        if (maxX < minX || maxY < minY)
            return;

        for (int ty = minY; ty <= maxY; ty++)
        {
            float centerY = maskWorldMinY + (ty + 0.5f) / ppu;
            int row = ty * maskWidth;
            for (int tx = minX; tx <= maxX; tx++)
            {
                float centerX = maskWorldMinX + (tx + 0.5f) / ppu;

                bool touchesHiddenFloor = false;
                for (int i = 0; i < hiddenCount; i++)
                {
                    Rect hidden = hiddenFloorRects[i];
                    if (centerX + texel > hidden.xMin && centerX - texel < hidden.xMax
                        && centerY + texel > hidden.yMin && centerY - texel < hidden.yMax)
                    {
                        touchesHiddenFloor = true;
                        break;
                    }
                }

                if (!touchesHiddenFloor)
                    maskA[row + tx] = 0f;
            }
        }
    }

    private void ClearMaskRect(float xMin, float yMin, float xMax, float yMax, float ppu)
    {
        float worldMaxX = maskWorldMinX + maskWidth / ppu;
        float worldMaxY = maskWorldMinY + maskHeight / ppu;

        if (xMax <= maskWorldMinX || xMin >= worldMaxX || yMax <= maskWorldMinY || yMin >= worldMaxY)
            return;

        int minX = Mathf.Clamp(Mathf.FloorToInt((xMin - maskWorldMinX) * ppu), 0, maskWidth - 1);
        int maxX = Mathf.Clamp(Mathf.CeilToInt((xMax - maskWorldMinX) * ppu) - 1, 0, maskWidth - 1);
        int minY = Mathf.Clamp(Mathf.FloorToInt((yMin - maskWorldMinY) * ppu), 0, maskHeight - 1);
        int maxY = Mathf.Clamp(Mathf.CeilToInt((yMax - maskWorldMinY) * ppu) - 1, 0, maskHeight - 1);

        for (int y = minY; y <= maxY; y++)
        {
            int row = y * maskWidth;
            for (int x = minX; x <= maxX; x++)
                maskA[row + x] = 0f;
        }
    }

    private bool IsRevealVisible(FogReveal reveal, Bounds bounds)
    {
        foreach (float ty in SampleFractions)
        {
            float sampleY = Mathf.Lerp(bounds.min.y, bounds.max.y, ty);
            foreach (float tx in SampleFractions)
            {
                float sampleX = Mathf.Lerp(bounds.min.x, bounds.max.x, tx);
                RaycastHit2D hit = Physics2D.Linecast(
                    visionOrigin,
                    new Vector2(sampleX, sampleY),
                    blockerMask
                );

                if (hit.collider == null || reveal.Owns(hit.collider))
                    return true;
            }
        }

        return false;
    }

    private bool TouchesWallSeed(int x, int y)
    {
        // Orthogonal neighbours only: diagonal-only wall cells made corner
        // stubs stick out past the lit floor into the fog.
        return wallSeeds.Contains(new Vector2Int(x + 1, y))
            || wallSeeds.Contains(new Vector2Int(x - 1, y))
            || wallSeeds.Contains(new Vector2Int(x, y + 1))
            || wallSeeds.Contains(new Vector2Int(x, y - 1));
    }
}
