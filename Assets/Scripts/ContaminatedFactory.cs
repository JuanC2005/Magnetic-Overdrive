using UnityEngine;

[DisallowMultipleComponent]
public class ContaminatedFactory : MagneticTarget
{
    [Header("Fabrica")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private GameObject buildPadPrefab;
    [SerializeField] private GameObject turbinePrefab;
    [SerializeField] private Transform buildPadPoint;
    [SerializeField] private ParticleSystem[] smokeSystems;
    [SerializeField] private float overdriveDamage = 100f;

    private float health;
    private bool destroyed;

    public float Health => health;
    public float HealthNormalized => maxHealth <= 0f ? 0f : health / maxHealth;
    public bool IsDestroyed => destroyed;

    public void Configure(GameObject padPrefab, GameObject cleanTurbinePrefab, Transform padPoint, ParticleSystem[] smoke)
    {
        buildPadPrefab = padPrefab;
        turbinePrefab = cleanTurbinePrefab;
        buildPadPoint = padPoint;
        smokeSystems = smoke;
    }

    private void Awake()
    {
        SetKind(MagneticTargetKind.FactoryCore);
        health = maxHealth;
    }

    public override bool CanBeMagnetized => !destroyed && isActiveAndEnabled;

    public override void OnOverdrive(JouleMagneticController source)
    {
        ReceiveMagneticDamage(overdriveDamage, source);
    }

    public override void ReceiveMagneticDamage(float amount, JouleMagneticController source)
    {
        if (destroyed)
        {
            return;
        }

        health = Mathf.Max(0f, health - amount);
        if (health <= 0f)
        {
            DestroyFactory();
        }
    }

    private void DestroyFactory()
    {
        destroyed = true;
        SetSmoke(false);

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = false;
        }

        foreach (Collider collider in GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }

        SpawnCollapseEffect();
        SpawnBuildPad();
        GameProgress.Instance?.RegisterFactoryDestroyed();
    }

    private void SpawnBuildPad()
    {
        if (buildPadPrefab == null)
        {
            return;
        }

        Transform point = buildPadPoint != null ? buildPadPoint : transform;
        Vector3 padPosition = point.position;
        if (Physics.Raycast(point.position + Vector3.up * 3f, Vector3.down, out RaycastHit groundHit, 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            padPosition = new Vector3(padPosition.x, groundHit.point.y + 0.05f, padPosition.z);
        }

        GameObject padObject = Instantiate(buildPadPrefab, padPosition, Quaternion.identity);
        padObject.name = name + "_BuildPad";
        BuildPad pad = padObject.GetComponent<BuildPad>();
        pad?.Configure(turbinePrefab);
    }

    private void SetSmoke(bool enabled)
    {
        if (smokeSystems == null)
        {
            return;
        }

        foreach (ParticleSystem smoke in smokeSystems)
        {
            if (smoke == null)
            {
                continue;
            }

            if (enabled)
            {
                smoke.Play();
            }
            else
            {
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void SpawnCollapseEffect()
    {
        GameObject effectObject = new GameObject("FactoryCollapseEffect");
        effectObject.transform.position = transform.position + Vector3.up * 2f;
        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.duration = 1.2f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.22f);
        main.startColor = new Color(0.02f, 0.9f, 0.7f, 1f);
        main.maxParticles = 96;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 64) });
        particles.Play();
        Destroy(effectObject, 2f);
    }
}
