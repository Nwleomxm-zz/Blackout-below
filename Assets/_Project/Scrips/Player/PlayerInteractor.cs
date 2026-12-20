using UnityEngine;
using UnityEngine.InputSystem;

// Finds the nearest Interactable in range, handles the interact button,
// and draws the Stage 1 prompt / note UI with IMGUI.
[RequireComponent(typeof(PlayerInventory))]
public class PlayerInteractor : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float interactRadius = 1.6f;
    [SerializeField] private Vector2 detectionOffset = new Vector2(0f, 0.5f);
    [SerializeField] private LayerMask interactableMask;

    private PlayerInventory inventory;
    private PlayerMovement movement;
    private Rigidbody2D body;
    private InputAction interactAction;

    private Interactable current;
    private string toast;
    private float toastUntil;
    private bool noteOpen;
    private string noteTitle;
    private string noteBody;
    private bool dialogueOpen;
    private DialogueLine[] dialogueLines;
    private int dialogueIndex;
    private bool pausedMovement;

    private GUIStyle promptStyle;
    private GUIStyle toastStyle;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle speakerStyle;
    private GUIStyle hintStyle;
    private Texture2D panelTexture;

    public PlayerInventory Inventory => inventory;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody2D>();

        if (interactableMask.value == 0)
            interactableMask = LayerMask.GetMask("Interactable");

        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");
        interactAction.performed += OnInteractPerformed;
    }

    private void OnEnable()
    {
        interactAction.Enable();
    }

    private void OnDisable()
    {
        interactAction.Disable();
    }

    private void OnDestroy()
    {
        if (interactAction != null)
        {
            interactAction.performed -= OnInteractPerformed;
            interactAction.Dispose();
        }

        if (panelTexture != null)
            Destroy(panelTexture);
    }

    private void Update()
    {
        if (noteOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseNote();
            return;
        }

        if (dialogueOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseDialogue();
            return;
        }

        UpdateCurrent();
    }

    private void UpdateCurrent()
    {
        current = null;

        Vector2 origin = (Vector2)transform.position + detectionOffset;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, interactRadius, interactableMask);

        float bestDistance = float.MaxValue;
        foreach (Collider2D hit in hits)
        {
            Interactable candidate = hit.GetComponentInParent<Interactable>();
            if (candidate == null || !candidate.CanInteract(this))
                continue;

            float distance = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            current = candidate;
        }
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        if (noteOpen)
        {
            CloseNote();
            return;
        }

        if (dialogueOpen)
        {
            AdvanceDialogue();
            return;
        }

        if (current == null || !current.CanInteract(this))
            return;

        Interactable target = current;
        current = null;
        target.Interact(this);
    }

    public void ShowToast(string message, float duration = 2.5f)
    {
        toast = message;
        toastUntil = Time.time + duration;
    }

    public void ShowDialogue(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0)
            return;

        dialogueLines = lines;
        dialogueIndex = 0;
        dialogueOpen = true;
        current = null;
        PauseMovement();
    }

    private void AdvanceDialogue()
    {
        dialogueIndex++;
        if (dialogueLines == null || dialogueIndex >= dialogueLines.Length)
            CloseDialogue();
    }

    private void CloseDialogue()
    {
        dialogueOpen = false;
        dialogueLines = null;
        dialogueIndex = 0;
        ResumeMovement();
    }

    public void OpenNote(string title, string text)
    {
        noteOpen = true;
        noteTitle = title;
        noteBody = text;
        current = null;
        PauseMovement();
    }

    private void CloseNote()
    {
        noteOpen = false;
        ResumeMovement();
    }

    private void PauseMovement()
    {
        if (pausedMovement)
            return;

        if (movement != null)
        {
            pausedMovement = movement.enabled;
            movement.enabled = false;
        }
        else
        {
            pausedMovement = true;
        }

        if (body != null)
            body.linearVelocity = Vector2.zero;
    }

    private void ResumeMovement()
    {
        if (pausedMovement && movement != null)
            movement.enabled = true;

        pausedMovement = false;
    }

    private void EnsureStyles()
    {
        if (promptStyle != null)
            return;

        panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        panelTexture.SetPixel(0, 0, new Color(0.02f, 0.03f, 0.05f, 0.94f));
        panelTexture.Apply();

        promptStyle = new GUIStyle(GUI.skin.label);
        promptStyle.alignment = TextAnchor.MiddleCenter;
        promptStyle.fontStyle = FontStyle.Bold;
        promptStyle.normal.background = panelTexture;
        promptStyle.normal.textColor = new Color(1f, 0.90f, 0.62f, 1f);
        promptStyle.padding = new RectOffset(12, 12, 8, 8);

        toastStyle = new GUIStyle(GUI.skin.label);
        toastStyle.alignment = TextAnchor.MiddleCenter;
        toastStyle.fontStyle = FontStyle.Italic;
        toastStyle.normal.textColor = new Color(0.80f, 0.96f, 0.84f, 1f);

        panelStyle = new GUIStyle();
        panelStyle.normal.background = panelTexture;
        panelStyle.padding = new RectOffset(4, 4, 4, 4);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.alignment = TextAnchor.UpperLeft;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.90f, 0.62f, 1f);

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.alignment = TextAnchor.UpperLeft;
        bodyStyle.wordWrap = true;
        bodyStyle.normal.textColor = new Color(0.88f, 0.91f, 0.95f, 1f);

        speakerStyle = new GUIStyle(GUI.skin.label);
        speakerStyle.alignment = TextAnchor.UpperLeft;
        speakerStyle.fontStyle = FontStyle.Bold;
        speakerStyle.normal.textColor = new Color(0.45f, 0.85f, 0.95f, 1f);

        hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        hintStyle.normal.textColor = new Color(0.62f, 0.70f, 0.80f, 1f);
    }

    private void OnGUI()
    {
        EnsureStyles();

        float scale = Mathf.Clamp(Screen.height / 720f, 0.8f, 2f);

        if (noteOpen)
        {
            DrawNotePanel(scale);
            return;
        }

        if (dialogueOpen)
        {
            DrawDialoguePanel(scale);
            return;
        }

        if (current != null)
        {
            string prompt = current.GetPrompt(this);
            if (!string.IsNullOrEmpty(prompt))
            {
                promptStyle.fontSize = Mathf.RoundToInt(16f * scale);
                float width = 480f * scale;
                float height = 42f * scale;
                Rect rect = new Rect(
                    (Screen.width - width) * 0.5f,
                    Screen.height - 96f * scale,
                    width,
                    height
                );
                GUI.Box(rect, prompt, promptStyle);
            }
        }

        if (Time.time < toastUntil && !string.IsNullOrEmpty(toast))
        {
            toastStyle.fontSize = Mathf.RoundToInt(15f * scale);
            Rect rect = new Rect(
                0f,
                Screen.height - 148f * scale,
                Screen.width,
                30f * scale
            );
            GUI.Label(rect, toast, toastStyle);
        }
    }

    private void DrawNotePanel(float scale)
    {
        float width = Mathf.Min(Screen.width - 80f, 680f * scale);
        float height = Mathf.Min(Screen.height - 80f, 430f * scale);
        Rect panel = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height
        );

        GUI.Box(panel, GUIContent.none, panelStyle);

        float padding = 28f * scale;
        titleStyle.fontSize = Mathf.RoundToInt(22f * scale);
        bodyStyle.fontSize = Mathf.RoundToInt(16f * scale);
        hintStyle.fontSize = Mathf.RoundToInt(14f * scale);

        GUI.Label(
            new Rect(panel.x + padding, panel.y + 20f * scale, panel.width - padding * 2f, 36f * scale),
            noteTitle,
            titleStyle
        );

        GUI.Label(
            new Rect(
                panel.x + padding,
                panel.y + 66f * scale,
                panel.width - padding * 2f,
                panel.height - 126f * scale
            ),
            noteBody,
            bodyStyle
        );

        GUI.Label(
            new Rect(panel.x, panel.yMax - 42f * scale, panel.width, 28f * scale),
            "[E] Close",
            hintStyle
        );
    }

    private void DrawDialoguePanel(float scale)
    {
        if (dialogueLines == null || dialogueLines.Length == 0)
            return;

        int index = Mathf.Clamp(dialogueIndex, 0, dialogueLines.Length - 1);
        DialogueLine line = dialogueLines[index];

        float width = Mathf.Min(Screen.width - 80f, 760f * scale);
        float height = 150f * scale;
        Rect panel = new Rect(
            (Screen.width - width) * 0.5f,
            Screen.height - height - 40f * scale,
            width,
            height
        );

        GUI.Box(panel, GUIContent.none, panelStyle);

        float padding = 24f * scale;
        speakerStyle.fontSize = Mathf.RoundToInt(15f * scale);
        bodyStyle.fontSize = Mathf.RoundToInt(17f * scale);
        hintStyle.fontSize = Mathf.RoundToInt(13f * scale);

        GUI.Label(
            new Rect(panel.x + padding, panel.y + 14f * scale, panel.width - padding * 2f, 26f * scale),
            string.IsNullOrEmpty(line.speaker) ? "" : line.speaker.ToUpperInvariant(),
            speakerStyle
        );

        GUI.Label(
            new Rect(panel.x + padding, panel.y + 44f * scale, panel.width - padding * 2f, 66f * scale),
            line.text,
            bodyStyle
        );

        string hint = index >= dialogueLines.Length - 1 ? "[E] Close" : "[E] Continue";
        GUI.Label(
            new Rect(panel.x, panel.yMax - 32f * scale, panel.width, 24f * scale),
            hint,
            hintStyle
        );
    }
}
