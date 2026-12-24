using _Project.Scripts.Combat;
using UnityEngine;

namespace _Project.Scripts.Config
{
    public sealed class ConfigAssetResolver
    {
        private readonly ConfigAssetCatalog catalog;

        public ConfigAssetResolver(ConfigAssetCatalog catalog)
        {
            this.catalog = catalog;
        }

        public static ConfigAssetResolver LoadDefault()
        {
            return new ConfigAssetResolver(Resources.Load<ConfigAssetCatalog>(ConfigPaths.AssetCatalogResourcePath));
        }

        public bool TryResolveVisual(WeaponDefinition weapon, out GameObject prefab)
        {
            return TryResolveWeaponAsset(weapon, weapon?.visualKey, "visual", out prefab);
        }

        public bool TryResolveProjectile(WeaponDefinition weapon, out GameObject prefab)
        {
            return TryResolveWeaponAsset(weapon, weapon?.projectileKey, "projectile", out prefab);
        }

        public bool TryResolveHitVfx(WeaponDefinition weapon, out GameObject prefab)
        {
            return TryResolveWeaponAsset(weapon, weapon?.hitVfxKey, "hitVfx", out prefab);
        }

        public bool TryResolveItemIcon(ItemDefinition item, out Sprite icon)
        {
            icon = null;
            if (catalog == null || item == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(item.iconKey))
            {
                return catalog.TryGet(item.iconKey, out icon);
            }

            return catalog.TryGet("item.default.icon", out icon);
        }

        private bool TryResolveWeaponAsset(WeaponDefinition weapon, string explicitKey, string category,
            out GameObject prefab)
        {
            prefab = null;
            if (catalog == null || weapon == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(explicitKey))
            {
                return catalog.TryGet(explicitKey, out prefab);
            }

            if (!weapon.TryGetAttackType(out AttackType attackType))
            {
                return false;
            }

            string typeKey = $"weapon.{attackType.ToString().ToLowerInvariant()}.{category}.default";
            if (catalog.TryGet(typeKey, out prefab))
            {
                return true;
            }

            return catalog.TryGet($"weapon.default.{category}", out prefab);
        }
    }
}
