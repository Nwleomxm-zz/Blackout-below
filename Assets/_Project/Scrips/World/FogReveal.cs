using UnityEngine;

// Marks a structure (door, machine, locker, desk, note) that should be drawn
// whole as soon as the player logically has line of sight to any part of it.
// FogOfWar reads the combined bounds of this object's SpriteRenderers.
public class FogReveal : MonoBehaviour
{
    private SpriteRenderer[] renderers;

    private void Awake()
    {
        CacheRenderers();
    }

    public void EnsureRenderers()
    {
        if (renderers == null || renderers.Length == 0)
            CacheRenderers();
    }

    private void CacheRenderers()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public bool TryGetWorldBounds(out Bounds bounds)
    {
        EnsureRenderers();
        bounds = new Bounds(transform.position, Vector3.zero);
        if (renderers == null || renderers.Length == 0)
            return false;

        bool hasAny = false;
        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer == null || renderer.sprite == null)
                continue;

            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                continue;

            if (!hasAny)
            {
                bounds = renderer.bounds;
                hasAny = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasAny;
    }

    // True when a physics hit belongs to this structure's own blocker (for
    // example looking directly at the machine or door collider).
    public bool Owns(Collider2D hitCollider)
    {
        return hitCollider != null && hitCollider.transform.IsChildOf(transform);
    }
}
