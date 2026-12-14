using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    // Marco's root is at his feet, so +1 Y puts his 32x64 body in the screen center.
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);
    [SerializeField] private float smoothTime = 0f;
    [SerializeField] private bool snapOnStart = true;

    private Vector3 velocity;

    private Vector3 DesiredPosition
    {
        get
        {
            if (target == null) return transform.position;
            return new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        }
    }

    private void Start()
    {
        if (snapOnStart && target != null)
            transform.position = DesiredPosition;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (smoothTime <= 0.0001f)
        {
            transform.position = DesiredPosition;
            return;
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            DesiredPosition,
            ref velocity,
            smoothTime
        );
    }

    public void SetTarget(Transform newTarget, bool snap = true)
    {
        target = newTarget;
        if (snap && target != null)
            transform.position = DesiredPosition;
    }
}
