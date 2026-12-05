
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody2D))]
public class SkillBullet : NetworkBehaviour
{
    [Header("Bullet Settings")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 3f;

    private Rigidbody2D rb;

    private ulong targetClientId;
    private Vector2 direction;
    private float lifeTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(EnemyHealth assignedEnemy)
    {
        if (!IsServer || assignedEnemy == null)
            return;

        // Remember the player whose dragons this bullet can damage.
        targetClientId = assignedEnemy.TargetClientId;

        direction = Vector2.up;
        lifeTimer = lifetime;

        rb.linearVelocity = direction * speed;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned)
            return;

        lifeTimer -= Time.fixedDeltaTime;

        if (lifeTimer <= 0f)
        {
            DespawnBullet();
            return;
        }

        rb.linearVelocity = direction * speed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer || !IsSpawned)
            return;

        EnemyHealth hitEnemy =
            other.GetComponentInParent<EnemyHealth>();

        if (hitEnemy == null)
            return;

        if (!hitEnemy.IsSpawned)
            return;

        // Only damage dragons belonging to this player's arena.
        if (hitEnemy.TargetClientId != targetClientId)
            return;

        int damage = Mathf.Max(
            1,
            Mathf.RoundToInt(hitEnemy.MaxHealth / 6f)
        );

        Debug.Log(
            $"[SkillBullet] Hit {hitEnemy.name} belonging to player " +
            $"{targetClientId}. Applying {damage} damage."
        );

        hitEnemy.TakeDamage(damage);

        DespawnBullet();
    }

    private void DespawnBullet()
    {
        if (!IsServer || !IsSpawned)
            return;

        NetworkObject.Despawn(true);
    }
}
