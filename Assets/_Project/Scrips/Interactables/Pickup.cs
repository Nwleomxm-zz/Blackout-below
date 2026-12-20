using UnityEngine;

// Item the player can collect (crowbar, batteries, bandage, etc.).
public class Pickup : Interactable
{
    [SerializeField] private string itemId = "crowbar";
    [SerializeField] private string itemDisplayName = "Crowbar";
    [SerializeField] private string pickupPrompt = "Pick up";
    [SerializeField] private float bobHeight = 0.06f;
    [SerializeField] private float bobSpeed = 2.2f;

    private Transform visual;
    private Vector3 visualBasePosition;
    private float bobPhase;

    private void Awake()
    {
        visual = transform.Find("Visual");
        if (visual != null)
            visualBasePosition = visual.localPosition;

        // Offset the bob per pickup so multiple items don't move in sync.
        bobPhase = (transform.position.x + transform.position.y) * 0.7f;
    }

    private void Update()
    {
        if (visual == null)
            return;

        float bob = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobHeight;
        visual.localPosition = visualBasePosition + new Vector3(0f, bob, 0f);
    }

    public void Configure(string id, string displayName, string prompt = "Pick up")
    {
        itemId = id;
        itemDisplayName = displayName;
        pickupPrompt = prompt;
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        return $"{pickupPrompt} {itemDisplayName}";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        interactor.Inventory.AddItem(itemId);
        interactor.ShowToast($"Picked up: {itemDisplayName}");
        Destroy(gameObject);
    }
}
