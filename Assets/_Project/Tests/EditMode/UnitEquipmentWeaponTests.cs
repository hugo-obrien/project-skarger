using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Combat;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;
using _Project.Scripts.Units;
using _Project.Scripts.Units.Components;
using _Project.Scripts.Units.State;
using _Project.Scripts.Units.Stats;

namespace ProjectSkarger.Tests.EditMode
{
    public class UnitEquipmentWeaponTests
    {
        private GameObject go;
        private GameObject targetGo;
        private Unit unit;
        private Unit targetUnit;
        private UnitCombat combat;
        private UnitEquipment equipment;

        [SetUp]
        public void SetUp()
        {
            GameConfig.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                go = null;
            }

            if (targetGo != null)
            {
                Object.DestroyImmediate(targetGo);
                targetGo = null;
            }

            GameConfig.Reset();
        }

        [Test]
        public void EquippingWeapon_ChangesCombatWeaponProviderAndUnequipRestoresFallback()
        {
            CreateUnitWithEquipment();
            EquipmentWeaponProvider provider = GetCombatWeaponProvider(combat);
            Assert.IsNotNull(provider);
            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);

            Item swordItem = CreateWeaponItem("iron_sword", "iron_sword");
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, swordItem, out _));
            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreEqual(12f, provider.MeleeProfile.damage, 0.001f);
            Assert.AreEqual(1.2f, provider.MeleeProfile.attackCooldown, 0.001f);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, CreateWeaponItem("short_bow", "bow"), out _));
            Assert.AreEqual(AttackType.Ranged, provider.CurrentAttackType);
            Assert.AreEqual(4f, provider.RangedProfile.damage, 0.001f);
            Assert.AreEqual(20f, provider.RangedProfile.maxRange, 0.001f);

            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Weapon, out _));
            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreEqual(1f, provider.MeleeProfile.attackCooldown, 0.001f);
        }

        [Test]
        public void EquippingUnknownWeapon_FallsBackToDefaultProvider()
        {
            CreateUnitWithEquipment();
            EquipmentWeaponProvider provider = GetCombatWeaponProvider(combat);

            Item broken = new Item(new ItemDefinition
            {
                id = "broken_sword",
                displayName = "item.broken_sword.name",
                equipSlot = "Weapon",
                itemType = "Weapon",
                stackable = false,
                maxStack = 1,
                weaponId = "missing_weapon"
            });
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,
                "UnitEquipment.ApplyWeaponFromEquipment(): Cannot resolve weapon profile for item 'broken_sword' (weaponId 'missing_weapon').");

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, broken, out _));
            Assert.AreEqual(AttackType.Melee, provider.CurrentAttackType);
            Assert.AreEqual(1f, provider.MeleeProfile.attackCooldown, 0.001f);
        }

        [Test]
        public void ChangingWeaponDuringAttack_RestartsStateWithNewProfileAndIgnoresArmorChange()
        {
            CreateUnitWithEquipment();
            CreateTargetUnit();

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, CreateWeaponItem("iron_sword", "iron_sword"), out _));
            combat.Attack(targetUnit, force: false);
            Assert.IsTrue(combat.IsActive);
            UnitStateMachine stateMachine = GetStateMachine(combat);
            Assert.IsInstanceOf<UnitMeleeAttackState>(stateMachine.CurrentState);
            object meleeState = stateMachine.CurrentState;

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, CreateWeaponItem("short_bow", "bow"), out _));
            Assert.IsInstanceOf<UnitRangedAttackState>(stateMachine.CurrentState);
            Assert.AreNotSame(meleeState, stateMachine.CurrentState);
            object rangedState = stateMachine.CurrentState;

            Item armor = new Item(new ItemDefinition
            {
                id = "leather_armor",
                displayName = "item.leather_armor.name",
                equipSlot = "Armor",
                itemType = "Armor",
                stackable = false,
                maxStack = 1
            });
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));
            Assert.AreSame(rangedState, stateMachine.CurrentState);
        }

        private void CreateTargetUnit()
        {
            targetGo = new GameObject("TargetUnit");
            targetUnit = targetGo.AddComponent<Unit>();
            typeof(Unit).GetField("stats", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(targetUnit, new UnitStats { maxHealth = 100f });
            typeof(Unit).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(targetUnit, null);
        }

        private void CreateUnitWithEquipment()
        {
            go = new GameObject("UnitEquipmentWeaponTest");
            unit = go.AddComponent<Unit>();
            combat = go.GetComponent<UnitCombat>();
            var defaultProvider = go.AddComponent<DefaultWeaponProvider>();
            defaultProvider.SetDefaultAttackType(AttackType.Melee);

            typeof(Unit).GetField("stats", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(unit, new UnitStats { maxHealth = 100f });
            typeof(Unit).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(unit, null);
            typeof(UnitCombat).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(combat, null);

            equipment = go.AddComponent<UnitEquipment>();
            typeof(UnitEquipment).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(equipment, null);
        }

        private static EquipmentWeaponProvider GetCombatWeaponProvider(UnitCombat unitCombat)
        {
            FieldInfo field = typeof(UnitCombat).GetField("weaponProvider",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(unitCombat) as EquipmentWeaponProvider;
        }

        private static UnitStateMachine GetStateMachine(UnitCombat unitCombat)
        {
            FieldInfo field = typeof(UnitCombat).GetField("stateMachine",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(unitCombat) as UnitStateMachine;
        }

        private static Item CreateWeaponItem(string itemId, string weaponId)
        {
            return new Item(new ItemDefinition
            {
                id = itemId,
                displayName = $"item.{itemId}.name",
                equipSlot = "Weapon",
                itemType = "Weapon",
                stackable = false,
                maxStack = 1,
                weaponId = weaponId
            });
        }
    }
}
