using UnityEngine;

[DisallowMultipleComponent]
public class JouleCameraFollow : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.35f, 0f);

    [Header("Orbita")]
    [SerializeField] private float distance = 5.5f;
    [SerializeField] private Vector3 shoulderOffset = new Vector3(0.65f, 0.15f, 0f);
    [SerializeField] private float sensitivity = 0.12f;
    [SerializeField] private float minPitch = -60f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField] private float positionSmooth = 18f;
    [SerializeField] private float rotationSmooth = 20f;
    [SerializeField] private float lookUpLift = 0.18f;

    [Header("Colision")]
    [SerializeField] private float collisionRadius = 0.22f;
    [SerializeField] private float collisionPadding = 0.12f;
    [SerializeField] private float minimumDistance = 1.4f;
    [SerializeField] private LayerMask collisionMask = ~0;

    private GameplayInputRouter input;
    private float yaw;
    private float pitch = 12f;
    private bool gameplayActive = true;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public Vector3 Forward
    {
        get
        {
            Vector3 forward = transform.forward;
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }
    }

    public Vector3 PlanarForward
    {
        get
        {
            Vector3 forward = Vector3.ProjectOnPlane(Forward, Vector3.up);
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }
    }

    private void Awake()
    {
        if (target != null)
        {
            input = target.GetComponent<GameplayInputRouter>();
        }

        if (input == null)
        {
            input = FindFirstObjectByType<GameplayInputRouter>();
        }

        yaw = transform.eulerAngles.y;
    }

    private void OnEnable()
    {
        if (input != null)
        {
            input.LookChanged += OnLook;
        }

        SetGameplayActive(true);
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.LookChanged -= OnLook;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 pivot = target.position + pivotOffset;
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredOffset = orbit * (shoulderOffset + Vector3.back * distance);
        Vector3 desiredPosition = pivot + ResolveCollision(pivot, desiredOffset);
        float positionBlend = 1f - Mathf.Exp(-positionSmooth * Time.unscaledDeltaTime);
        float rotationBlend = 1f - Mathf.Exp(-rotationSmooth * Time.unscaledDeltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, positionBlend);

        Vector3 lookTarget = pivot + Vector3.up * Mathf.Max(0f, -pitch) * lookUpLift;
        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationBlend);
    }

    public void FaceTargetForward(float blend = 1f)
    {
        if (target == null)
        {
            return;
        }

        Vector3 forward = PlanarForward;
        if (forward.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion desired = Quaternion.LookRotation(forward, Vector3.up);
        target.rotation = Quaternion.Slerp(target.rotation, desired, Mathf.Clamp01(blend));
    }

    public void SetGameplayActive(bool active)
    {
        gameplayActive = active;
        Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !active;
    }

    private void OnLook(Vector2 delta)
    {
        if (!gameplayActive)
        {
            return;
        }

        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
    }

    public void ApplyLookDelta(Vector2 delta)
    {
        OnLook(delta);
    }

    private Vector3 ResolveCollision(Vector3 pivot, Vector3 desiredOffset)
    {
        float desiredDistance = desiredOffset.magnitude;
        if (desiredDistance <= 0.001f)
        {
            return desiredOffset;
        }

        Vector3 direction = desiredOffset / desiredDistance;
        float nearest = desiredDistance;
        Vector3 pushNormal = Vector3.zero;
        RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, direction, desiredDistance, collisionMask, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (target != null && hit.collider.transform.IsChildOf(target))
            {
                continue;
            }

            float candidate = Mathf.Max(minimumDistance, hit.distance - collisionPadding);
            if (candidate < nearest)
            {
                nearest = candidate;
                pushNormal = hit.normal;
            }
        }

        Vector3 resolved = direction * nearest;
        if (nearest <= minimumDistance + 0.05f && pushNormal.sqrMagnitude > 0.001f)
        {
            resolved += pushNormal * (collisionRadius + collisionPadding);
        }

        return resolved;
    }
}
