using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float invulnerableTime = 1f;

    public int Health { get; private set; }
    public event Action Respawned;

    private Vector3 startPosition;
    private float safeUntil;

    private void Awake()
    {
        Health = maxHealth;
        startPosition = transform.position;
    }

    public void TakeDamage(int amount)
    {
        if (Time.time < safeUntil) return;
        safeUntil = Time.time + invulnerableTime;
        Health -= amount;
        if (Health > 0) return;

        Health = maxHealth;
        transform.position = startPosition;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = startPosition;
            body.linearVelocity = Vector2.zero;
        }
        Respawned?.Invoke();
    }

    private void OnGUI()
    {
        float scale = Mathf.Max(1f, Screen.height / 540f);
        Rect back = new Rect(10 * scale, 10 * scale, 160 * scale, 18 * scale);
        float fill = Mathf.Clamp01((float)Health / maxHealth);
        Color previous = GUI.color;

        GUI.color = Color.black;
        GUI.DrawTexture(back, Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, fill);
        GUI.DrawTexture(new Rect(back.x + 2, back.y + 2, (back.width - 4) * fill, back.height - 4), Texture2D.whiteTexture);
        GUI.color = previous;

        GUIStyle style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(11 * scale) };
        style.normal.textColor = Color.white;
        GUI.Label(back, "HP " + Health + " / " + maxHealth, style);
    }
}