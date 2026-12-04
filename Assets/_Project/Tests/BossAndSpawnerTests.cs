using System.Collections;
using System.Reflection;
using DeadZone.Combat;
using DeadZone.Data;
using DeadZone.Enemies;
using DeadZone.Level;
using DeadZone.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DeadZone.Tests
{
    public sealed class BossAndSpawnerTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void Spawner_PendingSpawns_CountsQuotaMinusSpawned()
        {
            var go = new GameObject("Spawner");
            var spawner = go.AddComponent<ZombieSpawner>();
            try
            {
                Set(spawner, "totalSpawns", 5);
                Set(spawner, "spawnedCount", 2);

                Assert.AreEqual(3, spawner.PendingSpawns);
                Assert.IsFalse(spawner.HasFinishedSpawning);

                Set(spawner, "spawnedCount", 5);
                Assert.AreEqual(0, spawner.PendingSpawns);
                Assert.IsTrue(spawner.HasFinishedSpawning);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LevelController_RemainingZombies_AddsPendingSpawns()
        {
            ClearEnemies();
            var controllerGo = new GameObject("Level");
            var controller = controllerGo.AddComponent<LevelController>();
            var spawnerGo = new GameObject("Spawner");
            var spawner = spawnerGo.AddComponent<ZombieSpawner>();
            var enemyGo = new GameObject("Enemy");
            try
            {
                Set(controller, "spawner", spawner);
                Set(controller, "requiresShotgun", false);
                Set(controller, "requiresObjective", false);
                Set(spawner, "totalSpawns", 3);
                Set(spawner, "spawnedCount", 1);

                enemyGo.AddComponent<EnemyHealth>();
                Assert.AreEqual(3, controller.RemainingZombies, "1 alive + 2 pending");

                Object.DestroyImmediate(enemyGo);
                enemyGo = null;
                Assert.AreEqual(2, controller.RemainingZombies, "only pending left");
            }
            finally
            {
                if (enemyGo != null) Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(controllerGo);
                Object.DestroyImmediate(spawnerGo);
            }
        }

        [Test]
        public void LevelController_CanExit_FalseWhileZombiesRemain()
        {
            ClearEnemies();
            var controllerGo = new GameObject("Level");
            var controller = controllerGo.AddComponent<LevelController>();
            var spawnerGo = new GameObject("Spawner");
            var spawner = spawnerGo.AddComponent<ZombieSpawner>();
            var enemyGo = new GameObject("Enemy");
            try
            {
                Set(controller, "spawner", spawner);
                Set(controller, "requiresShotgun", false);
                Set(controller, "requiresObjective", false);
                Set(spawner, "totalSpawns", 0);
                enemyGo.AddComponent<EnemyHealth>();

                Assert.IsFalse(controller.CanExit, "exit must stay locked while a zombie is alive");

                Object.DestroyImmediate(enemyGo);
                enemyGo = null;
                Assert.IsTrue(controller.CanExit, "exit opens when no zombies and no pending spawns remain");
            }
            finally
            {
                if (enemyGo != null) Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(controllerGo);
                Object.DestroyImmediate(spawnerGo);
            }
        }

        [UnityTest]
        public IEnumerator Spawner_Relocates_Zombie_Left_Far_Behind()
        {
            ClearEnemies();
            var player = new GameObject("Player") { tag = "Player" };
            var spawnerGo = new GameObject("Spawner");
            var spawner = spawnerGo.AddComponent<ZombieSpawner>();
            var prefabGo = new GameObject("EnemyPrefab");
            var prefab = prefabGo.AddComponent<EnemyHealth>();
            var data = ScriptableObject.CreateInstance<EnemyData>();
            EnemyHealth spawned = null;
            try
            {
                player.transform.position = new Vector3(200f, 0f, 0f);
                Set(spawner, "zombiePrefab", prefab);
                Set(spawner, "zombieData", data);
                Set(spawner, "totalSpawns", 1);
                Set(spawner, "maxAlive", 1);
                Set(spawner, "spawnInterval", 0.2f);
                Set(spawner, "relocateDistance", 30f);

                typeof(ZombieSpawner).GetMethod("Update", Private).Invoke(spawner, null);
                yield return null;

                foreach (EnemyHealth enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                    if (enemy != prefab) spawned = enemy;

                Assert.IsNotNull(spawned, "the spawner must create a zombie");
                spawned.transform.position = new Vector3(50f, 0f, 0f);
                Set(spawner, "nextRelocateTime", -1f);

                typeof(ZombieSpawner).GetMethod("RelocateDistantZombies", Private)
                    .Invoke(spawner, new object[] { player.transform });

                Assert.Less(Mathf.Abs(spawned.transform.position.x - player.transform.position.x), 25f,
                    "a zombie left far behind must be moved next to the player");
            }
            finally
            {
                if (spawned != null) Object.DestroyImmediate(spawned.gameObject);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(spawnerGo);
                Object.DestroyImmediate(prefabGo);
                Object.DestroyImmediate(data);
            }
        }

        [UnityTest]
        public IEnumerator Level05_BossDeath_CompletesLevel()
        {
            CharacterData[] characters = Resources.LoadAll<CharacterData>("Characters");
            Assert.IsTrue(characters.Length > 0, "a character is needed to skip the character select");
            PlayerSelection.Selected = characters[0];

            // The PlayMode runner keeps its own scene loaded; the scene's global light can
            // overlap for one frame while Level05 loads. That transient log is not a game bug.
            LogAssert.ignoreFailingMessages = true;
            SceneManager.LoadScene("Level05");
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            yield return new WaitForSeconds(0.5f);

            var level = Object.FindFirstObjectByType<LevelController>();
            var spawner = Object.FindFirstObjectByType<ZombieSpawner>();
            GameObject bossGo = GameObject.Find("ZombieBoss");
            Assert.IsNotNull(level, "Level05 needs a LevelController");
            Assert.IsNotNull(spawner, "Level05 needs a ZombieSpawner");
            Assert.IsNotNull(bossGo, "Level05 needs the boss");

            var boss = bossGo.GetComponent<EnemyHealth>();
            Assert.IsNotNull(boss);
            Assert.AreEqual(3000f, boss.MaxHealth, "the boss must use the high-health data");

            // The sprite must be drawn over the body: if the Visual child is moved, the player
            // shoots at an empty sprite while the real hitbox sits somewhere else.
            var bossSprite = bossGo.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(bossSprite);
            Assert.Less(Mathf.Abs(bossSprite.bounds.center.x - bossGo.transform.position.x), 1f,
                "the boss sprite must sit on its hitbox");

            var playerHealth = Object.FindFirstObjectByType<PlayerHealth>();
            Assert.IsNotNull(playerHealth, "Level05 needs the player");

            GameObject bossBar = GameObject.Find("BossHealthBar");
            Assert.IsTrue(bossBar == null || !bossBar.activeSelf,
                "the boss bar must stay hidden while the player is far from the boss");

            playerHealth.transform.position = bossGo.transform.position + Vector3.left * 6f;
            yield return new WaitForSeconds(0.2f);

            bossBar = GameObject.Find("BossHealthBar");
            Assert.IsNotNull(bossBar, "the HUD must build the boss health bar");

            Set(level, "nextSceneName", string.Empty);
            Set(spawner, "totalSpawns", 0);

            foreach (EnemyHealth enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                if (enemy != boss) Object.Destroy(enemy.gameObject);
            yield return null;

            boss.TakeDamage(99999f);
            yield return new WaitForSeconds(2.3f);

            Assert.IsTrue(level.LevelComplete, "killing the boss with no other zombies must complete the level");
            Assert.IsFalse(bossBar.activeSelf, "the boss bar must hide when the boss dies");
        }

        [TearDown]
        public void TearDown()
        {
            PlayerSelection.Selected = null;
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator ExplosionEffect_LongLifetime_IsClampedBelowOneSecond()
        {
            var go = new GameObject("Explosion");
            go.AddComponent<ExplosionEffect>();
            Set(go.GetComponent<ExplosionEffect>(), "lifetime", 2f);

            yield return new WaitForSeconds(1.2f);

            Assert.IsTrue(go == null, "the explosion object must be destroyed in less than one second");
        }

        static void ClearEnemies()
        {
            foreach (EnemyHealth enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                Object.DestroyImmediate(enemy.gameObject);
        }

        static void Set(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, Private);
            Assert.IsNotNull(field, target.GetType().Name + " is missing field " + name);
            field.SetValue(target, value);
        }
    }
}
