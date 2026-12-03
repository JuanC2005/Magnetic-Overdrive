using UnityEngine;

[DisallowMultipleComponent]
public class BuildPad : MonoBehaviour
{
    [SerializeField] private GameObject turbinePrefab;
    [SerializeField] private Transform buildPoint;
    [SerializeField] private float interactionRadius = 5f;

    private GameplayInputRouter input;
    private Transform player;
    private bool playerInside;
    private bool built;

    public bool IsBuilt => built;
    public bool PlayerInside => playerInside;

    private void Start()
    {
        GameObject joule = GameObject.Find("Joule");
        if (joule != null)
        {
            player = joule.transform;
        }
    }

    private void Update()
    {
        if (built || player == null)
        {
            return;
        }

        bool near = Vector3.Distance(player.position, transform.position) <= interactionRadius;
        if (near && !playerInside)
        {
            playerInside = true;
            Subscribe();
        }
        else if (!near && playerInside)
        {
            playerInside = false;
            Unsubscribe();
        }
    }

    public void Configure(GameObject prefab)
    {
        turbinePrefab = prefab;
    }

    private void Subscribe()
    {
        if (input != null || player == null)
        {
            return;
        }

        input = player.GetComponent<GameplayInputRouter>();
        if (input != null)
        {
            input.BuildPerformed += Build;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && other.GetComponentInParent<JouleMagneticController>() == null)
        {
            return;
        }

        player = other.transform;
        playerInside = true;
        Subscribe();
    }

    private void OnTriggerExit(Collider other)
    {
        if (player != null && other.transform.IsChildOf(player))
        {
            playerInside = false;
            Unsubscribe();
        }
    }

    private void Build()
    {
        if (built || !playerInside || turbinePrefab == null)
        {
            return;
        }

        Transform point = buildPoint != null ? buildPoint : transform;
        GameObject turbine = Instantiate(turbinePrefab, point.position, point.rotation);
        turbine.name = "WindTowerEngine_Built";

        Renderer[] turbineRenderers = turbine.GetComponentsInChildren<Renderer>(true);
        if (turbineRenderers.Length > 0)
        {
            Bounds visualBounds = turbineRenderers[0].bounds;
            for (int i = 1; i < turbineRenderers.Length; i++)
            {
                visualBounds.Encapsulate(turbineRenderers[i].bounds);
            }

            turbine.transform.position += Vector3.up * (point.position.y - visualBounds.min.y);
        }

        if (player != null)
        {
            MovePlayerOutOfFootprint(turbine);
        }

        built = true;
        GameProgress.Instance?.RegisterTurbineBuilt();
        gameObject.SetActive(false);
        Unsubscribe();
    }

    private void MovePlayerOutOfFootprint(GameObject turbine)
    {
        Bounds footprint = default;
        bool hasFootprint = false;
        foreach (Collider collider in turbine.GetComponentsInChildren<Collider>(true))
        {
            if (collider.isTrigger)
            {
                continue;
            }

            if (!hasFootprint)
            {
                footprint = collider.bounds;
                hasFootprint = true;
            }
            else
            {
                footprint.Encapsulate(collider.bounds);
            }
        }

        if (!hasFootprint)
        {
            return;
        }

        Vector3 center = footprint.center;
        float clearDistance = Mathf.Max(footprint.extents.x, footprint.extents.z) + 2f;
        Vector3 position = player.position;
        Vector3 delta = position - center;
        delta.y = 0f;
        float distance = delta.magnitude;
        Vector3 direction = distance > 0.001f ? delta / distance : Vector3.forward;

        position.x = center.x + direction.x * clearDistance;
        position.z = center.z + direction.z * clearDistance;

        if (Physics.Raycast(position + Vector3.up * 80f, Vector3.down, out RaycastHit ground, 160f, ~0, QueryTriggerInteraction.Ignore))
        {
            position.y = ground.point.y + 0.2f;
        }
        else
        {
            position.y = center.y + 1f;
        }

        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = true;
        }

        player.position = position;
        Physics.SyncTransforms();

        Vector3 capsuleBottom = player.position + Vector3.up * 0.2f;
        Vector3 capsuleTop = player.position + Vector3.up * 1.8f;
        Collider[] overlaps = Physics.OverlapCapsule(capsuleBottom, capsuleTop, 0.3f, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider overlap in overlaps)
        {
            if (overlap.transform.IsChildOf(turbine.transform) && !overlap.isTrigger)
            {
                overlap.isTrigger = true;
            }
        }
    }

    public void BuildForTests()
    {
        if (!playerInside)
        {
            JouleMagneticController player = Object.FindFirstObjectByType<JouleMagneticController>();
            playerInside = player != null && Vector3.Distance(player.transform.position, transform.position) <= interactionRadius;
        }

        Build();
    }

    private void Unsubscribe()
    {
        if (input != null)
        {
            input.BuildPerformed -= Build;
            input = null;
        }
    }
}
