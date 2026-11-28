
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody2D))]
public class SkillBullet : NetworkBehaviour
{
    [Header("Bullet Settings")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 3f;

    private Rigidbody2D rb;
    private EnemyHealth targetEnemy;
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

        targetEnemy = assignedEnemy;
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

        EnemyHealth hitEnemy = other.GetComponentInParent<EnemyHealth>();

        if (hitEnemy == null)
            return;

        // Only damage the enemy assigned to this skill.
        if (hitEnemy != targetEnemy)
            return;

        int damage = Mathf.Max(1, Mathf.RoundToInt(
            hitEnemy.MaxHealth / 6f
        ));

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
