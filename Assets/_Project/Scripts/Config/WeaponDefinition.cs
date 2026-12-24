using System;
using _Project.Scripts.Combat;

namespace _Project.Scripts.Config
{
    [Serializable]
    public class WeaponDefinition : IConfigDefinition
    {
        public string id;
        /// <summary>Localization key (not localized text).</summary>
        public string displayName;
        public string attackType;
        public float minRange;
        public float maxRange;
        public float damage;
        public float attackCooldown;
        public bool usesProjectile;
        public float projectileSpeed;
        public float projectileHitRadius;

        public string visualKey;
        public string projectileKey;
        public string hitVfxKey;

        public string Id => id;
        public string DisplayNameKey => displayName;

        public bool TryGetAttackType(out AttackType result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(attackType))
            {
                return false;
            }

            string candidate = attackType.Trim();
            if (candidate.IndexOf(',') >= 0 || int.TryParse(candidate, out _))
            {
                return false;
            }

            if (!Enum.TryParse(candidate, true, out AttackType parsed) ||
                !Enum.IsDefined(typeof(AttackType), parsed))
            {
                return false;
            }

            result = parsed;
            return true;
        }
    }
}
