
using UnityEngine;
using Unity.Netcode;
using TMPro;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerLives : NetworkBehaviour
{
    [Header("Lives Settings")]
    [SerializeField] private int startingLives = 10;

    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private float invulnerabilityDuration = 2f;

    [Header("Blink Settings")]
    [SerializeField] private float blinkInterval = 0.15f;

    [Header("UI")]
    [SerializeField] private TMP_Text livesText;

    private static bool matchEnded;

    private readonly NetworkVariable<int> currentLives =
        new NetworkVariable<int>(
            10,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<bool> isDead =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<bool> isInvulnerable =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private SpriteRenderer spriteRenderer;
    private Coroutine blinkCoroutine;

    public int CurrentLives => currentLives.Value;
    public bool IsDead => isDead.Value;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        currentLives.OnValueChanged += OnLivesChanged;
        isDead.OnValueChanged += OnLifeStateChanged;
        isInvulnerable.OnValueChanged += OnLifeStateChanged;

        if (IsServer)
        {
            if (OwnerClientId == NetworkManager.ServerClientId)
                matchEnded = false;

            currentLives.Value = startingLives;
            isDead.Value = false;
            isInvulnerable.Value = false;
        }

        FindLivesText();
        UpdateLivesDisplay(CurrentLives);
        UpdateVisualState();
    }

    public override void OnNetworkDespawn()
    {
        currentLives.OnValueChanged -= OnLivesChanged;
        isDead.OnValueChanged -= OnLifeStateChanged;
        isInvulnerable.OnValueChanged -= OnLifeStateChanged;

        StopAllCoroutines();
        blinkCoroutine = null;

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
    }

    private void OnLivesChanged(int previousValue, int newValue)
    {
        UpdateLivesDisplay(newValue);
    }

    private void OnLifeStateChanged(bool previousValue, bool newValue)
    {
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        if (playerCollider != null)
            playerCollider.enabled = !isDead.Value;

        if (isDead.Value || isInvulnerable.Value)
        {
            StartBlinking();
        }
        else
        {
            StopBlinking();

            if (spriteRenderer != null)
                spriteRenderer.enabled = true;
        }
    }

    private void StartBlinking()
    {
        if (blinkCoroutine == null)
            blinkCoroutine = StartCoroutine(BlinkRoutine());
    }

    private void StopBlinking()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (spriteRenderer != null && !isDead.Value)
            spriteRenderer.enabled = true;
    }

    private IEnumerator BlinkRoutine()
    {
        while (IsSpawned && (isDead.Value || isInvulnerable.Value))
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = !spriteRenderer.enabled;

            yield return new WaitForSeconds(blinkInterval);
        }

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;

        blinkCoroutine = null;
    }

    private void FindLivesText()
    {
        string objectName =
            OwnerClientId == NetworkManager.ServerClientId
                ? "LivesText_P1"
                : "LivesText_P2";

        GameObject textObject = GameObject.Find(objectName);

        if (textObject != null)
            livesText = textObject.GetComponent<TMP_Text>();
    }

    private void UpdateLivesDisplay(int lives)
    {
        if (livesText != null)
            livesText.text = "LIVES: " + lives;
    }

    public void LoseLife()
    {
        if (!IsServer ||
            !IsSpawned ||
            matchEnded ||
            IsDead ||
            isInvulnerable.Value ||
            currentLives.Value <= 0)
            return;

        currentLives.Value--;

        if (currentLives.Value <= 0)
        {
            isDead.Value = true;
            EndMatch();
            return;
        }

        isDead.Value = true;
        isInvulnerable.Value = true;

        Transform spawnPoint = FindPlayerSpawnPoint();

        if (spawnPoint == null)
        {
            Debug.LogError($"Spawn point missing for player {OwnerClientId}.");
            return;
        }

        Vector2 spawnPosition = spawnPoint.position;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.position = spawnPosition;
        transform.position = spawnPosition;

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        if (!IsServer || !IsSpawned || matchEnded)
            yield break;

        isDead.Value = false;

        float remainingInvulnerability = Mathf.Max(
            0f,
            invulnerabilityDuration - respawnDelay
        );

        yield return new WaitForSeconds(remainingInvulnerability);

        if (!IsServer || !IsSpawned || matchEnded)
            yield break;

        isInvulnerable.Value = false;
    }

    private Transform FindPlayerSpawnPoint()
    {
        string pointName =
            OwnerClientId == NetworkManager.ServerClientId
                ? "SpawnPoint_P1"
                : "SpawnPoint_P2";

        GameObject point = GameObject.Find(pointName);

        return point != null ? point.transform : null;
    }

    private void EndMatch()
    {
        if (!IsServer || matchEnded)
            return;

        matchEnded = true;

        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();

        if (spawner != null)
            spawner.StopSpawning();

        MatchTimerSync timerSync =
            FindFirstObjectByType<MatchTimerSync>();

        if (timerSync != null)
            timerSync.StopTimerServer();

        float p1Time = timerSync != null
            ? timerSync.Player1Time.Value
            : 0f;

        float p2Time = timerSync != null
            ? timerSync.Player2Time.Value
            : 0f;

        int p1Kills = timerSync != null
            ? timerSync.Player1EnemiesDefeated.Value
            : 0;

        int p2Kills = timerSync != null
            ? timerSync.Player2EnemiesDefeated.Value
            : 0;

        ulong winnerClientId =
            OwnerClientId == NetworkManager.ServerClientId
                ? 1UL
                : NetworkManager.ServerClientId;

        ShowWinnerClientRpc(
            winnerClientId,
            p1Time,
            p2Time,
            p1Kills,
            p2Kills
        );
    }

    [ClientRpc]
    private void ShowWinnerClientRpc(
        ulong winnerClientId,
        float p1Time,
        float p2Time,
        int p1Kills,
        int p2Kills)
    {
        GameOverUI ui = FindFirstObjectByType<GameOverUI>();

        if (ui != null)
        {
            ui.ShowWinner(
                winnerClientId,
                p1Time,
                p2Time,
                p1Kills,
                p2Kills
            );
        }
    }

    public void ResetLivesServer()
    {
        if (!IsServer)
            return;

        matchEnded = false;

        StopAllCoroutines();
        blinkCoroutine = null;

        currentLives.Value = startingLives;
        isInvulnerable.Value = false;
        isDead.Value = false;

        UpdateVisualState();
    }
}
