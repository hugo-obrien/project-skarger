using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;
using _Project.Scripts.Units;
using _Project.Scripts.Units.Components;
using _Project.Scripts.Units.Stats;

namespace ProjectSkarger.Tests.EditMode
{
    public class UnitEquipmentStatsTests
    {
        private GameObject go;
        private Unit unit;
        private UnitHealth health;
        private UnitEquipment equipment;

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                go = null;
            }
        }

        [Test]
        public void EquipAndUnequip_RecalculatesUnitStatsAndHealthWithoutAccumulation()
        {
            CreateUnitWithEquipment();
            Assert.AreEqual(100f, unit.Stats.maxHealth);
            Assert.AreEqual(50f, health.CurrentHealth);

            Item armor = CreateItem("leather_armor", "Armor");
            Item vigor = CreateItem("ring_of_vigor", "Ring");
            Item swift1 = CreateItem("ring_of_swiftness", "Ring");
            Item swift2 = CreateItem("ring_of_swiftness", "Ring");

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));
            Assert.AreEqual(120f, unit.Stats.maxHealth);
            Assert.AreEqual(120f, health.MaxHealth);
            Assert.AreEqual(60f, health.CurrentHealth, 0.001f);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring1, vigor, out _));
            Assert.AreEqual(130f, unit.Stats.maxHealth);
            Assert.AreEqual(65f, health.CurrentHealth, 0.001f);

            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Ring1, out _));
            Assert.AreEqual(120f, unit.Stats.maxHealth);
            Assert.AreEqual(60f, health.CurrentHealth, 0.001f);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring1, swift1, out _));
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring2, swift2, out _));
            Assert.AreEqual(3f, unit.Stats.walkSpeed, 0.001f);
            Assert.AreEqual(4f, unit.Stats.runSpeed, 0.001f);

            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Armor, out _));
            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Ring1, out _));
            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Ring2, out _));
            Assert.AreEqual(100f, unit.Stats.maxHealth);
            Assert.AreEqual(2f, unit.Stats.walkSpeed);
            Assert.AreEqual(3f, unit.Stats.runSpeed);
            Assert.AreEqual(50f, health.CurrentHealth, 0.001f);

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));
                Assert.AreEqual(120f, unit.Stats.maxHealth);
                Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Armor, out _));
                Assert.AreEqual(100f, unit.Stats.maxHealth);
                Assert.AreEqual(50f, health.CurrentHealth, 0.001f);
            }
        }

        [Test]
        public void DeadUnit_CannotChangeEquipment()
        {
            CreateUnitWithEquipment();
            health.TakeDamage(1000f);
            Assert.IsTrue(unit.IsDead);

            Item armor = CreateItem("leather_armor", "Armor");
            equipment.Changed += () => Assert.Fail("Changed should not fire for a dead unit");

            Assert.IsFalse(equipment.CanEquip(EquipmentSlotType.Armor, armor));
            Assert.IsFalse(equipment.TryEquip(EquipmentSlotType.Armor, armor, out _));
            Assert.IsFalse(equipment.TryUnequip(EquipmentSlotType.Armor, out _));
            Assert.IsNull(equipment.Get(EquipmentSlotType.Armor));
            Assert.AreEqual(100f, unit.Stats.maxHealth);
        }

        private void CreateUnitWithEquipment()
        {
            go = new GameObject("UnitEquipmentStatsTest");
            unit = go.AddComponent<Unit>();
            health = go.GetComponent<UnitHealth>();

            typeof(Unit).GetField("stats", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(unit, new UnitStats
                {
                    maxHealth = 100f,
                    walkSpeed = 2f,
                    runSpeed = 3f,
                    acceleration = 10f,
                    turnSpeed = 5f
                });
            typeof(Unit).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(unit, null);

            health.Heal(100f);
            health.TakeDamage(50f);

            equipment = go.AddComponent<UnitEquipment>();
        }

        private static Item CreateItem(string id, string equipSlot)
        {
            return new Item(new ItemDefinition
            {
                id = id,
                displayName = $"item.{id}.name",
                equipSlot = equipSlot,
                itemType = equipSlot,
                stackable = false,
                maxStack = 1
            });
        }
    }
}
