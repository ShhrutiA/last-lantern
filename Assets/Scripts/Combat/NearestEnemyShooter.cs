using UnityEngine;

public class NearestEnemyShooter : AutoWeaponBase
{
    [Header("Targeting & Projectile")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform fireOrigin;
    [SerializeField] private float searchRadius = 18f;

    protected override bool TryFire()
    {
        if (projectilePrefab == null)
        {
            return false;
        }

        Transform target = FindNearestEnemy();
        if (target == null)
        {
            return false;
        }

        Vector3 spawnPos = fireOrigin != null ? fireOrigin.position : transform.position;
        Vector2 dir = (target.position - spawnPos);
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector2.right;
        }

        Sfx.Play(Sfx.Kind.Shoot, 0.35f);
        Projectile proj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        proj.Initialize(dir, damage);
        return true;
    }

    private Transform FindNearestEnemy()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, searchRadius);
        Transform bestTarget = null;
        float bestDistSqr = float.MaxValue;

        for (int i = 0; i < colliders.Length; i++)
        {
            if (!colliders[i].CompareTag("Enemy"))
            {
                continue;
            }

            float distSqr = (colliders[i].transform.position - transform.position).sqrMagnitude;
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                bestTarget = colliders[i].transform;
            }
        }

        return bestTarget;
    }
}
