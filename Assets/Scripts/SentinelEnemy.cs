using UnityEngine;

public enum SentinelState
{
    Patrol,
    Alert,
    Chase,
    Attack,
    Hooked,
    Destroyed
}

[RequireComponent(typeof(SphereCollider))]
public class SentinelEnemy : MagneticTarget
{
    private const float ClearanceRadius = 0.55f;

    [Header("Patrulla")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float hoverAmplitude = 0.18f;
    [SerializeField] private float hoverFrequency = 1.5f;

    [Header("Percepcion")]
    [SerializeField] private float detectionRange = 20f;
    [SerializeField] private float combatDistance = 8f;
    [SerializeField] private LayerMask visionMask = ~0;
    [SerializeField] private float alertDuration = 0.35f;

    [Header("Ataque")]
    [SerializeField] private float attackCooldown = 2.5f;
    [SerializeField] private float projectileDamage = 12f;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileOrigin;

    [Header("Vida")]
    [SerializeField] private float maxHealth = 100f;

    private Transform player;
    private JouleHealth playerHealth;
    private JouleMagneticController hookedSource;
    private Vector3 startPosition;
    private Vector3 basePosition;
    private int patrolIndex;
    private float stateTimer;
    private float attackTimer;
    private bool playerDetected;
    private bool destroyed;
    private float health;
    private Renderer[] visorRenderers;

    public SentinelState State { get; private set; } = SentinelState.Patrol;
    public bool PlayerDetected => playerDetected;
    public float Health => health;

    public void ConfigurePatrolPoints(Transform[] points)
    {
        patrolPoints = points;
    }

    private void Awake()
    {
        SetKind(MagneticTargetKind.Sentinel);
        health = maxHealth;
        SphereCollider sphere = GetComponent<SphereCollider>();
        sphere.radius = 0.8f;
        sphere.center = Vector3.zero;
        sphere.isTrigger = false;
        visorRenderers = FindVisorRenderers();
        SetVisorColor(new Color(1f, 0.06f, 0.01f, 1f));
    }

    private void Start()
    {
        startPosition = transform.position;
        basePosition = startPosition;
        GameObject joule = GameObject.Find("Joule");
        if (joule != null)
        {
            player = joule.transform;
            playerHealth = joule.GetComponent<JouleHealth>();
        }
    }

    private void Update()
    {
        if (destroyed)
        {
            return;
        }

        stateTimer += Time.deltaTime;
        attackTimer -= Time.deltaTime;
        playerDetected = CanSeePlayer();

        if (State == SentinelState.Hooked)
        {
            SetVisorColor(new Color(8f, 0.02f, 0.01f, 1f));
            transform.position += Random.insideUnitSphere * 0.02f;
            return;
        }

        if (playerDetected)
        {
            if (State == SentinelState.Patrol)
            {
                ChangeState(SentinelState.Alert);
            }
            else if (State == SentinelState.Alert && stateTimer >= alertDuration)
            {
                ChangeState(SentinelState.Chase);
            }
            else if (State == SentinelState.Chase && Vector3.Distance(transform.position, player.position) <= combatDistance)
            {
                ChangeState(SentinelState.Attack);
            }
            else if (State == SentinelState.Attack && Vector3.Distance(transform.position, player.position) > combatDistance * 1.35f)
            {
                ChangeState(SentinelState.Chase);
            }
        }
        else if (State != SentinelState.Patrol)
        {
            ChangeState(SentinelState.Patrol);
        }

        switch (State)
        {
            case SentinelState.Patrol:
                Patrol();
                SetVisorColor(new Color(1f, 0.06f, 0.01f, 1f));
                break;
            case SentinelState.Alert:
                FaceTarget(player.position);
                SetVisorColor(new Color(8f, 0.5f, 0.01f, 1f));
                break;
            case SentinelState.Chase:
                Chase();
                SetVisorColor(new Color(8f, 0.02f, 0.01f, 1f));
                break;
            case SentinelState.Attack:
                Attack();
                SetVisorColor(new Color(12f, 0.01f, 0.005f, 1f));
                break;
        }

        if (State != SentinelState.Chase && State != SentinelState.Attack)
        {
            Vector3 position = transform.position;
            position.y = basePosition.y + Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
            transform.position = position;
        }
    }

    public override bool CanBeMagnetized => !destroyed && isActiveAndEnabled;

    public override void OnMagneticPull(JouleMagneticController source)
    {
        hookedSource = source;
        ChangeState(SentinelState.Hooked);
    }

    public override void OnMagneticRelease(JouleMagneticController source)
    {
        if (hookedSource == source)
        {
            hookedSource = null;
            ChangeState(SentinelState.Patrol);
        }
    }

    public override void OnOverdrive(JouleMagneticController source)
    {
        if (!destroyed)
        {
            DestroyWithEffect();
        }
    }

    public override void ReceiveMagneticDamage(float amount, JouleMagneticController source)
    {
        if (destroyed || amount <= 0f)
        {
            return;
        }

        health -= amount;
        if (health <= 0f)
        {
            DestroyWithEffect();
        }
    }

    private void ChangeState(SentinelState next)
    {
        State = next;
        stateTimer = 0f;
    }

    private void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            basePosition = startPosition + new Vector3(Mathf.Sin(Time.time * 0.25f) * 2f, 0f, Mathf.Cos(Time.time * 0.25f) * 2f);
            MoveWithCollision(basePosition, patrolSpeed, true);
            return;
        }

        Transform point = patrolPoints[patrolIndex];
        if (point == null)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            return;
        }

        basePosition = point.position;
        MoveWithCollision(basePosition, patrolSpeed, true);
        if (Vector3.Distance(transform.position, basePosition) < 0.15f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }
    }

    private void Chase()
    {
        if (player == null)
        {
            return;
        }

        Vector3 target = player.position - (player.position - transform.position).normalized * combatDistance;
        target.y += Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        MoveWithCollision(target, patrolSpeed * 2f, true);
    }

    private void MoveWithCollision(Vector3 target, float speed, bool faceMovement)
    {
        Vector3 from = transform.position;
        Vector3 to = Vector3.MoveTowards(from, target, speed * Time.deltaTime);
        Vector3 step = to - from;
        if (step.sqrMagnitude < 0.0001f)
        {
            return;
        }

        float distance = step.magnitude;
        Vector3 direction = step / distance;

        if (!Physics.SphereCast(from, ClearanceRadius, direction, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            transform.position = to;
            if (faceMovement)
            {
                FaceTarget(to);
            }

            return;
        }

        float[] angles = { 35f, -35f, 70f, -70f, 105f, -105f };
        foreach (float angle in angles)
        {
            Vector3 rotated = Quaternion.Euler(0f, angle, 0f) * direction;
            if (Physics.SphereCast(from, ClearanceRadius, rotated, out RaycastHit rotatedHit, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            Vector3 slideTarget = from + rotated * distance;
            transform.position = slideTarget;
            if (faceMovement)
            {
                FaceTarget(slideTarget);
            }

            return;
        }
    }

    private void Attack()
    {
        if (player == null)
        {
            return;
        }

        FaceTarget(player.position);
        if (attackTimer <= 0f)
        {
            attackTimer = attackCooldown;
            SpawnProjectile();
        }
    }

    private void SpawnProjectile()
    {
        Transform origin = projectileOrigin != null ? projectileOrigin : transform;
        GameObject projectile = projectilePrefab != null
            ? Instantiate(projectilePrefab, origin.position, Quaternion.identity)
            : CreateFallbackProjectile(origin.position);
        EnergyProjectile energyProjectile = projectile.GetComponent<EnergyProjectile>();
        energyProjectile?.Configure(player, projectileDamage);
    }

    private GameObject CreateFallbackProjectile(Vector3 position)
    {
        GameObject projectile = new GameObject("SentinelEnergyProjectile");
        projectile.transform.position = position;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "Visual";
        visual.transform.SetParent(projectile.transform, false);
        visual.transform.localScale = Vector3.one * 0.18f;
        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider != null)
        {
            visualCollider.enabled = false;
            Destroy(visualCollider);
        }

        Light light = projectile.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.05f, 0.01f);
        light.range = 1.2f;
        light.intensity = 4f;

        projectile.AddComponent<SphereCollider>();
        projectile.AddComponent<EnergyProjectile>();
        return projectile;
    }

    private bool CanSeePlayer()
    {
        if (player == null || Vector3.Distance(transform.position, player.position) > detectionRange)
        {
            return false;
        }

        Vector3 origin = transform.position + Vector3.up * 0.1f;
        Vector3 destination = player.position + Vector3.up;
        Vector3 direction = destination - origin;
        if (!Physics.Raycast(origin, direction.normalized, out RaycastHit hit, direction.magnitude, visionMask, QueryTriggerInteraction.Ignore))
        {
            return true;
        }

        return hit.transform.IsChildOf(player) || hit.transform == player;
    }

    private void FaceTarget(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction.normalized, Vector3.up), Time.deltaTime * 6f);
        }
    }

    private Renderer[] FindVisorRenderers()
    {
        var result = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.name.ToLowerInvariant().Contains("visor"))
                {
                    result.Add(renderer);
                    break;
                }
            }
        }

        return result.ToArray();
    }

    private void SetVisorColor(Color color)
    {
        foreach (Renderer renderer in visorRenderers)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", color);
            renderer.SetPropertyBlock(block);
        }
    }

    private void DestroyWithEffect()
    {
        destroyed = true;
        hookedSource = null;
        ChangeState(SentinelState.Destroyed);
        foreach (Collider collider in GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = false;
        }

        GameProgress.Instance?.RegisterSentinelNeutralized();
        SpawnDestructionEffect();
        Destroy(gameObject, 1.2f);
    }

    private void SpawnDestructionEffect()
    {
        GameObject effectObject = new GameObject("SentinelDestructionEffect");
        effectObject.transform.position = transform.position;
        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.55f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.09f);
        main.startColor = new Color(1f, 0.18f, 0.02f, 1f);
        main.maxParticles = 48;
        particles.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });
        particles.Play();
        Destroy(effectObject, 1.5f);
    }
}
