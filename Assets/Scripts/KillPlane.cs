using UnityEngine;

public class KillPlane : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;

    private void OnTriggerEnter(Collider other)
    {
        JouleHealth health = other.GetComponentInParent<JouleHealth>();
        if (health == null)
        {
            return;
        }

        Rigidbody body = health.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.useGravity = true;
        }

        health.transform.position = respawnPoint != null ? respawnPoint.position : Vector3.up;
        health.Restore(health.MaxHealth);
    }

    public void Configure(Transform point)
    {
        respawnPoint = point;
    }
}
