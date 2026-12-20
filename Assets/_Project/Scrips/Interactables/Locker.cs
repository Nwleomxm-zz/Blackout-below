using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Locker Room cabinet. Interact once to open the door; if this locker hides an
// item (the Stage 1 crowbar) the open cabinet reveals it and a second interact
// takes it into the player's inventory.
public class Locker : Interactable
{
    [Header("Contents")]
    [SerializeField] private bool containsItem;
    [SerializeField] private string itemId = "crowbar";
    [SerializeField] private string itemDisplayName = "Crowbar";
    [SerializeField] private string openPrompt = "Open locker";
    [SerializeField] private string takePrompt = "Take";

    [Header("Motion")]
    [SerializeField] private Vector2 doorOpenOffset = new Vector2(-0.55f, 0f);
    [SerializeField] private float openDuration = 0.25f;

    [Header("Events")]
    [SerializeField] private UnityEvent onOpened = new UnityEvent();
    [SerializeField] private UnityEvent onItemTaken = new UnityEvent();

    private bool opened;
    private bool itemTaken;
    private Transform doorVisual;
    private SpriteRenderer doorRenderer;
    private Transform itemVisual;
    private Vector3 doorClosedLocalPosition;
    private Coroutine motion;

    public bool IsOpened => opened;
    public bool HasItem => containsItem && !itemTaken;

    private void Awake()
    {
        doorVisual = transform.Find("Door");
        if (doorVisual != null)
        {
            doorRenderer = doorVisual.GetComponent<SpriteRenderer>();
            doorClosedLocalPosition = doorVisual.localPosition;
        }

        itemVisual = transform.Find("Item");
        if (itemVisual != null && !containsItem)
            itemVisual.gameObject.SetActive(false);
    }

    public void Configure(bool hasItem, string id, string displayName)
    {
        containsItem = hasItem;
        if (!string.IsNullOrEmpty(id))
            itemId = id;
        if (!string.IsNullOrEmpty(displayName))
            itemDisplayName = displayName;
    }

    public override bool CanInteract(PlayerInteractor interactor)
    {
        if (opened && !HasItem)
            return false;

        return base.CanInteract(interactor);
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        if (!opened)
            return openPrompt;

        if (HasItem)
            return $"{takePrompt} {itemDisplayName}";

        return "";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (!opened)
        {
            opened = true;
            StartMotion();
            onOpened?.Invoke();
            if (!containsItem)
                interactor.ShowToast("Empty locker.");
            return;
        }

        if (!HasItem)
            return;

        itemTaken = true;
        if (itemVisual != null)
            itemVisual.gameObject.SetActive(false);

        interactor.Inventory.AddItem(itemId);
        interactor.ShowToast($"Picked up: {itemDisplayName}");
        onItemTaken?.Invoke();
    }

    private void StartMotion()
    {
        if (doorVisual == null)
            return;

        if (motion != null)
            StopCoroutine(motion);

        motion = StartCoroutine(OpenDoor());
    }

    private IEnumerator OpenDoor()
    {
        Vector3 from = doorClosedLocalPosition;
        Vector3 to = doorClosedLocalPosition + (Vector3)doorOpenOffset;
        float fromAlpha = doorRenderer != null ? doorRenderer.color.a : 1f;
        float duration = Mathf.Max(0.01f, openDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            doorVisual.localPosition = Vector3.LerpUnclamped(from, to, t);

            if (doorRenderer != null)
            {
                Color color = doorRenderer.color;
                color.a = Mathf.LerpUnclamped(fromAlpha, 0f, t);
                doorRenderer.color = color;
            }

            yield return null;
        }

        doorVisual.localPosition = to;
        if (doorRenderer != null)
        {
            Color color = doorRenderer.color;
            color.a = 0f;
            doorRenderer.color = color;
            doorRenderer.enabled = false;
        }

        motion = null;
    }
}
