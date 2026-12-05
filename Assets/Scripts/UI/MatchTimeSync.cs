
using UnityEngine;
using Unity.Netcode;

public class MatchTimerSync : NetworkBehaviour
{
    [Header("Legacy Shared Timer")]
    public NetworkVariable<float> TimeRemaining =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    [Header("Individual Survival Times")]
    public NetworkVariable<float> Player1Time =
        new NetworkVariable<float>(0f);

    public NetworkVariable<float> Player2Time =
        new NetworkVariable<float>(0f);

    [Header("Enemy Defeat Counts")]
    public NetworkVariable<int> Player1EnemiesDefeated =
        new NetworkVariable<int>(0);

    public NetworkVariable<int> Player2EnemiesDefeated =
        new NetworkVariable<int>(0);

    public NetworkVariable<bool> TimerStarted =
        new NetworkVariable<bool>(false);

    public NetworkVariable<bool> TimerStopped =
        new NetworkVariable<bool>(false);

    private NetworkVariable<bool> player1Defeated =
        new NetworkVariable<bool>(false);

    private NetworkVariable<bool> player2Defeated =
        new NetworkVariable<bool>(false);

    private EnemySpawner enemySpawner;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            ResetTimerServer();

        enemySpawner = FindFirstObjectByType<EnemySpawner>();
    }

    private void Update()
    {
        if (!IsServer || TimerStopped.Value)
            return;

        if (!TimerStarted.Value)
        {
            if (enemySpawner == null)
                enemySpawner = FindFirstObjectByType<EnemySpawner>();

            if (enemySpawner == null || !enemySpawner.MatchStarted)
                return;

            TimerStarted.Value = true;
            Debug.Log("[MatchTimerSync] Individual stopwatches started.");
        }

        float delta = Time.deltaTime;

        if (!player1Defeated.Value)
            Player1Time.Value += delta;

        if (!player2Defeated.Value)
            Player2Time.Value += delta;

        // Keep the old shared display working for now.
        TimeRemaining.Value += delta;
    }

    public void StopPlayerTimerServer(ulong clientId)
    {
        if (!IsServer)
            return;

        if (clientId == NetworkManager.ServerClientId)
            player1Defeated.Value = true;
        else
            player2Defeated.Value = true;

        Debug.Log($"[MatchTimerSync] Timer stopped for player {clientId}.");
    }

    public void RegisterDragonDefeatedServer(ulong clientId)
    {
        if (!IsServer)
            return;

        if (clientId == NetworkManager.ServerClientId)
            Player1EnemiesDefeated.Value++;
        else
            Player2EnemiesDefeated.Value++;

        Debug.Log(
            $"[MatchTimerSync] Player {clientId} defeated a dragon. " +
            $"P1: {Player1EnemiesDefeated.Value}, " +
            $"P2: {Player2EnemiesDefeated.Value}"
        );
    }

    public void StopTimerServer()
    {
        if (!IsServer)
            return;

        TimerStopped.Value = true;
        Debug.Log("[MatchTimerSync] All stopwatches stopped.");
    }

    public void ResetTimerServer()
    {
        if (!IsServer)
            return;

        TimeRemaining.Value = 0f;
        Player1Time.Value = 0f;
        Player2Time.Value = 0f;

        Player1EnemiesDefeated.Value = 0;
        Player2EnemiesDefeated.Value = 0;

        player1Defeated.Value = false;
        player2Defeated.Value = false;

        TimerStarted.Value = false;
        TimerStopped.Value = false;

        Debug.Log("[MatchTimerSync] Timers and enemy counts reset.");
    }
}
