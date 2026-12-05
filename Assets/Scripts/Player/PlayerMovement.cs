
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool isPlayerOne = true;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveP1;
    [SerializeField] private InputActionReference moveP2;

    private InputAction activeMoveAction;

    [Header("Arena")]
    [SerializeField] private BoxCollider2D arenaBounds;
    [SerializeField] private float boundaryPadding = 0.35f;

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private PlayerLives playerLives;

    private Vector2 movementInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        playerLives = GetComponent<PlayerLives>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    public override void OnNetworkSpawn()
    {
        isPlayerOne = OwnerClientId == NetworkManager.ServerClientId;

        if (!IsOwner)
            return;

        AssignArenaBounds();

        activeMoveAction = isPlayerOne
            ? moveP1?.action
            : moveP2?.action;

        if (activeMoveAction != null)
        {
            activeMoveAction.Enable();
        }
        else
        {
            Debug.LogError("Movement Input Action is not assigned!", this);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && activeMoveAction != null)
        {
            activeMoveAction.Disable();
            activeMoveAction = null;
        }
    }

    public void SetArenaBounds(BoxCollider2D bounds)
    {
        arenaBounds = bounds;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner || activeMoveAction == null)
        {
            movementInput = Vector2.zero;
            return;
        }

        if (playerLives != null && playerLives.IsDead)
        {
            movementInput = Vector2.zero;
            return;
        }

        movementInput = activeMoveAction.ReadValue<Vector2>();
        movementInput = Vector2.ClampMagnitude(movementInput, 1f);
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (playerLives != null && playerLives.IsDead)
        {
            movementInput = Vector2.zero;
            return;
        }

        Vector2 nextPosition =
            rb.position + movementInput * moveSpeed * Time.fixedDeltaTime;

        if (arenaBounds != null && playerCollider != null)
        {
            Bounds bounds = arenaBounds.bounds;

            float halfWidth = playerCollider.bounds.extents.x;
            float halfHeight = playerCollider.bounds.extents.y;

            nextPosition.x = Mathf.Clamp(
                nextPosition.x,
                bounds.min.x + halfWidth + boundaryPadding,
                bounds.max.x - halfWidth - boundaryPadding
            );

            nextPosition.y = Mathf.Clamp(
                nextPosition.y,
                bounds.min.y + halfHeight + boundaryPadding,
                bounds.max.y - halfHeight - boundaryPadding
            );
        }

        rb.MovePosition(nextPosition);
    }

    private void AssignArenaBounds()
    {
        string arenaName = isPlayerOne ? "Arena_P1" : "Arena_P2";

        GameObject arenaObject = GameObject.Find(arenaName);

        if (arenaObject != null)
        {
            arenaBounds = arenaObject.GetComponent<BoxCollider2D>();
        }
        else
        {
            Debug.LogError($"Could not find {arenaName}!", this);
        }
    }
}
