using System.Collections.Generic;
using DeadZone.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace DeadZone.Enemies
{
    public sealed class ZombieSpawner : MonoBehaviour
    {
        [SerializeField] EnemyHealth zombiePrefab;
        [SerializeField] EnemyData zombieData;
        [SerializeField] float flankDistance = 7f;
        [SerializeField] float spawnInterval = 2.5f;
        [SerializeField] int maxAlive = 5;
        [Tooltip("Total zombies this level will spawn. 0 disables continuous spawns.")]
        [SerializeField] int totalSpawns = 18;
        [Tooltip("Continuous spawns start once the player passes this x.")]
        [SerializeField] float spawnStartX;
        [Tooltip("Flank spawns never go past this x (keep it a few units before the exit).")]
        [SerializeField] float maxSpawnX = 290f;
        [Tooltip("Zombie types this level cycles through, in order. Empty falls back to the single prefab.")]
        [SerializeField] EnemyHealth[] variants;
        [Tooltip("Optional accessible points. Empty falls back to spawning at the player's flanks.")]
        [SerializeField] Transform[] spawnPoints;
        [Tooltip("Max distance from the player for points on the preferred side; spawns alternate left and right.")]
        [SerializeField] float spawnRange = 14f;
        [Tooltip("Zombies left farther than this from the player are moved near it instead of being chased back.")]
        [SerializeField] float relocateDistance = 24f;
        [Tooltip("Layers that block a spawn point (walls, covers).")]
        [SerializeField] LayerMask solidMask;
        [Tooltip("Layers that count as floor under a spawn point.")]
        [SerializeField] LayerMask groundMask;

        const float MinSpawnX = 2f;

        ObjectPool<EnemyHealth> pool;
        ObjectPool<EnemyHealth>[] variantPools;
        EnemyData[] variantData;
        System.Collections.Generic.Dictionary<EnemyHealth, ObjectPool<EnemyHealth>> owners;
        readonly List<EnemyHealth> relocations = new List<EnemyHealth>();
        int aliveCount;
        int spawnedCount;
        float nextSpawnTime;
        float nextRelocateTime;

        public int PendingSpawns => Mathf.Max(0, totalSpawns - spawnedCount);
        public bool HasFinishedSpawning => totalSpawns <= 0 || spawnedCount >= totalSpawns;
        public int SpawnedCount => spawnedCount;

        void Awake()
        {
            maxAlive = Mathf.Max(1, maxAlive);
            totalSpawns = Mathf.Max(0, totalSpawns);
            int capacity = Mathf.Max(4, maxAlive + 2);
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
            nextSpawnTime = Time.time;
        }

        void Update()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) RelocateDistantZombies(player.transform);

            if (HasFinishedSpawning) return;
            if (zombiePrefab == null && (variants == null || variants.Length == 0)) return;
            if (Time.time < nextSpawnTime) return;

            nextSpawnTime = Time.time + Mathf.Max(0.2f, spawnInterval);

            if (player == null || player.transform.position.x < spawnStartX) return;
            if (aliveCount >= maxAlive) return;

            // A failed attempt must not use up the spawn quota, or a crowded patch makes
            // the level run out of zombies and the locked exit can never open.
            Vector3 position;
            if (!TryGetSpawnPosition(player.transform, out position)) return;

            if (!SpawnOne(spawnedCount, position)) return;

            aliveCount++;
            spawnedCount++;
        }

        void RelocateDistantZombies(Transform player)
        {
            if (Time.time < nextRelocateTime) return;
            nextRelocateTime = Time.time + 0.5f;

            relocations.Clear();
            foreach (KeyValuePair<EnemyHealth, ObjectPool<EnemyHealth>> pair in owners)
            {
                EnemyHealth zombie = pair.Key;
                if (zombie == null || zombie.IsDead || !zombie.gameObject.activeInHierarchy) continue;
                if (Mathf.Abs(zombie.transform.position.x - player.position.x) <= relocateDistance) continue;
                relocations.Add(zombie);
            }

            foreach (EnemyHealth zombie in relocations)
            {
                Vector3 position;
                if (!TryGetSpawnPosition(player, out position)) continue;
                zombie.Relocate(position);
            }
        }

        bool TryGetSpawnPosition(Transform player, out Vector3 position)
        {
            position = Vector3.zero;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                bool preferRight = spawnedCount % 2 == 0;
                Vector3 best = Vector3.zero;
                float bestDistance = float.MaxValue;
                bool found = false;

                // Pick the nearest valid point on the preferred side, never a far one.
                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    Transform point = spawnPoints[i];
                    if (point == null) continue;
                    float dx = point.position.x - player.position.x;
                    if (Mathf.Abs(dx) < 5f || Mathf.Abs(dx) > spawnRange) continue;
                    if ((dx > 0f) != preferRight) continue;
                    if (!IsSpawnClear(point.position)) continue;
                    if (Mathf.Abs(dx) >= bestDistance) continue;

                    best = point.position;
                    bestDistance = Mathf.Abs(dx);
                    found = true;
                }

                if (found)
                {
                    position = best;
                    return true;
                }
            }

            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 flank = FlankPosition(player, spawnedCount + attempt);
                if (!IsSpawnClear(flank)) continue;
                position = flank;
                return true;
            }

            return false;
        }

        bool IsSpawnClear(Vector3 position)
        {
            if (solidMask.value != 0 && Physics2D.OverlapPoint(position, solidMask) != null) return false;
            if (groundMask.value != 0
                && Physics2D.Raycast(position + Vector3.up * 0.5f, Vector2.down, 1.5f, groundMask).collider == null)
                return false;
            return true;
        }

        bool SpawnOne(int variantIndex, Vector3 position)
        {
            EnemyHealth zombie = null;
            ObjectPool<EnemyHealth> source = null;
            EnemyData data = zombieData;

            if (variantPools != null && variantPools.Length > 0)
            {
                int index = variantIndex % variantPools.Length;
                if (variantPools[index] != null)
                {
                    zombie = variantPools[index].Get();
                    if (variantData[index] != null) data = variantData[index];
                    source = variantPools[index];
                }
            }

            if (zombie == null)
            {
                zombie = pool.Get();
                source = pool;
            }

            if (zombie == null || source == null) return false;
            if (data == null)
            {
                source.Release(zombie);
                return false;
            }

            owners[zombie] = source;
            zombie.transform.position = position;
            zombie.Initialize(data, this);
            return true;
        }

        Vector3 FlankPosition(Transform player, int index)
        {
            int step = index % 4;
            float side = (index / 4) % 2 == 0 ? 1f : -1f;
            float distance = flankDistance + step * 1.5f;
            return new Vector3(Mathf.Clamp(player.position.x + side * distance, MinSpawnX, maxSpawnX), 0.2f, 0f);
        }

        public void OnZombieDied(EnemyHealth zombie)
        {
            aliveCount = Mathf.Max(0, aliveCount - 1);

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
            if (prefab == null) return null;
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
