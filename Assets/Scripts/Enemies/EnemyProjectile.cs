using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : NetworkBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float boundaryPadding = 0.5f;

    private Rigidbody2D rb;
    private Vector2 direction;
    private float lifeTimer;

    private ProjectilePool pool;
    private BoxCollider2D arenaBounds;

    private NetworkVariable<ulong> targetClientId =
        new NetworkVariable<ulong>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(
        Vector2 newDirection,
        ProjectilePool ownerPool,
        ulong targetId,
        BoxCollider2D assignedArena)
    {
        direction = newDirection.normalized;
        pool = ownerPool;
        arenaBounds = assignedArena;
        lifeTimer = lifetime;

        targetClientId.Value = targetId;

        rb.position = transform.position;
        rb.linearVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned)
            return;

        rb.MovePosition(rb.position + direction * speed * Time.fixedDeltaTime);

        lifeTimer -= Time.fixedDeltaTime;

        if (lifeTimer <= 0f)
        {
            ReturnToPool();
            return;
        }

        CheckArenaBounds();
    }

    private void CheckArenaBounds()
    {
        if (arenaBounds == null)
            return;

        Bounds bounds = arenaBounds.bounds;

        // Allow a small margin beyond the arena boundary.
        bounds.Expand(boundaryPadding * 2f);

        if (!bounds.Contains(rb.position))
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer || !IsSpawned)
            return;

        NetworkObject hitNetworkObject =
            other.GetComponentInParent<NetworkObject>();

        if (hitNetworkObject == null)
            return;

        // Only damage the intended player.
        if (hitNetworkObject.OwnerClientId != targetClientId.Value)
            return;

        PlayerLives playerLives =
            hitNetworkObject.GetComponentInChildren<PlayerLives>();

        if (playerLives != null)
        {
            playerLives.LoseLife();
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        if (!IsServer || !IsSpawned || pool == null)
            return;

        pool.ReturnProjectile(this);
    }
}