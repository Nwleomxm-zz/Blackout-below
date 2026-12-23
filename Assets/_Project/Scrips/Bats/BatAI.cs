using System.Collections.Generic;
using UnityEngine;

public class BatAI : MonoBehaviour
{
    public enum Kind { Swarm, Carrier }
    public enum State { Patrol, Investigate, Search, Chase, Return }

    [SerializeField] private Kind kind = Kind.Swarm;

    [Header("Pandinig at echolocation (tiles)")]
    [SerializeField] private float hearingRadius = 6f;
    [SerializeField] private float echoRadius = 2f;
    [SerializeField] private float echoInterval = 5f;
    [SerializeField] private float loseRadius = 5f;

    [Header("Galaw")]
    [SerializeField] private float patrolRadius = 2f;
    [SerializeField] private float patrolSpeed = 1f;
    [SerializeField] private float investigateSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float searchTime = 4f;

    [Header("Atake")]
    [SerializeField] private int damage = 5;
    [SerializeField] private float attackRange = 0.45f;
    [Tooltip("Carrier lang: layo ng tawag sa ibang bats")]
    [SerializeField] private float alarmRadius = 6f;

    public static bool ShowDebug = true;
    private static readonly List<BatAI> all = new List<BatAI>();

    public State Current { get; private set; }

    private Transform player;
    private PlayerHealth health;
    private PlayerMovement movement;
    private Vector2 home, destination, lastHeard;
    private float timer, nextEcho, echoFlashUntil;
    private int wallMask;
    private LineRenderer hearingCircle, echoCircle;

    public void Configure(Kind newKind)
    {
        kind = newKind;
        if (kind == Kind.Carrier)
        {
            patrolSpeed = 0.6f;
            investigateSpeed = 1.3f;
            chaseSpeed = 2.2f;
            damage = 20;
        }
    }

    private void OnEnable()
    {
        all.Add(this);
        NoiseEmitter.NoiseMade += Hear;
    }

    private void OnDisable()
    {
        all.Remove(this);
        NoiseEmitter.NoiseMade -= Hear;
        if (health != null) health.Respawned -= ResetBat;
    }

    private void Start()
    {
        health = FindAnyObjectByType<PlayerHealth>();
        if (health == null)
        {
            Debug.LogError("BatAI: walang PlayerHealth sa scene. Ilagay kay Marco.");
            enabled = false;
            return;
        }
        player = health.transform;
        movement = health.GetComponent<PlayerMovement>();
        health.Respawned += ResetBat;
        wallMask = LayerMask.GetMask("Obstacle");

        SpriteRenderer sprite = gameObject.AddComponent<SpriteRenderer>();
        Color color = kind == Kind.Swarm ? new Color(0.6f, 0.2f, 0.8f) : new Color(0.9f, 0.4f, 0.1f);
        sprite.sprite = BatVisuals.Square(16, 16, color);
        // Mas mababa sa fog (8) para nakatago ang bat na hindi nakikita ni Marco.
        sprite.sharedMaterial = BatVisuals.Unlit;
        sprite.sortingOrder = 7;

        hearingCircle = BatVisuals.Circle(transform, Color.yellow);
        echoCircle = BatVisuals.Circle(transform, Color.cyan);
        home = transform.position;
        ResetBat();
    }

    private void ResetBat()
    {
        transform.position = home;
        destination = home;
        Current = State.Patrol;
        timer = 0f;
        nextEcho = Time.time + Random.Range(1f, echoInterval);
    }

    private void Hear(Vector2 source, float loudness)
    {
        if (player == null || Current == State.Chase) return;
        float distance = Vector2.Distance(transform.position, source);
        // Dapat nasa loob muna ng range ng bat si Marco.
        if (distance > hearingRadius) return;
        // Sa loob ng range, dapat umabot din sa bat ang lakas ng ingay.
        if (distance > loudness) return;
        lastHeard = source;
        Current = State.Investigate;
    }

    private void Update()
    {
        // Naka-pause habang nagbabasa o may dialogue si Marco.
        if (movement != null && !movement.enabled) return;

        Vector2 position = transform.position;
        Vector2 target = player.position;
        float distance = Vector2.Distance(position, target);

        if (Time.time >= nextEcho)
        {
            nextEcho = Time.time + echoInterval;
            echoFlashUntil = Time.time + 0.4f;
            if (distance <= echoRadius && CanSee(target)) StartChase();
        }

        switch (Current)
        {
            case State.Patrol:
                timer -= Time.deltaTime;
                if (!MoveTo(destination, patrolSpeed) || timer <= 0f)
                {
                    destination = home + Random.insideUnitCircle * patrolRadius;
                    timer = 3f;
                }
                break;

            case State.Investigate:
                if (!MoveTo(lastHeard, investigateSpeed))
                {
                    Current = State.Search;
                    timer = searchTime;
                    destination = position;
                }
                break;

            case State.Search:
                timer -= Time.deltaTime;
                if (!MoveTo(destination, patrolSpeed))
                    destination = lastHeard + Random.insideUnitCircle * 1.5f;
                if (timer <= 0f) Current = State.Return;
                break;

            case State.Chase:
                if (distance > loseRadius || !CanSee(target))
                {
                    Current = State.Investigate;
                    break;
                }
                lastHeard = target;
                MoveTo(target, chaseSpeed);
                break;

            case State.Return:
                if (!MoveTo(home, patrolSpeed)) Current = State.Patrol;
                break;
        }

        if (Vector2.Distance(transform.position, player.position) <= attackRange)
            health.TakeDamage(damage);
    }

    private void StartChase()
    {
        if (Current == State.Chase) return;
        Current = State.Chase;
        lastHeard = player.position;
        if (kind != Kind.Carrier) return;

        foreach (BatAI other in all)
        {
            if (other == this || other.Current == State.Chase) continue;
            if (Vector2.Distance(transform.position, other.transform.position) > alarmRadius) continue;
            other.lastHeard = player.position;
            other.Current = State.Investigate;
        }
    }

    private bool CanSee(Vector2 point) => !Physics2D.Linecast(transform.position, point, wallMask);

    // false = nakarating na o naharang ng pader.
    private bool MoveTo(Vector2 point, float speed)
    {
        Vector2 position = transform.position;
        Vector2 delta = point - position;
        if (delta.magnitude < 0.1f) return false;

        float step = Mathf.Min(speed * Time.deltaTime, delta.magnitude);
        if (Physics2D.CircleCast(position, 0.2f, delta.normalized, step, wallMask)) return false;

        transform.position = position + delta.normalized * step;
        return true;
    }

    private void LateUpdate()
    {
        if (hearingCircle == null) return;
        BatVisuals.Draw(hearingCircle, transform.position, hearingRadius, ShowDebug);
        // Makapal ang cyan kapag nagsa-scan.
        echoCircle.widthMultiplier = Time.time < echoFlashUntil ? 0.15f : 0.04f;
        BatVisuals.Draw(echoCircle, transform.position, echoRadius, ShowDebug);
    }

    private void OnGUI()
    {
        if (!ShowDebug || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position);
        GUI.Label(new Rect(screen.x - 30, Screen.height - screen.y - 35, 100, 20), Current.ToString());
    }
}
