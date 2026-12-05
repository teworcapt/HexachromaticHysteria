
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using TMPro;

public class GameOverUI : MonoBehaviour
{
    [Header("Player 1 UI")]
    [SerializeField] private GameObject player1WinnerPanel;
    [SerializeField] private TMP_Text player1WinnerText;
    [SerializeField] private TMP_Text player1FinalTimeText;
    [SerializeField] private TMP_Text player1EnemiesText;
    [SerializeField] private Button restartButtonP1;

    [Header("Player 2 UI")]
    [SerializeField] private GameObject player2WinnerPanel;
    [SerializeField] private TMP_Text player2WinnerText;
    [SerializeField] private TMP_Text player2FinalTimeText;
    [SerializeField] private TMP_Text player2EnemiesText;
    [SerializeField] private Button restartButtonP2;

    private void Start()
    {
        HideWinner();

        if (restartButtonP1 != null)
            restartButtonP1.onClick.AddListener(RestartGame);

        if (restartButtonP2 != null)
            restartButtonP2.onClick.AddListener(RestartGame);
    }

    private void OnDestroy()
    {
        if (restartButtonP1 != null)
            restartButtonP1.onClick.RemoveListener(RestartGame);

        if (restartButtonP2 != null)
            restartButtonP2.onClick.RemoveListener(RestartGame);
    }

    public void ShowWinner(
        ulong winnerClientId,
        float p1Time,
        float p2Time,
        int p1Kills,
        int p2Kills)
    {
        bool player1Won = winnerClientId == 0;

        if (player1WinnerText != null)
            player1WinnerText.text = player1Won ? "YOU WIN!" : "YOU LOSE!";

        if (player2WinnerText != null)
            player2WinnerText.text = player1Won ? "YOU LOSE!" : "YOU WIN!";

        if (player1FinalTimeText != null)
            player1FinalTimeText.text = "FINAL TIME: " + FormatTime(p1Time);

        if (player2FinalTimeText != null)
            player2FinalTimeText.text = "FINAL TIME: " + FormatTime(p2Time);

        if (player1EnemiesText != null)
            player1EnemiesText.text = "DRAGONS DEFEATED: " + p1Kills;

        if (player2EnemiesText != null)
            player2EnemiesText.text = "DRAGONS DEFEATED: " + p2Kills;

        if (player1WinnerPanel != null)
            player1WinnerPanel.SetActive(true);

        if (player2WinnerPanel != null)
            player2WinnerPanel.SetActive(true);
    }

    private string FormatTime(float elapsedTime)
    {
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(elapsedTime));

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        return $"{minutes:00}:{seconds:00}";
    }

    public void HideWinner()
    {
        if (player1WinnerPanel != null)
            player1WinnerPanel.SetActive(false);

        if (player2WinnerPanel != null)
            player2WinnerPanel.SetActive(false);
    }

    public void RestartGame()
    {
        MatchTimer timer = FindFirstObjectByType<MatchTimer>();

        if (timer != null)
        {
            timer.RequestRestartServerRpc();
        }
        else
        {
            Debug.LogError("[GameOverUI] MatchTimer was not found.");
        }
    }
}
