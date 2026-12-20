using UnityEngine;
using UnityEngine.Events;

// Repairable machine (cooling system, generator, junction box, control panel,
// radio, reactor). Stage 1 uses a simple press-to-repair placeholder; the
// mini-games from GDD 5.3 can replace Interact() later without touching the
// sound system.
public class Machine : Interactable
{
    [SerializeField] private string machineId = "machine";
    [SerializeField] private string machineName = "Machine";
    [SerializeField] private bool startsRepaired = false;
    [SerializeField] private Color brokenLightColor = new Color(0.95f, 0.25f, 0.20f, 1f);
    [SerializeField] private Color repairedLightColor = new Color(0.30f, 0.95f, 0.50f, 1f);

    [Header("Events")]
    [SerializeField] private UnityEvent onRepaired = new UnityEvent();

    private bool repaired;
    private SpriteRenderer statusLight;

    public string MachineId => machineId;
    public bool IsRepaired => repaired;

    private void Awake()
    {
        repaired = startsRepaired;

        Transform lightTransform = transform.Find("StatusLight");
        if (lightTransform != null)
            statusLight = lightTransform.GetComponent<SpriteRenderer>();

        ApplyLight();
    }

    public void Configure(string id, string displayName)
    {
        machineId = id;
        machineName = displayName;
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        return repaired
            ? $"{machineName} — online"
            : $"Repair {machineName}";
    }

    public override void Interact(PlayerInteractor interactor)
    {
        if (repaired)
        {
            interactor.ShowToast($"{machineName} is already running.");
            return;
        }

        repaired = true;
        ApplyLight();
        onRepaired?.Invoke();
        interactor.ShowToast($"{machineName} repaired. The fans spin up.");
    }

    private void ApplyLight()
    {
        if (statusLight != null)
            statusLight.color = repaired ? repairedLightColor : brokenLightColor;
    }
}
