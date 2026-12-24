using System;
using NUnit.Framework;
using _Project.Scripts.Combat;

namespace ProjectSkarger.Tests.EditMode
{
    public class EquipmentWeaponProviderTests
    {
        [Test]
        public void WithoutWeapon_UsesFallbackProfilesAndAttackType()
        {
            var fallback = new FakeWeaponProvider();
            var provider = new EquipmentWeaponProvider(fallback);

            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreSame(fallback.MeleeProfile, provider.MeleeProfile);
            Assert.AreSame(fallback.RangedProfile, provider.RangedProfile);
            Assert.AreSame(fallback.SpellProfile, provider.SpellProfile);
        }

        [Test]
        public void SetWeapon_OverridesOnlyMatchingProfileAndAttackType()
        {
            var fallback = new FakeWeaponProvider();
            var provider = new EquipmentWeaponProvider(fallback);
            var rangedProfile = new WeaponProfile { damage = 99f };

            provider.SetWeapon(rangedProfile, AttackType.Ranged);

            Assert.AreEqual(AttackType.Ranged, provider.CurrentAttackType);
            Assert.AreSame(rangedProfile, provider.RangedProfile);
            Assert.AreSame(fallback.MeleeProfile, provider.MeleeProfile);
            Assert.AreSame(fallback.SpellProfile, provider.SpellProfile);

            var spellProfile = new WeaponProfile { damage = 55f };
            provider.SetWeapon(spellProfile, AttackType.Spell);
            Assert.AreEqual(AttackType.Spell, provider.CurrentAttackType);
            Assert.AreSame(spellProfile, provider.SpellProfile);
            Assert.AreSame(fallback.RangedProfile, provider.RangedProfile);
        }

        [Test]
        public void ClearWeapon_RestoresFallback()
        {
            var fallback = new FakeWeaponProvider();
            var provider = new EquipmentWeaponProvider(fallback);
            provider.SetWeapon(new WeaponProfile(), AttackType.Ranged);

            provider.ClearWeapon();

            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreSame(fallback.RangedProfile, provider.RangedProfile);
            Assert.AreSame(fallback.MeleeProfile, provider.MeleeProfile);
        }

        [Test]
        public void SetWeaponNull_RestoresFallback()
        {
            var fallback = new FakeWeaponProvider();
            var provider = new EquipmentWeaponProvider(fallback);
            provider.SetWeapon(new WeaponProfile(), AttackType.Ranged);

            provider.SetWeapon(null, AttackType.Ranged);

            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreSame(fallback.RangedProfile, provider.RangedProfile);
            Assert.AreSame(fallback.SpellProfile, provider.SpellProfile);
        }

        [Test]
        public void Constructor_NullFallback_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new EquipmentWeaponProvider(null));
        }

        private sealed class FakeWeaponProvider : IWeaponProvider
        {
            public WeaponProfile MeleeProfile { get; } = new WeaponProfile { damage = 1f };
            public WeaponProfile RangedProfile { get; } = new WeaponProfile { damage = 2f };
            public WeaponProfile SpellProfile { get; } = new WeaponProfile { damage = 3f };
            public AttackType CurrentAttackType => AttackType.Melee;
        }
    }
}
