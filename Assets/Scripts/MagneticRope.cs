using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class MagneticRope : MonoBehaviour
{
    [SerializeField] private int segmentCount = 20;
    [SerializeField] private float width = 0.035f;
    [SerializeField] private float launchDuration = 0.28f;
    [SerializeField] private float waveAmplitude = 0.16f;
    [SerializeField] private float waveFrequency = 18f;
    [SerializeField] private float damping = 5f;

    private LineRenderer line;
    private Transform origin;
    private MagneticTarget target;
    private Vector3 fixedTargetPosition;
    private Vector3 targetLocalPoint;
    private MagneticPolarity polarity;
    private float launchTime = -1f;
    private bool active;

    public bool HasTarget => active;
    public MagneticTarget Target => target;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        ConfigureLine();
    }

    public void Initialize(Transform emitPoint, Material ropeMaterial, MagneticPolarity initialPolarity)
    {
        origin = emitPoint;
        polarity = initialPolarity;

        if (ropeMaterial != null)
        {
            line.sharedMaterial = ropeMaterial;
        }

        ConfigureLine();
        UpdateMaterialColor();
        line.enabled = false;
    }

    public void SetPolarity(MagneticPolarity value)
    {
        polarity = value;
        UpdateMaterialColor();
    }

    public void Fire(Vector3 destination, MagneticTarget magneticTarget)
    {
        target = magneticTarget;
        fixedTargetPosition = destination;
        targetLocalPoint = target != null ? target.transform.InverseTransformPoint(destination) : Vector3.zero;
        launchTime = 0f;
        active = true;
        line.enabled = true;
        SpawnImpactSparks(destination);
    }

    public void Clear()
    {
        active = false;
        target = null;
        launchTime = -1f;
        line.enabled = false;
    }

    public void Pulse()
    {
        if (active)
        {
            launchTime = 0f;
        }
    }

    private void Update()
    {
        if (!active || origin == null)
        {
            return;
        }

        if (target != null && !target.CanBeMagnetized)
        {
            Clear();
            return;
        }

        Vector3 start = origin.position;
        Vector3 end = target != null ? target.transform.TransformPoint(targetLocalPoint) : fixedTargetPosition;
        Vector3 direction = end - start;
        float distance = direction.magnitude;
        Vector3 forward = distance > 0.001f ? direction / distance : transform.forward;
        Vector3 lateral = Vector3.Cross(forward, Vector3.up);
        if (lateral.sqrMagnitude < 0.001f)
        {
            lateral = Vector3.Cross(forward, Vector3.right);
        }

        lateral.Normalize();
        float elapsed = launchTime >= 0f ? launchTime : launchDuration;

        for (int i = 0; i < line.positionCount; i++)
        {
            float normalized = i / (float)(line.positionCount - 1);
            Vector3 point = Vector3.Lerp(start, end, normalized);
            float envelope = Mathf.Sin(normalized * Mathf.PI);

            if (elapsed < launchDuration)
            {
                float wave = Mathf.Sin(elapsed * waveFrequency - normalized * Mathf.PI * 2f);
                point += lateral * wave * waveAmplitude * envelope * Mathf.Exp(-damping * elapsed);
            }
            else if (target != null)
            {
                float vibration = Mathf.Sin(Time.time * 32f + normalized * 14f) * 0.008f;
                point += lateral * vibration * envelope;
            }

            line.SetPosition(i, point);
        }

        if (launchTime >= 0f)
        {
            launchTime += Time.deltaTime;
        }
    }

    private void ConfigureLine()
    {
        if (line == null)
        {
            return;
        }

        line.positionCount = Mathf.Clamp(segmentCount, 16, 24);
        line.startWidth = width;
        line.endWidth = width * 0.7f;
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Tile;
        line.numCapVertices = 3;
        line.numCornerVertices = 3;
    }

    private void UpdateMaterialColor()
    {
        if (line == null || line.sharedMaterial == null)
        {
            return;
        }

        Color color = polarity.EmissionColor();
        line.sharedMaterial.SetColor("_EmissionColor", color);
        line.sharedMaterial.SetColor("_BaseColor", polarity.LightColor());
        line.sharedMaterial.EnableKeyword("_EMISSION");
    }

    private void SpawnImpactSparks(Vector3 position)
    {
        GameObject sparksObject = new GameObject("MagneticImpactSparks");
        sparksObject.transform.position = position;
        ParticleSystem particles = sparksObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
        main.startColor = polarity.EmissionColor();
        main.maxParticles = 32;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.02f;
        particles.Play();
        Destroy(sparksObject, 1.2f);
    }
}
