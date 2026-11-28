
using UnityEngine;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkObject enemyPrefab;
    [SerializeField] private Transform player1SpawnPoint;
    [SerializeField] private Transform player2SpawnPoint;
    [SerializeField] private ProjectilePool projectilePool;
    [SerializeField] private NetworkObject matchTimerPrefab;

    [Header("Arena Bounds")]
    [SerializeField] private BoxCollider2D arenaP1;
    [SerializeField] private BoxCollider2D arenaP2;

    [Header("Dragon Types")]
    [SerializeField] private DragonType player1DragonType;
    [SerializeField] private DragonType player2DragonType;

    private NetworkManager networkManager;
    private bool matchStarted;

    private readonly HashSet<ulong> spawnedPlayers = new();
    private readonly List<NetworkObject> spawnedEnemies = new();

    public bool MatchStarted => matchStarted;

    private void Start()
    {
        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
        {
            Debug.LogError("[EnemySpawner] NetworkManager not found!");
            return;
        }

        networkManager.OnServerStarted += HandleServerStarted;
        networkManager.OnClientConnectedCallback += HandleClientConnected;

        if (networkManager.IsServer)
            TryStartMatch();
    }

    private void OnDestroy()
    {
        if (networkManager == null)
            return;

        networkManager.OnServerStarted -= HandleServerStarted;
        networkManager.OnClientConnectedCallback -= HandleClientConnected;
    }

    private void HandleServerStarted()
    {
        TryStartMatch();
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (networkManager == null || !networkManager.IsServer)
            return;

        TryStartMatch();
    }

    private void TryStartMatch()
    {
        if (matchStarted)
            return;

        if (!networkManager.IsServer ||
            networkManager.ConnectedClientsIds.Count < 2)
            return;

        if (matchTimerPrefab != null)
        {
            NetworkObject timer = Instantiate(
                matchTimerPrefab,
                Vector3.zero,
                Quaternion.identity
            );

            timer.Spawn();
        }
        else
        {
            Debug.LogError("[EnemySpawner] Match Timer Prefab is missing!");
        }

        matchStarted = true;

        foreach (ulong clientId in networkManager.ConnectedClientsIds)
        {
            SpawnEnemyForPlayer(clientId);
        }
    }

    private void SpawnEnemyForPlayer(ulong clientId)
    {
        if (spawnedPlayers.Contains(clientId))
            return;

        bool isPlayerOne =
            clientId == NetworkManager.ServerClientId;

        Transform spawnPoint = isPlayerOne
            ? player1SpawnPoint
            : player2SpawnPoint;

        DragonType dragonType = isPlayerOne
            ? player1DragonType
            : player2DragonType;

        BoxCollider2D arenaBounds = isPlayerOne
            ? arenaP1
            : arenaP2;

        if (enemyPrefab == null)
        {
            Debug.LogError("[EnemySpawner] Enemy Prefab is missing!");
            return;
        }

        if (spawnPoint == null)
        {
            Debug.LogError(
                $"[EnemySpawner] Missing spawn point for client {clientId}."
            );
            return;
        }

        if (arenaBounds == null)
        {
            Debug.LogError(
                $"[EnemySpawner] Missing arena bounds for client {clientId}."
            );
            return;
        }

        // Create enemy
        NetworkObject enemy = Instantiate(
            enemyPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        // Assign dragon type
        DragonController dragonController =
            enemy.GetComponent<DragonController>();

        if (dragonController != null)
        {
            dragonController.SetDragonType(dragonType);
        }
        else
        {
            Debug.LogError(
                "[EnemySpawner] DragonController component missing!"
            );
        }

        // Assign enemy shooter settings
        EnemyShooter shooter = enemy.GetComponent<EnemyShooter>();

        if (shooter != null)
        {
            shooter.SetTargetClient(clientId);
            shooter.SetProjectilePool(projectilePool);
            shooter.SetArenaBounds(arenaBounds);
        }
        else
        {
            Debug.LogError("[EnemySpawner] EnemyShooter component missing!");
        }

        // Spawn enemy over network
        enemy.Spawn(true);

        // Connect enemy health to the corresponding player skill
        EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();

        if (enemyHealth != null)
        {
            StartCoroutine(AssignSkillTarget(clientId, enemyHealth));
        }
        else
        {
            Debug.LogError("[EnemySpawner] EnemyHealth component missing!");
        }

        spawnedEnemies.Add(enemy);
        spawnedPlayers.Add(clientId);

        Debug.Log($"[EnemySpawner] Enemy spawned for client {clientId}.");
    }

    private IEnumerator AssignSkillTarget(
        ulong clientId,
        EnemyHealth enemyHealth)
    {
        float timeout = 10f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            PlayerSkill[] skills =
                FindObjectsByType<PlayerSkill>(
                    FindObjectsSortMode.None
                );

            foreach (PlayerSkill skill in skills)
            {
                if (skill != null &&
                    skill.IsSpawned &&
                    skill.OwnerClientId == clientId)
                {
                    skill.SetTargetEnemy(enemyHealth);

                    Debug.Log(
                        $"[EnemySpawner] Skill target assigned to client {clientId}."
                    );

                    yield break;
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.LogError(
            $"[EnemySpawner] Could not find PlayerSkill for client {clientId}."
        );
    }

    public void StopSpawning()
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
            return;

        matchStarted = false;
    }

    public void RestartMatch()
    {
        if (networkManager == null || !networkManager.IsServer)
            return;

        // Despawn previous enemies
        foreach (NetworkObject enemy in spawnedEnemies)
        {
            if (enemy != null && enemy.IsSpawned)
                enemy.Despawn(true);
        }

        spawnedEnemies.Clear();
        spawnedPlayers.Clear();

        // Despawn existing enemy projectiles
        EnemyProjectile[] projectiles =
            FindObjectsByType<EnemyProjectile>(
                FindObjectsSortMode.None
            );

        foreach (EnemyProjectile projectile in projectiles)
        {
            NetworkObject netObj =
                projectile.GetComponent<NetworkObject>();

            if (netObj != null && netObj.IsSpawned)
                netObj.Despawn(true);
        }

        // Spawn new enemies
        matchStarted = false;

        foreach (ulong clientId in networkManager.ConnectedClientsIds)
        {
            SpawnEnemyForPlayer(clientId);
        }

        matchStarted = spawnedPlayers.Count >= 2;
    }
}
