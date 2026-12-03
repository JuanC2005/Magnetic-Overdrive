using UnityEngine;

[DisallowMultipleComponent]
public class BuildPad : MonoBehaviour
{
    [SerializeField] private GameObject turbinePrefab;
    [SerializeField] private Transform buildPoint;
    [SerializeField] private float interactionRadius = 3f;

    private GameplayInputRouter input;
    private bool playerInside;
    private bool built;

    public bool IsBuilt => built;
    public bool PlayerInside => playerInside;

    private void Update()
    {
        if (!playerInside || built)
        {
            return;
        }

        Transform player = input != null ? input.transform : null;
        if (player == null || Vector3.Distance(player.position, transform.position) > interactionRadius)
        {
            playerInside = false;
            Unsubscribe();
        }
    }

    public void Configure(GameObject prefab)
    {
        turbinePrefab = prefab;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && other.GetComponentInParent<JouleMagneticController>() == null)
        {
            return;
        }

        input = other.GetComponentInParent<GameplayInputRouter>();
        playerInside = input != null;
        if (playerInside)
        {
            input.BuildPerformed += Build;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (input != null && other.transform.IsChildOf(input.transform))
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
            Bounds turbineBounds = turbineRenderers[0].bounds;
            for (int i = 1; i < turbineRenderers.Length; i++)
            {
                turbineBounds.Encapsulate(turbineRenderers[i].bounds);
            }

            turbine.transform.position += Vector3.up * (point.position.y - turbineBounds.min.y);
        }
        built = true;
        GameProgress.Instance?.RegisterTurbineBuilt();
        gameObject.SetActive(false);
        Unsubscribe();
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
