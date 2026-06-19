using UnityEngine;

namespace CuteGoreShooter
{
    public class ProjectilePool : MonoBehaviour
    {
        public PoolManager poolManager;
        public string defaultPlayerKey = "PlayerBullet";
        public string defaultEnemyKey = "EnemyBullet";
        public string defaultBossKey = "BossProjectile";

        private void Awake()
        {
            if (poolManager == null)
            {
                poolManager = GetComponent<PoolManager>();
            }
        }

        public GameObject Spawn(ProjectileOwner owner, Vector3 position, Quaternion rotation)
        {
            string key = owner == ProjectileOwner.Player
                ? defaultPlayerKey
                : owner == ProjectileOwner.Boss ? defaultBossKey : defaultEnemyKey;
            return PoolManager.Instance != null ? PoolManager.Instance.Spawn(key, position, rotation) : null;
        }
    }
}
