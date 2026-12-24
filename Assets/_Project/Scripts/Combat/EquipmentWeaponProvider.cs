using System;

namespace _Project.Scripts.Combat
{
    public sealed class EquipmentWeaponProvider : IWeaponProvider
    {
        private readonly IWeaponProvider fallback;
        private WeaponProfile activeProfile;
        private AttackType? activeAttackType;

        public EquipmentWeaponProvider(IWeaponProvider fallback)
        {
            this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        }

        public WeaponProfile MeleeProfile =>
            activeProfile != null && activeAttackType == AttackType.Melee
                ? activeProfile
                : fallback.MeleeProfile;

        public WeaponProfile RangedProfile =>
            activeProfile != null && activeAttackType == AttackType.Ranged
                ? activeProfile
                : fallback.RangedProfile;

        public WeaponProfile SpellProfile =>
            activeProfile != null && activeAttackType == AttackType.Spell
                ? activeProfile
                : fallback.SpellProfile;

        public AttackType CurrentAttackType =>
            activeProfile != null && activeAttackType.HasValue
                ? activeAttackType.Value
                : fallback.CurrentAttackType;

        public void SetWeapon(WeaponProfile profile, AttackType attackType)
        {
            activeProfile = profile;
            activeAttackType = profile != null ? attackType : (AttackType?) null;
        }

        public void ClearWeapon()
        {
            activeProfile = null;
            activeAttackType = null;
        }
    }
}
