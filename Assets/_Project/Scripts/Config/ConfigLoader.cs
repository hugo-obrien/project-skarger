using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using _Project.Scripts.Units.Stats;

namespace _Project.Scripts.Config
{
    public static class ConfigLoader
    {
        public static ConfigDatabase LoadFromStreamingAssets()
        {
            return LoadFromDirectory(ConfigPaths.StreamingAssetsConfigDirectory);
        }

        public static ConfigDatabase LoadFromDirectory(string configDirectory)
        {
            var errors = new List<ConfigValidationError>();
            var database = new ConfigDatabase();

            if (string.IsNullOrWhiteSpace(configDirectory) || !Directory.Exists(configDirectory))
            {
                errors.Add(new ConfigValidationError(configDirectory ?? "<null>", null, null,
                    "Config directory does not exist."));
                throw new ConfigLoadException(errors);
            }

            LoadWeapons(Path.Combine(configDirectory, ConfigPaths.WeaponsFolderName), database, errors);
            LoadItems(Path.Combine(configDirectory, ConfigPaths.ItemsTableRelativePath), database, errors);
            LoadItemModifiers(Path.Combine(configDirectory, ConfigPaths.ItemModifiersTableRelativePath),
                database, errors);

            if (errors.Count > 0)
            {
                throw new ConfigLoadException(errors);
            }

            return database;
        }

        private static void LoadWeapons(string weaponsDirectory, ConfigDatabase database,
            List<ConfigValidationError> errors)
        {
            if (!Directory.Exists(weaponsDirectory))
            {
                return;
            }

            string[] files = Directory.GetFiles(weaponsDirectory, "*.json", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);

            foreach (string file in files)
            {
                string text;
                try
                {
                    text = File.ReadAllText(file);
                }
                catch (Exception ex)
                {
                    errors.Add(new ConfigValidationError(file, null, null, $"Cannot read file: {ex.Message}"));
                    continue;
                }

                WeaponDefinition definition;
                try
                {
                    definition = JsonUtility.FromJson<WeaponDefinition>(text);
                }
                catch (Exception ex)
                {
                    errors.Add(new ConfigValidationError(file, null, null, $"Cannot parse JSON: {ex.Message}"));
                    continue;
                }

                if (definition == null)
                {
                    errors.Add(new ConfigValidationError(file, null, null, "JSON root must be an object."));
                    continue;
                }

                int errorsBefore = errors.Count;
                ConfigValidator.ValidateWeapon(definition, file, errors);

                string fileId = Path.GetFileNameWithoutExtension(file);
                if (!string.IsNullOrEmpty(definition.id) &&
                    !string.Equals(definition.id, fileId, StringComparison.Ordinal))
                {
                    errors.Add(new ConfigValidationError(file, null, "id",
                        $"Definition id '{definition.id}' must match file name '{fileId}'."));
                }

                if (errors.Count > errorsBefore || string.IsNullOrWhiteSpace(definition.id))
                {
                    continue;
                }

                if (database.Weapons.Contains(definition.id))
                {
                    errors.Add(new ConfigValidationError(file, null, "id",
                        $"Duplicate weapon id '{definition.id}'."));
                    continue;
                }

                database.Weapons.Register(definition);
            }
        }

        private static void LoadItems(string itemsFile, ConfigDatabase database, List<ConfigValidationError> errors)
        {
            if (!File.Exists(itemsFile))
            {
                return;
            }

            string text;
            try
            {
                text = File.ReadAllText(itemsFile);
            }
            catch (Exception ex)
            {
                errors.Add(new ConfigValidationError(itemsFile, null, null, $"Cannot read file: {ex.Message}"));
                return;
            }

            List<ParsedCsvRow<ItemDefinition>> rows =
                CsvTableParser.Parse<ItemDefinition>(text, itemsFile, errors);
            foreach (ParsedCsvRow<ItemDefinition> row in rows)
            {
                ItemDefinition definition = row.Value;
                definition.itemType = definition.itemType?.Trim();
                definition.equipSlot = definition.equipSlot?.Trim();
                definition.weaponId = definition.weaponId?.Trim();
                int errorsBefore = errors.Count;
                ConfigValidator.ValidateItem(definition, itemsFile, row.Line, errors, database.Weapons);

                if (errors.Count > errorsBefore || string.IsNullOrWhiteSpace(definition.id))
                {
                    continue;
                }

                if (database.Items.Contains(definition.id))
                {
                    errors.Add(new ConfigValidationError(itemsFile, row.Line, "id",
                        $"Duplicate item id '{definition.id}'."));
                    continue;
                }

                database.Items.Register(definition);
            }
        }

        private static void LoadItemModifiers(string modifiersFile, ConfigDatabase database,
            List<ConfigValidationError> errors)
        {
            if (!File.Exists(modifiersFile))
            {
                return;
            }

            string text;
            try
            {
                text = File.ReadAllText(modifiersFile);
            }
            catch (Exception ex)
            {
                errors.Add(new ConfigValidationError(modifiersFile, null, null, $"Cannot read file: {ex.Message}"));
                return;
            }

            List<ParsedCsvRow<ItemModifierDefinition>> rows =
                CsvTableParser.Parse<ItemModifierDefinition>(text, modifiersFile, errors);
            var seenPairs = new HashSet<string>(StringComparer.Ordinal);

            foreach (ParsedCsvRow<ItemModifierDefinition> row in rows)
            {
                ItemModifierDefinition definition = row.Value;
                int errorsBefore = errors.Count;
                ConfigValidator.ValidateItemModifier(definition, modifiersFile, row.Line, database, errors);

                if (errors.Count > errorsBefore || !definition.TryGetStat(out StatType stat))
                {
                    continue;
                }

                string itemId = definition.itemId.Trim();
                string pairKey = itemId + "|" + stat;
                if (!seenPairs.Add(pairKey))
                {
                    errors.Add(new ConfigValidationError(modifiersFile, row.Line, "stat",
                        $"Duplicate modifier for item '{itemId}' and stat '{stat}'."));
                    continue;
                }

                database.ItemModifiers.Add(itemId, new StatModifier(stat, definition.value));
            }
        }
    }
}
