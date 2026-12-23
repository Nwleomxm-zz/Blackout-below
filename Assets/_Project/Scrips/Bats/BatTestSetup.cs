using UnityEngine;
using UnityEngine.InputSystem;

// Pang-test scene lang: gumagawa ng sprite, at para makapag-sneak/walk sa keyboard.
[DefaultExecutionOrder(100)]
public class BatTestSetup : MonoBehaviour
{
    [SerializeField] private Color color = Color.gray;
    [SerializeField] private Vector2Int pixels = new Vector2Int(32, 32);
    private Rigidbody2D body;

    public void SetLook(Color newColor, Vector2Int size)
    {
        color = newColor;
        pixels = size;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        SpriteRenderer sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = BatVisuals.Square(pixels.x, pixels.y, color);
        sprite.sharedMaterial = BatVisuals.Unlit;
        sprite.sortingOrder = body != null ? 10 : 1;
    }

    private void FixedUpdate()
    {
        Keyboard keys = Keyboard.current;
        if (body == null || keys == null) return;
        // Full speed = run. Ctrl = sneak (0.4 ng walk), Shift = walk.
        if (keys.leftCtrlKey.isPressed) body.linearVelocity *= 0.4f / 1.7f;
        else if (keys.leftShiftKey.isPressed) body.linearVelocity *= 1f / 1.7f;
    }
}
