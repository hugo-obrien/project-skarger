using System;
using _Project.Scripts.Config;
using UnityEngine;

namespace _Project.Scripts.Combat
{
    public static class WeaponProfileFactory
    {
        public static WeaponProfile Create(WeaponDefinition definition, ConfigAssetResolver resolver,
            WeaponProfile fallback)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            WeaponProfile fallbackProfile = fallback ?? new WeaponProfile();
            Projectile resolvedProjectile = fallbackProfile.projectilePrefab;

            if (resolver != null &&
                resolver.TryResolveProjectile(definition, out GameObject projectileObject) &&
                projectileObject != null)
            {
                Projectile projectile = projectileObject.GetComponent<Projectile>();
                if (projectile != null)
                {
                    resolvedProjectile = projectile;
                }
            }

            GameObject hitEffectPrefab = fallbackProfile.hitEffectPrefab;
            if (resolver != null &&
                resolver.TryResolveHitVfx(definition, out GameObject hitEffect) &&
                hitEffect != null)
            {
                hitEffectPrefab = hitEffect;
            }

            return new WeaponProfile
            {
                minRange = definition.minRange,
                maxRange = definition.maxRange,
                damage = definition.damage,
                attackCooldown = definition.attackCooldown,
                usesProjectile = definition.usesProjectile,
                projectileSpeed = definition.projectileSpeed,
                projectileHitRadius = definition.projectileHitRadius,
                projectilePrefab = resolvedProjectile,
                hitEffectPrefab = hitEffectPrefab,
                hitEffectLifetime = fallbackProfile.hitEffectLifetime
            };
        }
    }
}
