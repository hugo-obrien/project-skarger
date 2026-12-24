using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class ConfigLoaderTests
    {
        private string tempRoot;

        [SetUp]
        public void SetUp()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "SkargerConfigTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }

        [Test]
        public void LoadFromDirectory_ValidWeaponsAndItems_LoadsDatabase()
        {
            WriteFile("Weapons/sword.json", ValidWeaponJson("sword", "weapon.sword.name", "Melee", 0, 2, 10, 1));
            WriteFile("Tables/items.csv",
                "id,displayName,weight,stackable,maxStack,itemType,iconKey\n" +
                "potion,item.potion.name,0.5,true,10,Consumable,\n");

            ConfigDatabase database = ConfigLoader.LoadFromDirectory(tempRoot);

            Assert.AreEqual(1, database.Weapons.Count);
            Assert.AreEqual(1, database.Items.Count);

            WeaponDefinition sword = database.Weapons.Get("sword");
            Assert.AreEqual("weapon.sword.name", sword.displayName);
            Assert.AreEqual("weapon.sword.name", sword.DisplayNameKey);
            Assert.IsTrue(sword.TryGetAttackType(out _Project.Scripts.Combat.AttackType attackType));
            Assert.AreEqual(_Project.Scripts.Combat.AttackType.Melee, attackType);
            Assert.AreEqual(10f, sword.damage);

            ItemDefinition potion = database.Items.Get("potion");
            Assert.AreEqual(0.5f, potion.weight);
            Assert.IsTrue(potion.stackable);
            Assert.AreEqual(10, potion.maxStack);
        }

        [Test]
        public void LoadFromDirectory_CollectsAllErrors()
        {
            WriteFile("Weapons/bad_json.json", "{ not valid json");
            WriteFile("Weapons/mismatch.json", ValidWeaponJson("other_id", "weapon.mismatch.name", "Melee", 0, 2, 10, 1));
            WriteFile("Weapons/bad_range.json", ValidWeaponJson("bad_range", "weapon.bad_range.name", "Ranged", 10, 5, -1, 0));
            WriteFile("Tables/items.csv",
                "id,displayName,weight,stackable,maxStack,itemType\n" +
                "GoodItem,item.good.name,0.5,true,10,Consumable\n" +
                "dup,item.dup.name,0.5,true,10,Consumable\n" +
                "dup,item.dup2.name,1,true,5,Consumable\n" +
                "too_many,item.too_many.name,1,false,5,Weapon\n");

            var exception = Assert.Throws<ConfigLoadException>(() => ConfigLoader.LoadFromDirectory(tempRoot));

            Assert.IsNotNull(exception);
            var messages = new List<string>();
            foreach (ConfigValidationError error in exception.Errors)
            {
                messages.Add(error.ToString());
            }

            string all = string.Join("\n", messages);
            StringAssert.Contains("Cannot parse JSON", all);
            StringAssert.Contains("must match file name", all);
            StringAssert.Contains("attackCooldown must be > 0", all);
            StringAssert.Contains("maxRange must be >= minRange", all);
            StringAssert.Contains("damage must be >= 0", all);
            StringAssert.Contains("Invalid id", all);
            StringAssert.Contains("Duplicate item id 'dup'", all);
            StringAssert.Contains("Non-stackable item must have maxStack = 1", all);
        }

        [Test]
        public void LoadFromDirectory_InvalidAttackTypeMissingFieldsAndDuplicateWeapon_ReportsErrors()
        {
            WriteFile("Weapons/a/dup.json", ValidWeaponJson("dup", "weapon.dup_a.name", "Melee", 0, 2, 10, 1));
            WriteFile("Weapons/b/dup.json", ValidWeaponJson("dup", "weapon.dup_b.name", "Melee", 0, 2, 10, 1));
            WriteFile("Weapons/numeric_attack.json", ValidWeaponJson("numeric_attack", "weapon.numeric.name", "0", 0, 2, 10, 1));
            WriteFile("Weapons/numeric_attack_99.json", ValidWeaponJson("numeric_attack_99", "weapon.numeric99.name", "99", 0, 2, 10, 1));
            WriteFile("Weapons/missing_fields.json", "{ \"id\": \"missing_fields\", \"displayName\": \"\" }");
            WriteFile("Weapons/localized_text.json", ValidWeaponJson("localized_text", "Кинжал", "Melee", 0, 2, 10, 1));

            var exception = Assert.Throws<ConfigLoadException>(() => ConfigLoader.LoadFromDirectory(tempRoot));

            Assert.IsNotNull(exception);
            var messages = new List<string>();
            foreach (ConfigValidationError error in exception.Errors)
            {
                messages.Add(error.ToString());
            }

            string all = string.Join("\n", messages);
            StringAssert.Contains("Duplicate weapon id 'dup'", all);
            StringAssert.Contains("Invalid attack type '0'", all);
            StringAssert.Contains("Invalid attack type '99'", all);
            StringAssert.Contains("displayName localization key is required", all);
            StringAssert.Contains("displayName 'Кинжал' must be a localization key", all);
            StringAssert.Contains("attackCooldown must be > 0", all);
        }

        [Test]
        public void LoadFromDirectory_NonFiniteValues_AreRejected()
        {
            WriteFile("Tables/items.csv",
                "id,displayName,weight,stackable,maxStack,itemType\n" +
                "potion,item.potion.name,Infinity,true,10,Consumable\n");

            var exception = Assert.Throws<ConfigLoadException>(() => ConfigLoader.LoadFromDirectory(tempRoot));

            Assert.AreEqual(1, exception.Errors.Count);
            Assert.AreEqual("weight", exception.Errors[0].Field);
            StringAssert.Contains("finite", exception.Errors[0].Message);
        }

        [Test]
        public void LoadFromDirectory_MissingDirectory_Throws()
        {
            var exception = Assert.Throws<ConfigLoadException>(() =>
                ConfigLoader.LoadFromDirectory(Path.Combine(tempRoot, "missing")));

            StringAssert.Contains("does not exist", exception.Message);
        }

        [Test]
        public void LoadFromDirectory_MissingOptionalFolders_ReturnsEmptyDatabase()
        {
            ConfigDatabase database = ConfigLoader.LoadFromDirectory(tempRoot);

            Assert.AreEqual(0, database.Weapons.Count);
            Assert.AreEqual(0, database.Items.Count);
        }

        [Test]
        public void LoadFromDirectory_InvalidCsvValue_ReportsLine()
        {
            WriteFile("Tables/items.csv",
                "id,displayName,weight,stackable,maxStack,itemType\n" +
                "potion,item.potion.name,not_a_float,true,10,Consumable\n");

            var exception = Assert.Throws<ConfigLoadException>(() => ConfigLoader.LoadFromDirectory(tempRoot));

            Assert.AreEqual(1, exception.Errors.Count);
            Assert.AreEqual(2, exception.Errors[0].Line);
            Assert.AreEqual("weight", exception.Errors[0].Field);
        }

        [Test]
        public void LoadFromStreamingAssets_SampleConfigs_AreValid()
        {
            ConfigDatabase database = ConfigLoader.LoadFromStreamingAssets();

            Assert.GreaterOrEqual(database.Weapons.Count, 2);
            Assert.IsTrue(database.Weapons.Contains("dagger"));
            Assert.IsTrue(database.Weapons.Contains("bow"));
            Assert.IsTrue(database.Items.Contains("health_potion"));
            Assert.IsTrue(database.Items.Contains("iron_sword"));
        }

        private void WriteFile(string relativePath, string content)
        {
            string path = Path.Combine(tempRoot, relativePath);
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, content);
        }

        private static string ValidWeaponJson(string id, string name, string attackType, float minRange,
            float maxRange, float damage, float cooldown)
        {
            return "{\n" +
                   $"  \"id\": \"{id}\",\n" +
                   $"  \"displayName\": \"{name}\",\n" +
                   $"  \"attackType\": \"{attackType}\",\n" +
                   $"  \"minRange\": {minRange.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n" +
                   $"  \"maxRange\": {maxRange.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n" +
                   $"  \"damage\": {damage.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n" +
                   $"  \"attackCooldown\": {cooldown.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n" +
                   "  \"usesProjectile\": false\n" +
                   "}\n";
        }
    }
}
