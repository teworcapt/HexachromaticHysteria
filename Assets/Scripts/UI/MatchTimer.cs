
using UnityEngine;
using TMPro;
using Unity.Netcode;

public class MatchTimer : NetworkBehaviour
{
    [Header("Timer Displays")]
    [SerializeField] private TMP_Text MatchTimer_1;
    [SerializeField] private TMP_Text MatchTimer_2;

    private MatchTimerSync matchTimerSync;
    private bool restartInProgress;

    public override void OnNetworkSpawn()
    {
        // Find the synchronized stopwatch.
        matchTimerSync = FindFirstObjectByType<MatchTimerSync>();

        // Automatically find both timer displays.
        GameObject p1Canvas = GameObject.Find("Player1Canvas");
        GameObject p2Canvas = GameObject.Find("Player2Canvas");

        if (p1Canvas != null)
        {
            Transform timer = p1Canvas.transform.Find("MatchTimer_1");

            if (timer != null)
                MatchTimer_1 = timer.GetComponentInChildren<TMP_Text>();
        }

        if (p2Canvas != null)
        {
            Transform timer = p2Canvas.transform.Find("MatchTimer_2");

            if (timer != null)
                MatchTimer_2 = timer.GetComponentInChildren<TMP_Text>();
        }

        if (matchTimerSync != null)
        {
            matchTimerSync.TimeRemaining.OnValueChanged += OnTimeChanged;

            UpdateTimerDisplay(matchTimerSync.TimeRemaining.Value);
        }
        else
        {
            Debug.LogError("[MatchTimer] MatchTimerSync was not found!");
        }
    }

    public override void OnNetworkDespawn()
    {
        if (matchTimerSync != null)
        {
            matchTimerSync.TimeRemaining.OnValueChanged -= OnTimeChanged;
        }
    }

    private void OnTimeChanged(float oldValue, float newValue)
    {
        UpdateTimerDisplay(newValue);
    }

    private void UpdateTimerDisplay(float elapsedTime)
    {
        int totalSeconds = Mathf.FloorToInt(elapsedTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        string timeText = $"{minutes:00}:{seconds:00}";

        if (MatchTimer_1 != null)
            MatchTimer_1.text = timeText;

        if (MatchTimer_2 != null)
            MatchTimer_2.text = timeText;
    }

    // Called by the restart button.
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestRestartServerRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || restartInProgress)
            return;

        restartInProgress = true;

        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();

        if (spawner == null)
        {
            Debug.LogError("[MatchTimer] EnemySpawner was not found!");
            restartInProgress = false;
            return;
        }

        // Reset both players' lives.
        PlayerLives[] players =
            FindObjectsByType<PlayerLives>(FindObjectsSortMode.None);

        foreach (PlayerLives player in players)
        {
            player.ResetLivesServer();
        }

        // Reset the synchronized stopwatch.
        if (matchTimerSync != null)
        {
            matchTimerSync.ResetTimerServer();
        }

        // Restart dragon encounters.
        spawner.RestartMatch();

        // Hide the winner panel on both screens.
        HideWinnerClientRpc();

        restartInProgress = false;

        Debug.Log("[MatchTimer] Match restarted!");
    }

    [ClientRpc]
    private void HideWinnerClientRpc()
    {
        GameOverUI ui = FindFirstObjectByType<GameOverUI>();

        if (ui != null)
            ui.HideWinner();
    }
}
