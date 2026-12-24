using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using _Project.Scripts.Equipment;

namespace _Project.Scripts.Config
{
    public static class ConfigValidator
    {
        private static readonly Regex IdPattern = new Regex("^[a-z0-9][a-z0-9_.-]*$", RegexOptions.Compiled);

        private static readonly string[] AllowedItemTypes =
        {
            "Consumable", "Weapon", "Armor", "Ring", "Quest", "CraftingMaterial"
        };

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && IdPattern.IsMatch(id);
        }

        public static void ValidateWeapon(WeaponDefinition definition, string file, List<ConfigValidationError> errors)
        {
            ValidateId(definition.id, file, null, errors);
            ValidateDisplayNameKey(definition.displayName, file, null, errors);

            if (!definition.TryGetAttackType(out _))
            {
                errors.Add(new ConfigValidationError(file, null, "attackType",
                    $"Invalid attack type '{definition.attackType}'. Expected Melee, Ranged or Spell."));
            }

            if (!IsFinite(definition.minRange))
            {
                errors.Add(new ConfigValidationError(file, null, "minRange", "minRange must be a finite number."));
            }
            else if (definition.minRange < 0f)
            {
                errors.Add(new ConfigValidationError(file, null, "minRange", "minRange must be >= 0."));
            }

            if (!IsFinite(definition.maxRange))
            {
                errors.Add(new ConfigValidationError(file, null, "maxRange", "maxRange must be a finite number."));
            }
            else if (definition.maxRange < definition.minRange)
            {
                errors.Add(new ConfigValidationError(file, null, "maxRange", "maxRange must be >= minRange."));
            }

            if (!IsFinite(definition.damage))
            {
                errors.Add(new ConfigValidationError(file, null, "damage", "damage must be a finite number."));
            }
            else if (definition.damage < 0f)
            {
                errors.Add(new ConfigValidationError(file, null, "damage", "damage must be >= 0."));
            }

            if (!IsFinite(definition.attackCooldown))
            {
                errors.Add(new ConfigValidationError(file, null, "attackCooldown",
                    "attackCooldown must be a finite number."));
            }
            else if (definition.attackCooldown <= 0f)
            {
                errors.Add(new ConfigValidationError(file, null, "attackCooldown", "attackCooldown must be > 0."));
            }

            if (!IsFinite(definition.projectileSpeed))
            {
                errors.Add(new ConfigValidationError(file, null, "projectileSpeed",
                    "projectileSpeed must be a finite number."));
            }
            else if (definition.projectileSpeed < 0f)
            {
                errors.Add(new ConfigValidationError(file, null, "projectileSpeed", "projectileSpeed must be >= 0."));
            }

            if (!IsFinite(definition.projectileHitRadius))
            {
                errors.Add(new ConfigValidationError(file, null, "projectileHitRadius",
                    "projectileHitRadius must be a finite number."));
            }
            else if (definition.projectileHitRadius < 0f)
            {
                errors.Add(new ConfigValidationError(file, null, "projectileHitRadius",
                    "projectileHitRadius must be >= 0."));
            }
        }

        public static void ValidateItem(ItemDefinition definition, string file, int? line,
            List<ConfigValidationError> errors, DefinitionRegistry<WeaponDefinition> weapons)
        {
            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            ValidateId(definition.id, file, line, errors);
            ValidateDisplayNameKey(definition.displayName, file, line, errors);

            if (!IsFinite(definition.weight))
            {
                errors.Add(new ConfigValidationError(file, line, "weight", "weight must be a finite number."));
            }
            else if (definition.weight < 0f)
            {
                errors.Add(new ConfigValidationError(file, line, "weight", "weight must be >= 0."));
            }

            bool itemTypeValid = ValidateItemType(definition.itemType, file, line, errors);
            bool equipSlotValid = definition.TryGetEquipSlot(out ItemEquipSlot equipSlot);
            if (!equipSlotValid)
            {
                errors.Add(new ConfigValidationError(file, line, "equipSlot",
                    $"Invalid equipSlot '{definition.equipSlot}'. Expected None, Weapon, Armor or Ring."));
            }

            if (definition.maxStack < 1)
            {
                errors.Add(new ConfigValidationError(file, line, "maxStack", "maxStack must be >= 1."));
            }
            else if (equipSlotValid && equipSlot != ItemEquipSlot.None)
            {
                if (definition.maxStack != 1)
                {
                    errors.Add(new ConfigValidationError(file, line, "maxStack",
                        "Equippable item must have maxStack = 1."));
                }

                if (definition.stackable)
                {
                    errors.Add(new ConfigValidationError(file, line, "stackable",
                        "Equippable item must be non-stackable."));
                }
            }
            else if (!definition.stackable && definition.maxStack != 1)
            {
                errors.Add(new ConfigValidationError(file, line, "maxStack",
                    "Non-stackable item must have maxStack = 1."));
            }

            if (equipSlotValid && equipSlot != ItemEquipSlot.None)
            {
                if (itemTypeValid && !ItemTypeMatchesSlot(definition.itemType, equipSlot))
                {
                    errors.Add(new ConfigValidationError(file, line, "itemType",
                        $"itemType '{definition.itemType}' must match equipSlot '{equipSlot}'."));
                }
            }
            else if (equipSlotValid && itemTypeValid && IsEquipmentItemType(definition.itemType))
            {
                errors.Add(new ConfigValidationError(file, line, "equipSlot",
                    $"itemType '{definition.itemType}' requires a matching equipSlot."));
            }

            if (!equipSlotValid)
            {
                return;
            }

            string weaponId = definition.weaponId?.Trim();
            if (equipSlot == ItemEquipSlot.Weapon)
            {
                if (string.IsNullOrEmpty(weaponId))
                {
                    errors.Add(new ConfigValidationError(file, line, "weaponId",
                        "weaponId is required for Weapon equipment items."));
                }
                else if (!weapons.Contains(weaponId))
                {
                    errors.Add(new ConfigValidationError(file, line, "weaponId",
                        $"Unknown weaponId '{weaponId}'."));
                }
            }
            else if (!string.IsNullOrEmpty(weaponId))
            {
                errors.Add(new ConfigValidationError(file, line, "weaponId",
                    "weaponId must be empty for non-weapon items."));
            }
        }

        public static void ValidateItemModifier(ItemModifierDefinition definition, string file, int line,
            ConfigDatabase database, List<ConfigValidationError> errors)
        {
            string itemId = definition.itemId?.Trim();
            if (string.IsNullOrEmpty(itemId))
            {
                errors.Add(new ConfigValidationError(file, line, "itemId", "itemId is required."));
            }
            else if (database != null)
            {
                if (!database.Items.TryGet(itemId, out ItemDefinition item))
                {
                    errors.Add(new ConfigValidationError(file, line, "itemId",
                        $"Unknown itemId '{itemId}'."));
                }
                else if (item.TryGetEquipSlot(out ItemEquipSlot slot) && slot == ItemEquipSlot.None)
                {
                    errors.Add(new ConfigValidationError(file, line, "itemId",
                        $"Item '{itemId}' is not equippable and cannot have modifiers."));
                }
            }

            if (!definition.TryGetStat(out _))
            {
                errors.Add(new ConfigValidationError(file, line, "stat",
                    $"Invalid stat '{definition.stat}'. Expected MaxHealth, WalkSpeed, RunSpeed, Acceleration or TurnSpeed."));
            }

            if (!IsFinite(definition.value))
            {
                errors.Add(new ConfigValidationError(file, line, "value", "value must be a finite number."));
            }
        }

        private static bool ValidateItemType(string itemType, string file, int? line,
            List<ConfigValidationError> errors)
        {
            if (string.IsNullOrWhiteSpace(itemType))
            {
                errors.Add(new ConfigValidationError(file, line, "itemType", "itemType is required."));
                return false;
            }

            foreach (string allowed in AllowedItemTypes)
            {
                if (string.Equals(itemType.Trim(), allowed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            errors.Add(new ConfigValidationError(file, line, "itemType",
                $"Invalid itemType '{itemType}'. Expected Consumable, Weapon, Armor, Ring, Quest or CraftingMaterial."));
            return false;
        }

        private static bool IsEquipmentItemType(string itemType)
        {
            string normalized = itemType.Trim();
            return string.Equals(normalized, "Weapon", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(normalized, "Armor", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(normalized, "Ring", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ItemTypeMatchesSlot(string itemType, ItemEquipSlot slot)
        {
            return string.Equals(itemType.Trim(), slot.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static void ValidateDisplayNameKey(string displayName, string file, int? line,
            List<ConfigValidationError> errors)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                errors.Add(new ConfigValidationError(file, line, "displayName",
                    "displayName localization key is required."));
                return;
            }

            if (!IdPattern.IsMatch(displayName))
            {
                errors.Add(new ConfigValidationError(file, line, "displayName",
                    $"displayName '{displayName}' must be a localization key (lowercase a-z, 0-9, '_', '.', '-'); localized text is not allowed."));
            }
        }

        private static void ValidateId(string id, string file, int? line, List<ConfigValidationError> errors)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                errors.Add(new ConfigValidationError(file, line, "id", "id is required."));
                return;
            }

            if (!IdPattern.IsMatch(id))
            {
                errors.Add(new ConfigValidationError(file, line, "id",
                    $"Invalid id '{id}'. Allowed characters: lowercase a-z, 0-9, '_', '.', '-', starting with a-z or 0-9."));
            }
        }
    }
}
