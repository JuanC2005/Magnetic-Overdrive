using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class EnergyProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 16f;
    [SerializeField] private float damage = 12f;
    [SerializeField] private float lifetime = 4f;

    private Transform target;

    public void Configure(Transform targetTransform, float projectileDamage)
    {
        target = targetTransform;
        damage = projectileDamage;
    }

    private void Awake()
    {
        SphereCollider collider = GetComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 0.12f;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 direction = target.position - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        transform.position += transform.forward * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<EnergyProjectile>() != null || other.GetComponentInParent<SentinelEnemy>() != null)
        {
            return;
        }

        JouleHealth health = other.GetComponentInParent<JouleHealth>();
        if (health != null)
        {
            health.Damage(damage);
        }

        Destroy(gameObject);
    }
}
