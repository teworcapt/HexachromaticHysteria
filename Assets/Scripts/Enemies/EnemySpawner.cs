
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

    [Header("Encounter Settings")]
    [SerializeField] private float nextEncounterDelay = 3f;
    [SerializeField] private float pairHorizontalSpacing = 2f;

    private NetworkManager networkManager;
    private MatchTimerSync matchTimer;

    private bool matchStarted;
    private bool spawningStopped;

    public bool MatchStarted => matchStarted;

    private static readonly DragonType[,] PairOrder =
    {
        { DragonType.FireDragon, DragonType.WindDragon },
        { DragonType.EarthDragon, DragonType.WaterDragon },
        { DragonType.FireDragon, DragonType.EarthDragon },
        { DragonType.WindDragon, DragonType.WaterDragon }
    };

    private class PlayerEncounterState
    {
        public ulong ClientId;
        public int PairIndex;
        public bool WaitingForNext;
        public bool Completed;
        public bool Defeated;

        public readonly List<EnemyHealth> ActiveEnemies =
            new List<EnemyHealth>();
    }

    private readonly Dictionary<ulong, PlayerEncounterState> playerStates =
        new Dictionary<ulong, PlayerEncounterState>();

    private void Start()
    {
        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
        {
            Debug.LogError("[EnemySpawner] NetworkManager not found.");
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
        TryStartMatch();
    }

    private void TryStartMatch()
    {
        if (matchStarted || !IsServer())
            return;

        if (networkManager.ConnectedClientsIds.Count < 2)
            return;

        if (matchTimerPrefab == null)
        {
            Debug.LogError("[EnemySpawner] Match Timer Prefab is missing.");
            return;
        }

        NetworkObject timer = Instantiate(
            matchTimerPrefab,
            Vector3.zero,
            Quaternion.identity
        );

        timer.Spawn();

        matchTimer = timer.GetComponent<MatchTimerSync>();

        if (matchTimer == null)
            Debug.LogError("[EnemySpawner] MatchTimerSync missing from timer prefab.");

        matchStarted = true;
        spawningStopped = false;

        foreach (ulong clientId in networkManager.ConnectedClientsIds)
            StartPlayerProgression(clientId);
    }

    private void StartPlayerProgression(ulong clientId)
    {
        if (!IsServer() || spawningStopped || playerStates.ContainsKey(clientId))
            return;

        PlayerEncounterState state = new PlayerEncounterState
        {
            ClientId = clientId,
            PairIndex = 0
        };

        playerStates.Add(clientId, state);

        SpawnNextEncounter(state);
    }

    private void SpawnNextEncounter(PlayerEncounterState state)
    {
        if (!IsServer() ||
            spawningStopped ||
            !matchStarted ||
            state.Defeated ||
            state.Completed)
            return;

        state.WaitingForNext = false;

        if (state.PairIndex >= PairOrder.GetLength(0))
        {
            state.Completed = true;
            return;
        }

        int pairIndex = state.PairIndex++;

        float halfSpacing = pairHorizontalSpacing / 2f;

        SpawnDragonForPlayer(
            state,
            PairOrder[pairIndex, 0],
            new Vector3(-halfSpacing, 0f, 0f),
            -1
        );

        SpawnDragonForPlayer(
            state,
            PairOrder[pairIndex, 1],
            new Vector3(halfSpacing, 0f, 0f),
            1
        );

        if (state.ActiveEnemies.Count == 0)
        {
            state.WaitingForNext = true;
            StartCoroutine(SpawnNextAfterDelay(state));
        }
    }

    private void SpawnDragonForPlayer(
        PlayerEncounterState state,
        DragonType dragonType,
        Vector3 positionOffset,
        int initialMoveDirection)
    {
        if (!IsServer() || spawningStopped || state.Defeated)
            return;

        bool isPlayerOne = state.ClientId == NetworkManager.ServerClientId;

        Transform spawnPoint = isPlayerOne
            ? player1SpawnPoint
            : player2SpawnPoint;

        BoxCollider2D arenaBounds = isPlayerOne
            ? arenaP1
            : arenaP2;

        if (enemyPrefab == null)
        {
            Debug.LogError("[EnemySpawner] Enemy Prefab is missing.");
            return;
        }

        if (spawnPoint == null || arenaBounds == null)
        {
            Debug.LogError(
                $"[EnemySpawner] Spawn point or arena bounds missing for player {state.ClientId}."
            );
            return;
        }

        Vector3 spawnPosition = spawnPoint.position + positionOffset;

        spawnPosition.x = Mathf.Clamp(
            spawnPosition.x,
            arenaBounds.bounds.min.x + 0.5f,
            arenaBounds.bounds.max.x - 0.5f
        );

        NetworkObject enemy = Instantiate(
            enemyPrefab,
            spawnPosition,
            spawnPoint.rotation
        );

        foreach (Collider2D enemyCollider in
                 enemy.GetComponentsInChildren<Collider2D>(true))
        {
            enemyCollider.enabled = true;
        }

        DragonController dragonController =
            enemy.GetComponent<DragonController>();

        EnemyShooter shooter = enemy.GetComponent<EnemyShooter>();

        if (shooter != null)
        {
            shooter.SetTargetClient(state.ClientId);
            shooter.SetProjectilePool(projectilePool);
            shooter.SetArenaBounds(arenaBounds);
            shooter.SetInitialMoveDirection(initialMoveDirection);
        }
        else
        {
            Debug.LogError("[EnemySpawner] EnemyShooter missing.");
        }

        EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();

        if (enemyHealth == null)
        {
            Debug.LogError("[EnemySpawner] EnemyHealth missing.");
            Destroy(enemy.gameObject);
            return;
        }

        enemyHealth.InitializeEncounter(this, state.ClientId);

        enemy.Spawn(true);

        if (dragonController != null)
            dragonController.SetDragonType(dragonType);

        state.ActiveEnemies.Add(enemyHealth);

        StartCoroutine(AssignSkillTarget(state.ClientId, enemyHealth));
    }

    public void OnDragonDefeated(ulong clientId, EnemyHealth defeatedEnemy)
    {
        if (!IsServer() || spawningStopped)
            return;

        if (!playerStates.TryGetValue(clientId, out PlayerEncounterState state))
            return;

        if (state.Defeated)
            return;

        if (matchTimer != null)
            matchTimer.RegisterDragonDefeatedServer(clientId);

        state.ActiveEnemies.RemoveAll(
            enemy => enemy == null ||
                     !enemy.IsSpawned ||
                     enemy == defeatedEnemy
        );

        if (state.ActiveEnemies.Count > 0)
        {
            StartCoroutine(
                AssignSkillTarget(clientId, state.ActiveEnemies[0])
            );

            return;
        }

        if (state.WaitingForNext || state.Completed)
            return;

        state.WaitingForNext = true;
        StartCoroutine(SpawnNextAfterDelay(state));
    }

    private IEnumerator SpawnNextAfterDelay(PlayerEncounterState state)
    {
        yield return new WaitForSeconds(nextEncounterDelay);

        if (!IsServer() ||
            spawningStopped ||
            !matchStarted ||
            state.Defeated ||
            state.Completed)
            yield break;

        if (!playerStates.TryGetValue(state.ClientId, out PlayerEncounterState currentState))
            yield break;

        if (currentState != state)
            yield break;

        SpawnNextEncounter(state);
    }

    private IEnumerator AssignSkillTarget(
        ulong clientId,
        EnemyHealth enemyHealth)
    {
        const float timeout = 10f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            if (!IsServer() ||
                spawningStopped ||
                !playerStates.TryGetValue(clientId, out PlayerEncounterState state) ||
                state.Defeated)
                yield break;

            if (enemyHealth == null || !enemyHealth.IsSpawned)
                yield break;

            PlayerSkill[] skills = FindObjectsByType<PlayerSkill>(
                FindObjectsSortMode.None
            );

            foreach (PlayerSkill skill in skills)
            {
                if (skill != null &&
                    skill.IsSpawned &&
                    skill.OwnerClientId == clientId)
                {
                    skill.SetTargetEnemy(enemyHealth);
                    yield break;
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private bool IsServer()
    {
        return networkManager != null && networkManager.IsServer;
    }

    // Stops all encounters when the match ends.
    public void StopSpawning()
    {
        if (!IsServer())
            return;

        spawningStopped = true;
        StopAllCoroutines();

        if (matchTimer != null)
            matchTimer.StopTimerServer();
    }

    // Stops encounters for one player without affecting the other.
    public void StopPlayerSpawning(ulong clientId)
    {
        if (!IsServer())
            return;

        if (!playerStates.TryGetValue(clientId, out PlayerEncounterState state))
            return;

        if (state.Defeated)
            return;

        state.Defeated = true;
        state.Completed = true;
        state.WaitingForNext = false;

        foreach (EnemyHealth enemy in state.ActiveEnemies)
        {
            if (enemy != null && enemy.IsSpawned)
                enemy.NetworkObject.Despawn(true);
        }

        state.ActiveEnemies.Clear();
    }

    public void RestartMatch()
    {
        if (!IsServer())
            return;

        StopAllCoroutines();

        foreach (PlayerEncounterState state in playerStates.Values)
        {
            foreach (EnemyHealth enemy in state.ActiveEnemies)
            {
                if (enemy != null && enemy.IsSpawned)
                    enemy.NetworkObject.Despawn(true);
            }

            state.ActiveEnemies.Clear();
        }

        playerStates.Clear();

        EnemyProjectile[] projectiles = FindObjectsByType<EnemyProjectile>(
            FindObjectsSortMode.None
        );

        foreach (EnemyProjectile projectile in projectiles)
        {
            NetworkObject netObj = projectile.GetComponent<NetworkObject>();

            if (netObj != null && netObj.IsSpawned)
                netObj.Despawn(true);
        }

        SkillBullet[] skillBullets = FindObjectsByType<SkillBullet>(
            FindObjectsSortMode.None
        );

        foreach (SkillBullet bullet in skillBullets)
        {
            NetworkObject netObj = bullet.GetComponent<NetworkObject>();

            if (netObj != null && netObj.IsSpawned)
                netObj.Despawn(true);
        }

        if (matchTimer != null)
            matchTimer.ResetTimerServer();

        spawningStopped = false;
        matchStarted = true;

        foreach (ulong clientId in networkManager.ConnectedClientsIds)
            StartPlayerProgression(clientId);
    }
}
