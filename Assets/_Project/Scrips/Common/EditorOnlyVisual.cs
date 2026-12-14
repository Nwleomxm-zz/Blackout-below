using UnityEngine;

// Keeps map labels and other editor-only helpers visible in the Scene view,
// but hides them as soon as the game starts.
public class EditorOnlyVisual : MonoBehaviour
{
    private void Awake()
    {
        foreach (Renderer childRenderer in GetComponentsInChildren<Renderer>(true))
            childRenderer.enabled = false;
    }
}
