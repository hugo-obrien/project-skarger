using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Combat;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class ConfigAssetResolverTests
    {
        private ConfigAssetCatalog catalog;
        private GameObject defaultProjectile;
        private GameObject explicitProjectile;
        private GameObject defaultHitVfx;
        private GameObject weaponVisual;
        private Sprite defaultIcon;
        private Sprite explicitIcon;
        private Texture2D iconTexture;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<ConfigAssetCatalog>();
            defaultProjectile = new GameObject("DefaultProjectile");
            explicitProjectile = new GameObject("ExplicitProjectile");
            defaultHitVfx = new GameObject("DefaultHitVfx");
            weaponVisual = new GameObject("WeaponVisual");

            iconTexture = new Texture2D(2, 2);
            defaultIcon = Sprite.Create(iconTexture, new Rect(0, 0, 2, 2), Vector2.zero);
            explicitIcon = Sprite.Create(iconTexture, new Rect(0, 0, 2, 2), Vector2.zero);

            catalog.AddOrUpdateEntry("weapon.ranged.projectile.default", defaultProjectile);
            catalog.AddOrUpdateEntry("weapon.spell.projectile.default", defaultProjectile);
            catalog.AddOrUpdateEntry("weapon.default.projectile", defaultProjectile);
            catalog.AddOrUpdateEntry("weapon.ranged.hitVfx.default", defaultHitVfx);
            catalog.AddOrUpdateEntry("weapon.bow.visual", weaponVisual);
            catalog.AddOrUpdateEntry("weapon.special.projectile", explicitProjectile);
            catalog.AddOrUpdateEntry("item.default.icon", defaultIcon);
            catalog.AddOrUpdateEntry("item.special.icon", explicitIcon);
        }

        [TearDown]
        public void TearDown()
        {
            DestroyObject(catalog);
            DestroyObject(defaultProjectile);
            DestroyObject(explicitProjectile);
            DestroyObject(defaultHitVfx);
            DestroyObject(weaponVisual);
            DestroyObject(defaultIcon);
            DestroyObject(explicitIcon);
            DestroyObject(iconTexture);
        }

        [Test]
        public void Projectile_EmptyKey_FallsBackToAttackTypeDefault()
        {
            var weapon = new WeaponDefinition { id = "bow", attackType = "Ranged" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.AreSame(defaultProjectile, prefab);
        }

        [Test]
        public void Projectile_SpellEmptyKey_FallsBackToSpellDefault()
        {
            var weapon = new WeaponDefinition { id = "fireball", attackType = "Spell" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.AreSame(defaultProjectile, prefab);
        }

        [Test]
        public void Projectile_MeleeEmptyKey_FallsBackToGlobalDefault()
        {
            var weapon = new WeaponDefinition { id = "dagger", attackType = "Melee" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.AreSame(defaultProjectile, prefab);
        }

        [Test]
        public void Projectile_ExplicitKeyMissing_DoesNotFallBackToDefault()
        {
            var weapon = new WeaponDefinition
            {
                id = "bow",
                attackType = "Ranged",
                projectileKey = "missing.key"
            };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsFalse(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.IsNull(prefab);
        }

        [Test]
        public void Projectile_ExplicitKey_OverridesDefault()
        {
            var weapon = new WeaponDefinition { id = "special", attackType = "Ranged", projectileKey = "weapon.special.projectile" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.AreSame(explicitProjectile, prefab);
        }

        [Test]
        public void HitVfx_EmptyKey_FallsBackToAttackTypeDefault()
        {
            var weapon = new WeaponDefinition { id = "bow", attackType = "Ranged" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveHitVfx(weapon, out GameObject prefab));
            Assert.AreSame(defaultHitVfx, prefab);
        }

        [Test]
        public void Visual_ExplicitKey_ResolvesVisualPrefab()
        {
            var weapon = new WeaponDefinition { id = "bow", attackType = "Ranged", visualKey = "weapon.bow.visual" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveVisual(weapon, out GameObject prefab));
            Assert.AreSame(weaponVisual, prefab);
        }

        [Test]
        public void Projectile_UnknownKey_ReturnsFalse()
        {
            var weapon = new WeaponDefinition { id = "unknown", attackType = "Melee", projectileKey = "missing.key" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsFalse(resolver.TryResolveProjectile(weapon, out GameObject prefab));
            Assert.IsNull(prefab);
        }

        [Test]
        public void ItemIcon_EmptyKey_FallsBackToDefault()
        {
            var item = new ItemDefinition { id = "potion", iconKey = "" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveItemIcon(item, out Sprite icon));
            Assert.AreSame(defaultIcon, icon);
        }

        [Test]
        public void ItemIcon_ExplicitKey_OverridesDefault()
        {
            var item = new ItemDefinition { id = "special", iconKey = "item.special.icon" };
            var resolver = new ConfigAssetResolver(catalog);

            Assert.IsTrue(resolver.TryResolveItemIcon(item, out Sprite icon));
            Assert.AreSame(explicitIcon, icon);
        }

        [Test]
        public void AddOrUpdateEntry_ReplacesExistingAsset()
        {
            catalog.AddOrUpdateEntry("weapon.ranged.projectile.default", explicitProjectile);

            Assert.IsTrue(catalog.TryGet<GameObject>("weapon.ranged.projectile.default", out GameObject prefab));
            Assert.AreSame(explicitProjectile, prefab);
        }

        [Test]
        public void TryGet_WrongAssetType_ReturnsFalse()
        {
            Assert.IsFalse(catalog.TryGet<Sprite>("weapon.bow.visual", out Sprite icon));
            Assert.IsNull(icon);
        }

        [Test]
        public void DefaultCatalogResource_IsAvailableAndResolvesDefaultProjectile()
        {
            ConfigAssetCatalog defaultCatalog =
                Resources.Load<ConfigAssetCatalog>(ConfigPaths.AssetCatalogResourcePath);
            Assert.IsNotNull(defaultCatalog);

            var resolver = new ConfigAssetResolver(defaultCatalog);
            var bow = new WeaponDefinition { id = "bow", attackType = "Ranged" };
            Assert.IsTrue(resolver.TryResolveProjectile(bow, out GameObject prefab));
            Assert.IsNotNull(prefab);
        }

        private static void DestroyObject(Object target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
