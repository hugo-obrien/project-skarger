using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;
using _Project.Scripts.Units.Components;
using _Project.Scripts.Units.Stats;

namespace ProjectSkarger.Tests.EditMode
{
    public class EquipmentEffectsTests
    {
        private Item armorItem;
        private Item ring;
        private Item plain;

        [SetUp]
        public void SetUp()
        {
            armorItem = new Item(new ItemDefinition { id = "armor" });
            ring = new Item(new ItemDefinition { id = "ring" });
            plain = new Item(new ItemDefinition { id = "plain" });
        }

        [Test]
        public void GetAllModifiers_SumsAcrossEquippedItemsAndSkipsItemsWithoutModifiers()
        {
            var database = new ConfigDatabase();
            database.ItemModifiers.Add("armor", new StatModifier(StatType.MaxHealth, 20));
            database.ItemModifiers.Add("ring", new StatModifier(StatType.WalkSpeed, 0.5f));
            database.ItemModifiers.Add("ring", new StatModifier(StatType.RunSpeed, 0.5f));
            database.ItemModifiers.Add("ring", new StatModifier(StatType.MaxHealth, 10));
            database.ItemModifiers.Add("armor", new StatModifier(StatType.MaxHealth, 5));

            IReadOnlyDictionary<StatType, float> sums =
                EquipmentEffects.GetAllModifiers(new List<Item> { armorItem, ring, plain }, database);

            Assert.AreEqual(35f, sums[StatType.MaxHealth]);
            Assert.AreEqual(0.5f, sums[StatType.WalkSpeed]);
            Assert.AreEqual(0.5f, sums[StatType.RunSpeed]);
            Assert.AreEqual(0f, EquipmentEffects.Sum(new List<Item> { plain }, database, StatType.MaxHealth));
            Assert.IsEmpty(EquipmentEffects.GetAllModifiers(null, database));
            Assert.IsEmpty(EquipmentEffects.GetAllModifiers(new List<Item> { armorItem }, null));
            Assert.AreEqual(0f, EquipmentEffects.Sum(new List<Item> { armorItem }, database, StatType.WalkSpeed));

            var secondRing = new Item(new ItemDefinition { id = "ring" });
            float sumWithTwoRings = EquipmentEffects.Sum(
                new List<Item> { ring, secondRing }, database, StatType.WalkSpeed);
            Assert.AreEqual(1f, sumWithTwoRings);
        }

        [Test]
        public void TwoRingsWithSameId_StackModifiers()
        {
            var database = new ConfigDatabase();
            database.ItemModifiers.Add("ring_of_swiftness", new StatModifier(StatType.WalkSpeed, 0.5f));
            var firstRing = new Item(new ItemDefinition { id = "ring_of_swiftness" });
            var secondRing = new Item(new ItemDefinition { id = "ring_of_swiftness" });

            float sum = EquipmentEffects.Sum(
                new List<Item> { firstRing, secondRing }, database, StatType.WalkSpeed);

            Assert.AreEqual(1f, sum);
        }

        [Test]
        public void StatsBaseline_NullStats_ReturnsDefault()
        {
            StatsBaseline baseline = StatsBaseline.Capture(null);

            Assert.AreEqual(0f, baseline.maxHealth);
            Assert.AreEqual(0f, baseline.walkSpeed);
            Assert.AreEqual(0f, baseline.runSpeed);
            Assert.AreEqual(0f, baseline.acceleration);
            Assert.AreEqual(0f, baseline.turnSpeed);
        }

        [Test]
        public void Apply_NullTargetOrSums_IsSafe()
        {
            var stats = new UnitStats { maxHealth = 100f, walkSpeed = 2f, runSpeed = 3f };
            StatsBaseline baseline = StatsBaseline.Capture(stats);

            Assert.DoesNotThrow(() => EquipmentEffects.Apply(null, baseline, null));
            Assert.DoesNotThrow(() => EquipmentEffects.Apply(stats, baseline, null));
            Assert.AreEqual(100f, stats.maxHealth);
            Assert.AreEqual(2f, stats.walkSpeed);
        }

        [Test]
        public void Apply_NegativeModifiersAboveMinimum_DecreaseWithoutAccumulation()
        {
            var stats = new UnitStats { maxHealth = 100f, walkSpeed = 2f, runSpeed = 3f, acceleration = 10f, turnSpeed = 5f };
            StatsBaseline baseline = StatsBaseline.Capture(stats);
            var sums = new Dictionary<StatType, float>
            {
                { StatType.MaxHealth, -30f },
                { StatType.WalkSpeed, -0.5f },
                { StatType.RunSpeed, -1f },
                { StatType.Acceleration, -5f },
                { StatType.TurnSpeed, -2f }
            };

            for (int i = 0; i < 5; i++)
            {
                EquipmentEffects.Apply(stats, baseline, sums);
                Assert.AreEqual(70f, stats.maxHealth);
                Assert.AreEqual(1.5f, stats.walkSpeed);
                Assert.AreEqual(2f, stats.runSpeed);
                Assert.AreEqual(5f, stats.acceleration);
                Assert.AreEqual(3f, stats.turnSpeed);
            }

            EquipmentEffects.Apply(stats, baseline, new Dictionary<StatType, float>());
            Assert.AreEqual(100f, stats.maxHealth);
            Assert.AreEqual(2f, stats.walkSpeed);
            Assert.AreEqual(3f, stats.runSpeed);
            Assert.AreEqual(10f, stats.acceleration);
            Assert.AreEqual(5f, stats.turnSpeed);
        }

        [Test]
        public void Apply_AddsModifiersToBaselineAndDoesNotAccumulate()
        {
            var stats = new UnitStats
            {
                maxHealth = 100f,
                walkSpeed = 2f,
                runSpeed = 3f,
                acceleration = 10f,
                turnSpeed = 5f
            };
            StatsBaseline baseline = StatsBaseline.Capture(stats);
            var sums = new Dictionary<StatType, float>
            {
                { StatType.MaxHealth, 20f },
                { StatType.WalkSpeed, 0.5f },
                { StatType.RunSpeed, 0.5f },
                { StatType.TurnSpeed, 1f }
            };

            EquipmentEffects.Apply(stats, baseline, sums);
            Assert.AreEqual(120f, stats.maxHealth);
            Assert.AreEqual(2.5f, stats.walkSpeed);
            Assert.AreEqual(3.5f, stats.runSpeed);
            Assert.AreEqual(10f, stats.acceleration);
            Assert.AreEqual(6f, stats.turnSpeed);

            EquipmentEffects.Apply(stats, baseline, sums);
            Assert.AreEqual(120f, stats.maxHealth);
            Assert.AreEqual(2.5f, stats.walkSpeed);
            Assert.AreEqual(3.5f, stats.runSpeed);
            Assert.AreEqual(10f, stats.acceleration);
            Assert.AreEqual(6f, stats.turnSpeed);

            EquipmentEffects.Apply(stats, baseline, new Dictionary<StatType, float>());
            Assert.AreEqual(100f, stats.maxHealth);
            Assert.AreEqual(2f, stats.walkSpeed);
            Assert.AreEqual(3f, stats.runSpeed);
            Assert.AreEqual(10f, stats.acceleration);
            Assert.AreEqual(5f, stats.turnSpeed);
        }

        [Test]
        public void Apply_ClampsValuesToUnitStatsMinimums()
        {
            var stats = new UnitStats
            {
                maxHealth = 1f,
                walkSpeed = 0.05f,
                runSpeed = 0.05f,
                acceleration = 0f,
                turnSpeed = 0f
            };
            StatsBaseline baseline = StatsBaseline.Capture(stats);
            var sums = new Dictionary<StatType, float>
            {
                { StatType.MaxHealth, -100f },
                { StatType.WalkSpeed, -100f },
                { StatType.RunSpeed, -100f },
                { StatType.Acceleration, -100f },
                { StatType.TurnSpeed, -100f }
            };

            EquipmentEffects.Apply(stats, baseline, sums);

            Assert.AreEqual(EquipmentEffects.MinMaxHealth, stats.maxHealth);
            Assert.AreEqual(EquipmentEffects.MinSpeed, stats.walkSpeed);
            Assert.AreEqual(EquipmentEffects.MinSpeed, stats.runSpeed);
            Assert.AreEqual(0f, stats.acceleration);
            Assert.AreEqual(0f, stats.turnSpeed);
        }

        [Test]
        public void UnitHealth_InitializePreservesHealthRatio()
        {
            var go = new GameObject("HealthTest");
            try
            {
                UnitHealth health = go.AddComponent<UnitHealth>();
                health.Initialize(100f);
                health.Heal(100f);
                health.TakeDamage(50f);
                Assert.AreEqual(50f, health.CurrentHealth);

                health.Initialize(110f);
                Assert.AreEqual(110f, health.MaxHealth);
                Assert.AreEqual(55f, health.CurrentHealth);

                health.Initialize(100f);
                Assert.AreEqual(50f, health.CurrentHealth);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
