using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;

    [Header("Speed")]
    [SerializeField] private float baseSpeed = 3f;
    [SerializeField] private float sneakMultiplier = 0.4f;
    [SerializeField] private float runMultiplier = 1.7f;

    [Header("Joystick tilt thresholds")]
    [SerializeField] private float deadZone = 0.1f;
    [SerializeField] private float sneakMax = 0.4f;
    [SerializeField] private float walkMax = 0.8f;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        moveAction.action.Enable();
    }

    void OnDisable()
    {
        moveAction.action.Disable();
    }

    void Update()
    {
        moveInput = Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
    }

    void FixedUpdate()
    {
        float tilt = moveInput.magnitude;
        float speed = 0f;

        if (tilt > deadZone)
        {
            if (tilt <= sneakMax) speed = baseSpeed * sneakMultiplier;
            else if (tilt <= walkMax) speed = baseSpeed;
            else speed = baseSpeed * runMultiplier;
        }

        rb.linearVelocity = moveInput.normalized * speed;
    }
}