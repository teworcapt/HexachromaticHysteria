using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class EnemyHealth : NetworkBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;

    [Header("Health Bar")]
    [SerializeField] private Slider healthBar;

    private NetworkVariable<int> currentHealth =
        new NetworkVariable<int>(
            100,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int CurrentHealth => currentHealth.Value;
    public int MaxHealth => maxHealth;

    public override void OnNetworkSpawn()
    {
        currentHealth.OnValueChanged += OnHealthChanged;

        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        UpdateHealthBar(currentHealth.Value);
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int previousValue, int newValue)
    {
        UpdateHealthBar(newValue);
    }

    private void UpdateHealthBar(int health)
    {
        if (healthBar == null)
            return;

        healthBar.maxValue = maxHealth;
        healthBar.value = health;
    }

    public void TakeDamage(int damage)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (damage <= 0)
            return;

        currentHealth.Value = Mathf.Max(
            currentHealth.Value - damage,
            0
        );

        if (currentHealth.Value <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (!IsServer || !IsSpawned)
            return;

        NetworkObject.Despawn(true);
    }
}