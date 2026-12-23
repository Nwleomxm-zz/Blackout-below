using UnityEngine;

// Simpleng kulay na sprite at bilog, walang kailangang art asset.
public static class BatVisuals
{
    private static Material unlit;

    // Unlit para hindi maging itim sa URP 2D kahit walang Light 2D.
    public static Material Unlit => unlit != null ? unlit : unlit = new Material(Shader.Find("Sprites/Default"));

    public static Sprite Square(int width, int height, Color color)
    {
        Texture2D texture = new Texture2D(width, height) { filterMode = FilterMode.Point };
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
    }

    public static LineRenderer Circle(Transform parent, Color color)
    {
        LineRenderer line = new GameObject("DebugCircle").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.sharedMaterial = Unlit;
        line.startColor = line.endColor = color;
        line.widthMultiplier = 0.04f;
        line.loop = true;
        line.positionCount = 48;
        line.sortingOrder = 200;
        return line;
    }

    public static void Draw(LineRenderer line, Vector2 center, float radius, bool visible)
    {
        line.enabled = visible && radius > 0f;
        if (!line.enabled) return;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
    }
}
