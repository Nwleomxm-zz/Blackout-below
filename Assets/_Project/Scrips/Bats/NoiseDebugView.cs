using UnityEngine;
using UnityEngine.InputSystem;

// Pulang bilog = ingay ni Marco. F1 = show/hide.
[RequireComponent(typeof(NoiseEmitter))]
public class NoiseDebugView : MonoBehaviour
{
    private NoiseEmitter noise;
    private LineRenderer circle;

    private void Start()
    {
        noise = GetComponent<NoiseEmitter>();
        circle = BatVisuals.Circle(transform, Color.red);
    }

    private void LateUpdate()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            BatAI.ShowDebug = !BatAI.ShowDebug;
        BatVisuals.Draw(circle, transform.position, noise.CurrentRadius, BatAI.ShowDebug);
    }
}
