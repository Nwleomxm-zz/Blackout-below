using System;
using UnityEngine;

// Ilagay kay Marco. Binabasa lang ang bilis niya, hindi ginagalaw ang PlayerMovement.
[RequireComponent(typeof(Rigidbody2D))]
public class NoiseEmitter : MonoBehaviour
{
    [Header("Layo ng ingay (tiles)")]
    public float sneakNoise = 1f;
    public float walkNoise = 3f;
    public float runNoise = 6f;

    [Header("Bilis na hangganan")]
    [SerializeField] private float sneakMaxSpeed = 2f;
    [SerializeField] private float walkMaxSpeed = 4f;
    [SerializeField] private float interval = 0.25f;

    public static event Action<Vector2, float> NoiseMade;
    public float CurrentRadius { get; private set; }

    private Rigidbody2D body;
    private float nextEmit;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    private void Update()
    {
        float speed = body.linearVelocity.magnitude;
        if (speed < 0.1f) CurrentRadius = 0f;
        else if (speed <= sneakMaxSpeed) CurrentRadius = sneakNoise;
        else if (speed <= walkMaxSpeed) CurrentRadius = walkNoise;
        else CurrentRadius = runNoise;

        if (CurrentRadius > 0f && Time.time >= nextEmit)
        {
            nextEmit = Time.time + interval;
            NoiseMade?.Invoke(transform.position, CurrentRadius);
        }
    }
}
