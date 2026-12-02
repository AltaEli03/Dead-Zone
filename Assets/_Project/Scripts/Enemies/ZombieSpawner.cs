using DeadZone.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace DeadZone.Enemies
{
    public sealed class ZombieSpawner : MonoBehaviour
    {
        [SerializeField] EnemyHealth zombiePrefab;
        [SerializeField] EnemyData zombieData;
        [SerializeField] float flankDistance = 9f;
        [SerializeField] float continuousInterval = 4f;
        [SerializeField] int continuousMaxAlive = 3;
        [Tooltip("Continuous spawns start once the player passes this x, so the tutorial stays calm.")]
        [SerializeField] float continuousStartX = 12f;
        [Tooltip("Zombie types this level cycles through, in order. Empty falls back to the single prefab.")]
        [SerializeField] EnemyHealth[] variants;

        const float MinSpawnX = 2f;
        const float MaxSpawnX = 290f;

        ObjectPool<EnemyHealth> pool;
        ObjectPool<EnemyHealth>[] variantPools;
        EnemyData[] variantData;
        System.Collections.Generic.Dictionary<EnemyHealth, ObjectPool<EnemyHealth>> owners;
        int continuousAlive;
        int continuousIndex;
        float nextContinuousTime;

        void Awake()
        {
            int capacity = Mathf.Max(4, continuousMaxAlive + 2);
            pool = new ObjectPool<EnemyHealth>(CreateZombie, OnGet, OnRelease, DestroyZombie, true, capacity, capacity);
            owners = new System.Collections.Generic.Dictionary<EnemyHealth, ObjectPool<EnemyHealth>>();

            int count = variants != null ? variants.Length : 0;
            variantPools = new ObjectPool<EnemyHealth>[count];
            variantData = new EnemyData[count];
            for (int i = 0; i < count; i++)
            {
                EnemyHealth prefab = variants[i];
                if (prefab == null) continue;
                variantData[i] = prefab.Data;
                variantPools[i] = new ObjectPool<EnemyHealth>(() => CreateZombie(prefab), OnGet, OnRelease, DestroyZombie, true, capacity, capacity);
            }
        }

        void Start()
        {
            nextContinuousTime = Time.time + continuousInterval;
        }

        void Update()
        {
            if (Time.time < nextContinuousTime) return;
            nextContinuousTime = Time.time + continuousInterval;

            GameObject player = GameObject.FindWithTag("Player");
            if (player == null || player.transform.position.x < continuousStartX) return;
            if (continuousAlive >= continuousMaxAlive) return;

            int index = continuousIndex++;
            SpawnOne(index, FlankPosition(index));
            continuousAlive++;
        }

        void SpawnOne(int variantIndex, Vector3 position)
        {
            EnemyHealth zombie = null;
            EnemyData data = zombieData;

            if (variantPools != null && variantPools.Length > 0)
            {
                int index = variantIndex % variantPools.Length;
                if (variantPools[index] != null)
                {
                    zombie = variantPools[index].Get();
                    if (variantData[index] != null) data = variantData[index];
                    owners[zombie] = variantPools[index];
                }
            }

            if (zombie == null)
            {
                zombie = pool.Get();
                owners[zombie] = pool;
            }

            zombie.transform.position = position;
            zombie.Initialize(data, this);
        }

        Vector3 FlankPosition(int index)
        {
            GameObject player = GameObject.FindWithTag("Player");
            float center = player != null ? player.transform.position.x : transform.position.x;
            float side = index % 2 == 0 ? 1f : -1f;
            return new Vector3(Mathf.Clamp(center + side * flankDistance, MinSpawnX, MaxSpawnX), 0.2f, 0f);
        }

        public void OnZombieDied(EnemyHealth zombie)
        {
            continuousAlive = Mathf.Max(0, continuousAlive - 1);

            ObjectPool<EnemyHealth> source;
            if (owners != null && owners.TryGetValue(zombie, out source))
            {
                owners.Remove(zombie);
                source.Release(zombie);
            }
            else pool.Release(zombie);
        }

        EnemyHealth CreateZombie()
        {
            return CreateZombie(zombiePrefab);
        }

        EnemyHealth CreateZombie(EnemyHealth prefab)
        {
            EnemyHealth zombie = Instantiate(prefab);
            zombie.gameObject.SetActive(false);
            return zombie;
        }

        void OnGet(EnemyHealth zombie)
        {
            zombie.gameObject.SetActive(true);
        }

        void OnRelease(EnemyHealth zombie)
        {
            zombie.gameObject.SetActive(false);
        }

        void DestroyZombie(EnemyHealth zombie)
        {
            if (zombie != null) Destroy(zombie.gameObject);
        }
    }
}
