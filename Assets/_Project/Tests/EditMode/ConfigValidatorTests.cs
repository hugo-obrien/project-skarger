using System.Collections.Generic;
using NUnit.Framework;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Units.Stats;

namespace ProjectSkarger.Tests.EditMode
{
    public class ConfigValidatorTests
    {
        [TestCase("", ItemEquipSlot.None, true)]
        [TestCase("none", ItemEquipSlot.None, true)]
        [TestCase("Weapon", ItemEquipSlot.Weapon, true)]
        [TestCase("armor", ItemEquipSlot.Armor, true)]
        [TestCase("Ring", ItemEquipSlot.Ring, true)]
        [TestCase("Helmet", ItemEquipSlot.None, false)]
        [TestCase("1", ItemEquipSlot.None, false)]
        [TestCase("Weapon,Armor", ItemEquipSlot.None, false)]
        public void ItemDefinition_TryGetEquipSlot_ReturnsExpected(string value, ItemEquipSlot expected, bool success)
        {
            var definition = new ItemDefinition { equipSlot = value };

            bool result = definition.TryGetEquipSlot(out ItemEquipSlot actual);

            Assert.AreEqual(success, result);
            if (success)
            {
                Assert.AreEqual(expected, actual);
            }
        }

        [TestCase("MaxHealth", StatType.MaxHealth, true)]
        [TestCase("maxhealth", StatType.MaxHealth, true)]
        [TestCase("WalkSpeed", StatType.WalkSpeed, true)]
        [TestCase("", StatType.MaxHealth, false)]
        [TestCase("0", StatType.MaxHealth, false)]
        [TestCase("MaxHealth,WalkSpeed", StatType.MaxHealth, false)]
        [TestCase("Unknown", StatType.MaxHealth, false)]
        public void ItemModifierDefinition_TryGetStat_ReturnsExpected(string value, StatType expected, bool success)
        {
            var definition = new ItemModifierDefinition { stat = value };

            bool result = definition.TryGetStat(out StatType actual);

            Assert.AreEqual(success, result);
            if (success)
            {
                Assert.AreEqual(expected, actual);
            }
        }

        [Test]
        public void ValidateItem_InvalidEquipSlot_DoesNotReportWeaponIdMismatch()
        {
            var definition = new ItemDefinition
            {
                id = "bad_slot",
                displayName = "item.bad_slot.name",
                weight = 1f,
                stackable = false,
                maxStack = 1,
                itemType = "Weapon",
                equipSlot = "Helmet",
                weaponId = "sword"
            };
            var weapons = new DefinitionRegistry<WeaponDefinition>();
            weapons.Register(new WeaponDefinition { id = "sword" });
            var errors = new List<ConfigValidationError>();

            ConfigValidator.ValidateItem(definition, "items.csv", 2, errors, weapons);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual("equipSlot", errors[0].Field);
        }

        [Test]
        public void ValidateItem_StackableEquippable_ReportsStackableField()
        {
            var definition = new ItemDefinition
            {
                id = "armor",
                displayName = "item.armor.name",
                weight = 1f,
                stackable = true,
                maxStack = 1,
                itemType = "Armor",
                equipSlot = "Armor"
            };
            var errors = new List<ConfigValidationError>();

            ConfigValidator.ValidateItem(definition, "items.csv", 2, errors, new DefinitionRegistry<WeaponDefinition>());

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual("stackable", errors[0].Field);
        }

        [Test]
        public void ValidateItemModifier_UnknownItemAndStat_ReportsBothErrors()
        {
            var definition = new ItemModifierDefinition { itemId = "missing", stat = "Unknown", value = 1f };
            var errors = new List<ConfigValidationError>();

            ConfigValidator.ValidateItemModifier(definition, "item_modifiers.csv", 2, new ConfigDatabase(), errors);

            Assert.AreEqual(2, errors.Count);
            Assert.AreEqual("itemId", errors[0].Field);
            Assert.AreEqual("stat", errors[1].Field);
        }
        [TestCase("dagger", true)]
        [TestCase("health_potion", true)]
        [TestCase("item.v2-beta", true)]
        [TestCase("Dagger", false)]
        [TestCase("", false)]
        [TestCase(" bad", false)]
        [TestCase("_bad", false)]
        [TestCase(".bad", false)]
        [TestCase("bad id", false)]
        [TestCase("bad/id", false)]
        public void IsValidId_ReturnsExpected(string id, bool expected)
        {
            Assert.AreEqual(expected, ConfigValidator.IsValidId(id));
        }
    }
}
