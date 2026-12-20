using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Lockable / toggleable door. L1 is locked until the player has a crowbar,
// then permanently forced open. The Locker Room passage door uses the same
// component unlocked so it can be opened and closed from the start.
public class Door : Interactable
{
    [Header("Lock")]
    [SerializeField] private bool startsLocked = true;
    [SerializeField] private string requiredItemId = "";
    [SerializeField] private string requiredItemLabel = "Crowbar";
    [SerializeField] private bool permanentOpen;
    [SerializeField] private string lockedPrompt = "Locked";
    [SerializeField] private string lockedToast = "It's locked.";
    [SerializeField] private string openPrompt = "Open door";
    [SerializeField] private string closePrompt = "Close door";

    [Header("Dialogue")]
    [SerializeField] private DialogueLine[] lockedDialogue = new DialogueLine[0];

    [Header("Motion")]
    [SerializeField] private Vector2 openOffset = new Vector2(0f, 3f);
    [SerializeField] private float openDuration = 0.45f;

    [Header("Events")]
    [SerializeField] private UnityEvent onUnlocked = new UnityEvent();
    [SerializeField] private UnityEvent onForcedOpen = new UnityEvent();

    private bool isLocked;
    private bool isOpen;
    private bool lockedDialoguePlayed;
    private Transform visual;
    private Collider2D blocker;
    private SpriteRenderer spriteRenderer;
    private Vector3 closedLocalPosition;
    private Coroutine motion;

    public bool IsLocked => isLocked;
    public bool IsOpen => isOpen;

    private void Awake()
    {
        visual = transform.Find("Visual");
        if (visual == null)
            visual = transform;

        spriteRenderer = visual.GetComponent<SpriteRenderer>();
        Transform blockerTransform = transform.Find("Blocker");
        if (blockerTransform != null)
            blocker = blockerTransform.GetComponent<Collider2D>();

        closedLocalPosition = visual.localPosition;
        isLocked = startsLocked;

        if (blocker != null)
            blocker.enabled = !isOpen;
    }

    public void Configure(
        string itemId,
        string itemLabel,
        bool permanent,
        string lockedPromptText,
        string lockedToastText,
        bool startLocked = true)
    {
        requiredItemId = itemId;
        requiredItemLabel = itemLabel;
        permanentOpen = permanent;
        lockedPrompt = lockedPromptText;
        lockedToast = lockedToastText;
        startsLocked = startLocked;
        isLocked = startLocked;
    }

    public void SetMotion(Vector2 offset, float duration)
    {
        openOffset = offset;
        openDuration = Mathf.Max(0.01f, duration);
    }

    public void SetLockedDialogue(params DialogueLine[] lines)
    {
        lockedDialogue = lines ?? new DialogueLine[0];
    }

    public override bool CanInteract(PlayerInteractor interactor)
    {
        if (isOpen && permanentOpen)
            return false;

        return base.CanInteract(interactor);
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        if (isLocked)
        {
            bool hasItem = !string.IsNullOrEmpty(requiredItemId)
                           && interactor.Inventory.HasItem(requiredItemId);
            return hasItem
                ? $"Force open with {requiredItemLabel}"
                : lockedPrompt;
        }

        if (isOpen)
            return permanentOpen ? "Door is open" : closePrompt;

        return openPrompt;
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (isLocked)
        {
            bool hasItem = !string.IsNullOrEmpty(requiredItemId)
                           && interactor.Inventory.HasItem(requiredItemId);

            if (!hasItem)
            {
                // First attempt without the item plays the radio exchange once.
                if (lockedDialogue != null && lockedDialogue.Length > 0 && !lockedDialoguePlayed)
                {
                    lockedDialoguePlayed = true;
                    interactor.ShowDialogue(lockedDialogue);
                    return;
                }

                interactor.ShowToast(lockedToast);
                return;
            }

            isLocked = false;
            onUnlocked?.Invoke();
            onForcedOpen?.Invoke();
            interactor.ShowToast($"You pry the door open with the {requiredItemLabel.ToLowerInvariant()}.");
            Open();
            return;
        }

        if (isOpen)
        {
            if (permanentOpen)
                return;

            Close();
            return;
        }

        Open();
    }

    private void Open()
    {
        if (isOpen)
            return;

        isOpen = true;
        if (blocker != null)
            blocker.enabled = false;

        StartMotion(true);
    }

    private void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;
        StartMotion(false);
    }

    private void StartMotion(bool opening)
    {
        if (motion != null)
            StopCoroutine(motion);

        motion = StartCoroutine(Animate(opening));
    }

    private IEnumerator Animate(bool opening)
    {
        Vector3 openLocalPosition = closedLocalPosition + (Vector3)openOffset;
        Vector3 from = visual.localPosition;
        Vector3 to = opening ? openLocalPosition : closedLocalPosition;
        float fromAlpha = spriteRenderer != null ? spriteRenderer.color.a : 1f;
        float toAlpha = opening ? 0f : 1f;
        float duration = Mathf.Max(0.01f, openDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            visual.localPosition = Vector3.LerpUnclamped(from, to, t);

            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = Mathf.LerpUnclamped(fromAlpha, toAlpha, t);
                spriteRenderer.color = color;
            }

            yield return null;
        }

        visual.localPosition = to;
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = toAlpha;
            spriteRenderer.color = color;
        }

        if (!opening && blocker != null)
            blocker.enabled = true;

        motion = null;
    }
}
