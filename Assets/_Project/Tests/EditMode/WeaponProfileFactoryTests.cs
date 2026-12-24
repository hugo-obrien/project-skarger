using System;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Combat;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class WeaponProfileFactoryTests
    {
        private ConfigAssetCatalog catalog;
        private GameObject projectilePrefab;
        private GameObject hitVfxPrefab;
        private GameObject fallbackProjectileObject;
        private GameObject fallbackHitVfx;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<ConfigAssetCatalog>();
            projectilePrefab = new GameObject("ProjectilePrefab");
            projectilePrefab.AddComponent<Projectile>();
            hitVfxPrefab = new GameObject("HitVfxPrefab");
            fallbackProjectileObject = new GameObject("FallbackProjectile");
            fallbackHitVfx = new GameObject("FallbackHitVfx");
            catalog.AddOrUpdateEntry("weapon.ranged.projectile.default", projectilePrefab);
            catalog.AddOrUpdateEntry("weapon.ranged.hitVfx.default", hitVfxPrefab);
        }

        [TearDown]
        public void TearDown()
        {
            DestroyObject(catalog);
            DestroyObject(projectilePrefab);
            DestroyObject(hitVfxPrefab);
            DestroyObject(fallbackProjectileObject);
            DestroyObject(fallbackHitVfx);
        }

        [Test]
        public void Create_MapsDefinitionFieldsAndResolvedAssets()
        {
            var definition = new WeaponDefinition
            {
                id = "bow",
                attackType = "Ranged",
                minRange = 3f,
                maxRange = 20f,
                damage = 7f,
                attackCooldown = 1.5f,
                usesProjectile = true,
                projectileSpeed = 25f,
                projectileHitRadius = 0.75f
            };
            var fallback = new WeaponProfile
            {
                projectilePrefab = fallbackProjectileObject.AddComponent<Projectile>(),
                hitEffectPrefab = fallbackHitVfx,
                hitEffectLifetime = 4f
            };
            var resolver = new ConfigAssetResolver(catalog);

            WeaponProfile profile = WeaponProfileFactory.Create(definition, resolver, fallback);

            Assert.AreEqual(3f, profile.minRange);
            Assert.AreEqual(20f, profile.maxRange);
            Assert.AreEqual(7f, profile.damage);
            Assert.AreEqual(1.5f, profile.attackCooldown);
            Assert.IsTrue(profile.usesProjectile);
            Assert.AreEqual(25f, profile.projectileSpeed);
            Assert.AreEqual(0.75f, profile.projectileHitRadius);
            Assert.AreSame(projectilePrefab.GetComponent<Projectile>(), profile.projectilePrefab);
            Assert.AreSame(hitVfxPrefab, profile.hitEffectPrefab);
            Assert.AreEqual(4f, profile.hitEffectLifetime);
        }

        [Test]
        public void Create_UnresolvedAssets_FallsBackToFallbackProfile()
        {
            var definition = new WeaponDefinition
            {
                id = "unknown",
                attackType = "Ranged",
                minRange = 1f,
                maxRange = 5f,
                damage = 1f,
                attackCooldown = 1f,
                usesProjectile = true
            };
            var fallbackProjectile = fallbackProjectileObject.AddComponent<Projectile>();
            var fallback = new WeaponProfile
            {
                projectilePrefab = fallbackProjectile,
                hitEffectPrefab = fallbackHitVfx,
                hitEffectLifetime = 2.5f
            };
            var resolver = new ConfigAssetResolver(null);

            WeaponProfile profile = WeaponProfileFactory.Create(definition, resolver, fallback);

            Assert.AreSame(fallbackProjectile, profile.projectilePrefab);
            Assert.AreSame(fallbackHitVfx, profile.hitEffectPrefab);
            Assert.AreEqual(2.5f, profile.hitEffectLifetime);
        }

        [Test]
        public void Create_ResolvedGameObjectWithoutProjectileComponent_FallsBackToFallbackProjectile()
        {
            GameObject nonProjectile = new GameObject("NoProjectileComponent");
            try
            {
                catalog.AddOrUpdateEntry("weapon.special.projectile", nonProjectile);
                var definition = new WeaponDefinition
                {
                    id = "special",
                    attackType = "Ranged",
                    projectileKey = "weapon.special.projectile",
                    hitVfxKey = "missing.key",
                    attackCooldown = 1f,
                    damage = 1f
                };
                Projectile fallbackProjectile = fallbackProjectileObject.AddComponent<Projectile>();
                var fallback = new WeaponProfile
                {
                    projectilePrefab = fallbackProjectile,
                    hitEffectPrefab = fallbackHitVfx,
                    hitEffectLifetime = 3f
                };
                var resolver = new ConfigAssetResolver(catalog);

                WeaponProfile profile = WeaponProfileFactory.Create(definition, resolver, fallback);

                Assert.AreSame(fallbackProjectile, profile.projectilePrefab);
                Assert.AreSame(fallbackHitVfx, profile.hitEffectPrefab);
            }
            finally
            {
                DestroyObject(nonProjectile);
            }
        }

        [Test]
        public void Create_NullResolverAndFallback_UsesDefaultProfileFields()
        {
            var definition = new WeaponDefinition
            {
                id = "melee",
                attackType = "Melee",
                minRange = 0f,
                maxRange = 2f,
                damage = 5f,
                attackCooldown = 1f
            };

            WeaponProfile profile = WeaponProfileFactory.Create(definition, null, null);

            Assert.AreEqual(2f, profile.maxRange);
            Assert.AreEqual(5f, profile.damage);
            Assert.IsNull(profile.projectilePrefab);
            Assert.IsNull(profile.hitEffectPrefab);
        }

        [Test]
        public void Create_NullDefinition_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                WeaponProfileFactory.Create(null, null, new WeaponProfile()));
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (target != null)
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
