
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

    private EnemySpawner encounterSpawner;
    private ulong targetClientId;
    private bool deathReported;

    public int CurrentHealth => currentHealth.Value;
    public int MaxHealth => maxHealth;

    // Identifies which player's arena this dragon belongs to.
    public ulong TargetClientId => targetClientId;

    public void InitializeEncounter(
        EnemySpawner spawner,
        ulong playerClientId)
    {
        encounterSpawner = spawner;
        targetClientId = playerClientId;
        deathReported = false;
    }

    public override void OnNetworkSpawn()
    {
        currentHealth.OnValueChanged += OnHealthChanged;

        if (IsServer)
            currentHealth.Value = maxHealth;

        UpdateHealthBar(currentHealth.Value);
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int previousValue, int newValue)
    {
        NetworkObject netObj = GetComponent<NetworkObject>();

        Debug.Log(
            $"[HEALTH DEBUG] " +
            $"Object: {gameObject.name} | " +
            $"Instance: {GetInstanceID()} | " +
            $"Network ID: {(netObj != null ? netObj.NetworkObjectId : 0)} | " +
            $"Health: {previousValue} -> {newValue} | " +
            $"Server: {IsServer}"
        );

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

        if (damage <= 0 || deathReported)
            return;

        Debug.Log(
            $"[SERVER DAMAGE] " +
            $"Network ID: {NetworkObjectId} | " +
            $"Target Player: {targetClientId} | " +
            $"Damage: {damage} | " +
            $"Health Before: {currentHealth.Value}"
        );

        currentHealth.Value = Mathf.Max(
            currentHealth.Value - damage,
            0
        );

        Debug.Log(
            $"[SERVER DAMAGE] Network ID: {NetworkObjectId} | " +
            $"Health After: {currentHealth.Value}"
        );

        if (currentHealth.Value <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (!IsServer || !IsSpawned || deathReported)
            return;

        deathReported = true;

        Debug.Log(
            $"[EnemyHealth] Dragon defeated for player {targetClientId}!"
        );

        if (encounterSpawner != null)
        {
            encounterSpawner.OnDragonDefeated(
                targetClientId,
                this
            );
        }

        NetworkObject.Despawn(true);
    }
}
