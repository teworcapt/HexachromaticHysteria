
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

    private ulong targetClientId;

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
        targetClientId = targetId;
        arenaBounds = assignedArena;

        lifeTimer = lifetime;

        rb.position = transform.position;
        rb.linearVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned)
            return;

        rb.MovePosition(
            rb.position + direction * speed * Time.fixedDeltaTime
        );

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

        // Only hit the player this projectile was targeting.
        if (hitNetworkObject.OwnerClientId != targetClientId)
            return;

        PlayerLives playerLives =
            hitNetworkObject.GetComponent<PlayerLives>();

        if (playerLives != null)
        {
            playerLives.LoseLife();

            // The projectile disappears even if the player is invulnerable.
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
