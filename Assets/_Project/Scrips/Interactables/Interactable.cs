using UnityEngine;

// Base class for everything the player can interact with: doors, machines,
// pickups, notes, hiding spots, checkpoints.
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] private string displayName = "Object";

    public string DisplayName => displayName;

    public void SetDisplayName(string value)
    {
        if (!string.IsNullOrEmpty(value))
            displayName = value;
    }

    public virtual bool CanInteract(PlayerInteractor interactor)
    {
        return enabled && gameObject.activeInHierarchy;
    }

    public abstract string GetPrompt(PlayerInteractor interactor);

    public abstract void Interact(PlayerInteractor interactor);
}
