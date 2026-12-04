using System.Collections;
using System.Reflection;
using DeadZone.Combat;
using DeadZone.Data;
using DeadZone.Enemies;
using DeadZone.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DeadZone.Tests
{
    public sealed class FixRegressionTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void Ammo_FiniteStartingWeapon_UsesFallback()
        {
            var root = new GameObject("AmmoTest");
            root.SetActive(false);
            var input = root.AddComponent<PlayerInputReader>();
            var shooter = root.AddComponent<PlayerShooter>();
            var pool = new GameObject("Pool").AddComponent<ProjectilePool>();
            Set(shooter, "input", input);
            root.SetActive(true);

            var shotgun = ScriptableObject.CreateInstance<WeaponData>();
            shotgun.infiniteAmmo = false;
            shotgun.startingAmmo = 30;
            var pistol = ScriptableObject.CreateInstance<WeaponData>();
            pistol.infiniteAmmo = true;

            try
            {
                Set(shooter, "weapon", shotgun);
                Set(shooter, "startingWeapon", shotgun);
                Set(shooter, "fallbackWeapon", pistol);
                Set(shooter, "pool", pool);
                Set(shooter, "currentAmmo", 0);

                Invoke(shooter, "TryFire");

                Assert.AreSame(pistol, shooter.CurrentWeapon, "a finite starting weapon must switch to the fallback, not refill itself");
                Assert.AreEqual(-1, shooter.CurrentAmmo);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(pool.gameObject);
                Object.DestroyImmediate(shotgun);
                Object.DestroyImmediate(pistol);
            }
        }

        [Test]
        public void Ammo_InfiniteStartingWeapon_ReturnsToStartingWeapon()
        {
            var root = new GameObject("AmmoTest");
            root.SetActive(false);
            var input = root.AddComponent<PlayerInputReader>();
            var shooter = root.AddComponent<PlayerShooter>();
            var pool = new GameObject("Pool").AddComponent<ProjectilePool>();
            Set(shooter, "input", input);
            root.SetActive(true);

            var pistol = ScriptableObject.CreateInstance<WeaponData>();
            pistol.infiniteAmmo = true;
            var shotgun = ScriptableObject.CreateInstance<WeaponData>();
            shotgun.infiniteAmmo = false;
            shotgun.startingAmmo = 30;

            try
            {
                Set(shooter, "weapon", shotgun);
                Set(shooter, "startingWeapon", pistol);
                Set(shooter, "fallbackWeapon", shotgun);
                Set(shooter, "pool", pool);
                Set(shooter, "currentAmmo", 0);

                Invoke(shooter, "TryFire");

                Assert.AreSame(pistol, shooter.CurrentWeapon, "an infinite starting weapon is the preferred fallback");
                Assert.AreEqual(-1, shooter.CurrentAmmo);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(pool.gameObject);
                Object.DestroyImmediate(pistol);
                Object.DestroyImmediate(shotgun);
            }
        }

        [UnityTest]
        public IEnumerator FireZone_GrowsTowardsThrowDirection()
        {
            var left = new GameObject("FireLeft");
            left.transform.position = new Vector3(5f, 0f, 0f);
            left.AddComponent<SpriteRenderer>();
            var leftZone = left.AddComponent<FireZone>();

            var right = new GameObject("FireRight");
            right.transform.position = new Vector3(5f, 0f, 0f);
            right.AddComponent<SpriteRenderer>();
            var rightZone = right.AddComponent<FireZone>();

            try
            {
                Configure(leftZone, -1f);
                Configure(rightZone, 1f);

                yield return null;

                Assert.Less(left.transform.position.x, 5f, "a molotov thrown left must burn to the left");
                Assert.Greater(right.transform.position.x, 5f, "a molotov thrown right must burn to the right");
            }
            finally
            {
                Object.DestroyImmediate(left);
                Object.DestroyImmediate(right);
            }
        }

        [UnityTest]
        public IEnumerator AcidProjectile_SecondTrigger_DoesNotDamageAgain()
        {
            var target = new GameObject("AcidTarget");
            var targetCollider = target.AddComponent<BoxCollider2D>();
            var counter = target.AddComponent<DamageCounter>();

            var projectileGo = new GameObject("Acid");
            projectileGo.AddComponent<Rigidbody2D>();
            projectileGo.AddComponent<CircleCollider2D>();
            var projectile = projectileGo.AddComponent<EnemyAcidProjectile>();
            Set(projectile, "hitMask", (LayerMask)1);

            try
            {
                Invoke(projectile, "OnTriggerEnter2D", targetCollider);
                Invoke(projectile, "OnTriggerEnter2D", targetCollider);
                yield return null;

                Assert.AreEqual(1, counter.Hits, "one blob must damage one target once");
            }
            finally
            {
                Object.DestroyImmediate(target);
                if (projectileGo != null) Object.DestroyImmediate(projectileGo);
            }
        }

        static void Configure(FireZone zone, float direction)
        {
            MethodInfo method = typeof(FireZone).GetMethod("Configure", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "FireZone.Configure is missing");
            Assert.AreEqual(6, method.GetParameters().Length, "FireZone.Configure must take a direction");
            method.Invoke(zone, new object[] { 2f, 10f, 2.5f, 0.8f, 0.3f, direction });
        }

        static void Set(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, Private);
            Assert.IsNotNull(field, target.GetType().Name + " is missing field " + name);
            field.SetValue(target, value);
        }

        static object Invoke(object target, string name, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(name, Private);
            Assert.IsNotNull(method, target.GetType().Name + " is missing method " + name);
            return method.Invoke(target, args);
        }
    }
}
