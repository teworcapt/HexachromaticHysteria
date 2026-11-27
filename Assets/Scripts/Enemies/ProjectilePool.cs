
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ProjectilePool : MonoBehaviour
{
    [Header("Pool Settings")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private int initialSize = 50;

    private readonly Queue<EnemyProjectile> available =
        new Queue<EnemyProjectile>();

    private void Awake()
    {
        for (int i = 0; i < initialSize; i++)
            CreateProjectile();
    }

    private EnemyProjectile CreateProjectile()
    {
        EnemyProjectile projectile = Instantiate(
            projectilePrefab,
            transform.position,
            Quaternion.identity,
            transform
        );

        projectile.gameObject.SetActive(false);
        available.Enqueue(projectile);

        return projectile;
    }

    public void GetProjectile(
        Vector2 position,
        Vector2 direction,
        ulong targetClientId)
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
            return;

        if (projectilePrefab == null)
        {
            Debug.LogError("[ProjectilePool] Projectile Prefab is not assigned!", this);
            return;
        }

        EnemyProjectile projectile = null;

        while (available.Count > 0 && projectile == null)
        {
            EnemyProjectile candidate = available.Dequeue();

            if (candidate == null)
                continue;

            NetworkObject candidateNetObj =
                candidate.GetComponent<NetworkObject>();

            if (candidateNetObj == null)
                continue;

            if (!candidateNetObj.IsSpawned)
                projectile = candidate;
        }

        if (projectile == null)
            projectile = CreateProjectile();

        NetworkObject netObj = projectile.GetComponent<NetworkObject>();

        if (netObj == null)
        {
            Debug.LogError(
                "[ProjectilePool] Bullet prefab is missing NetworkObject!",
                projectile.gameObject
            );
            return;
        }

        projectile.transform.position = position;
        projectile.gameObject.SetActive(true);

        projectile.Launch(direction, this, targetClientId);

        if (!netObj.IsSpawned)
            netObj.Spawn(true);
    }

    public void ReturnProjectile(EnemyProjectile projectile)
    {
        if (projectile == null ||
            NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
            return;

        NetworkObject netObj = projectile.GetComponent<NetworkObject>();

        if (netObj != null && netObj.IsSpawned)
            netObj.Despawn(false);

        projectile.gameObject.SetActive(false);
        available.Enqueue(projectile);
    }
}
