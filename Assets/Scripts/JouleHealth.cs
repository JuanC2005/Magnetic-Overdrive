using System;
using UnityEngine;

[DisallowMultipleComponent]
public class JouleHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    public event Action<float, float> HealthChanged;
    public event Action<float> Damaged;
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float Normalized => maxHealth <= 0f ? 0f : currentHealth / maxHealth;
    public bool IsDead => currentHealth <= 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void Damage(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        HealthChanged?.Invoke(currentHealth, maxHealth);
        Damaged?.Invoke(amount);
        if (currentHealth <= 0f)
        {
            FindFirstObjectByType<GameFlowController>()?.TriggerGameOver();
        }
    }

    public void Restore(float amount)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
