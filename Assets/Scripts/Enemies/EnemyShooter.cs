using UnityEngine;
using Unity.Netcode;

public class EnemyShooter : NetworkBehaviour
{
    [Header("Shooting")]
    [SerializeField] private float fireInterval = 1.5f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float horizontalRange = 3f;

    [Header("References")]
    [SerializeField] private ProjectilePool projectilePool;
    [SerializeField] private BoxCollider2D arenaBounds;

    [Header("Fire Dragon - X Pattern")]
    [SerializeField] private float xPatternAngle = 45f;

    [Header("Wind Dragon - Spiral Pattern")]
    [SerializeField] private float windFireInterval = 0.3f;
    [SerializeField] private float spiralRotationStep = 18f;

    [Header("Earth Dragon - Spread Pattern")]
    [SerializeField] private int spreadBulletCount = 5;
    [SerializeField] private float spreadAngle = 60f;

    [Header("Water Dragon - Circular Pattern")]
    [SerializeField] private int circularBulletCount = 12;

    private Transform target;
    private ulong targetClientId;
    private float fireTimer;
    private Vector3 startingPosition;
    private int moveDirection = 1;

    private float spiralAngle;

    private DragonController dragonController;

    public void SetTargetClient(ulong clientId)
    {
        targetClientId = clientId;
    }

    public void SetProjectilePool(ProjectilePool pool)
    {
        projectilePool = pool;
    }

    public void SetArenaBounds(BoxCollider2D bounds)
    {
        arenaBounds = bounds;
    }

    public override void OnNetworkSpawn()
    {
        dragonController = GetComponent<DragonController>();

        if (!IsServer)
            return;

        startingPosition = transform.position;
        fireTimer = fireInterval;
        spiralAngle = 0f;

        FindTarget();
    }

    private void FindTarget()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(
            targetClientId, out NetworkClient client))
        {
            if (client.PlayerObject != null)
                target = client.PlayerObject.transform;
        }
    }

    private void Update()
    {
        if (!IsServer)
            return;

        if (target == null)
            FindTarget();

        MoveSideToSide();

        if (target == null || projectilePool == null || arenaBounds == null)
            return;

        float currentFireInterval =
            dragonController != null &&
            dragonController.CurrentDragonType == DragonType.WindDragon
                ? windFireInterval
                : fireInterval;

        fireTimer -= Time.deltaTime;

        if (fireTimer <= 0f)
        {
            Shoot();
            fireTimer = currentFireInterval;
        }
    }

    private void MoveSideToSide()
    {
        transform.position += Vector3.right *
            moveDirection * moveSpeed * Time.deltaTime;

        float distanceFromStart =
            transform.position.x - startingPosition.x;

        if (distanceFromStart >= horizontalRange)
            moveDirection = -1;
        else if (distanceFromStart <= -horizontalRange)
            moveDirection = 1;
    }

    private void Shoot()
    {
        if (dragonController == null)
            dragonController = GetComponent<DragonController>();

        if (dragonController == null)
            return;

        switch (dragonController.CurrentDragonType)
        {
            case DragonType.FireDragon:
                ShootXPattern();
                break;

            case DragonType.WindDragon:
                ShootSpiralPattern();
                break;

            case DragonType.EarthDragon:
                ShootEarthPattern();
                break;

            case DragonType.WaterDragon:
                ShootCircularPattern();
                break;
        }
    }

    // FIRE - X PATTERN
    private void ShootXPattern()
    {
        Vector2 targetDirection =
            ((Vector2)target.position - (Vector2)transform.position).normalized;

        float baseAngle = Mathf.Atan2(
            targetDirection.y,
            targetDirection.x
        ) * Mathf.Rad2Deg;

        float[] angles = { -45f, 45f, 135f, 225f };

        foreach (float angle in angles)
        {
            ShootAtAngle(baseAngle + angle);
        }
    }

    // WIND - SPIRAL PATTERN
    private void ShootSpiralPattern()
    {
        // Fire two opposing bullets whose angles rotate over time.
        ShootAtAngle(spiralAngle);
        ShootAtAngle(spiralAngle + 180f);

        spiralAngle += spiralRotationStep;

        if (spiralAngle >= 360f)
            spiralAngle -= 360f;
    }

    // EARTH - X + CROSS PATTERN
    private void ShootEarthPattern()
    {
        float[] angles =
        {
        0f, 45f, 90f, 135f,
        180f, 225f, 270f, 315f
    };

        foreach (float angle in angles)
        {
            ShootAtAngle(angle);
        }
    }


    // WATER - CIRCULAR PATTERN
    private void ShootCircularPattern()
    {
        if (circularBulletCount <= 0)
            return;

        float angleStep = 360f / circularBulletCount;

        for (int i = 0; i < circularBulletCount; i++)
        {
            ShootAtAngle(angleStep * i);
        }
    }

    // COMMON BULLET FIRING METHOD
    private void ShootAtAngle(float angle)
    {
        Vector2 direction = new Vector2(
            Mathf.Cos(angle * Mathf.Deg2Rad),
            Mathf.Sin(angle * Mathf.Deg2Rad)
        );

        projectilePool.GetProjectile(
            transform.position,
            direction,
            targetClientId,
            arenaBounds
        );
    }
}