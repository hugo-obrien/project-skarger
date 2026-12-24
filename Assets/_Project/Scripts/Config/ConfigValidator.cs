using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace _Project.Scripts.Config
{
    public static class ConfigValidator
    {
        private static readonly Regex IdPattern = new Regex("^[a-z0-9][a-z0-9_.-]*$", RegexOptions.Compiled);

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
            List<ConfigValidationError> errors)
        {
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

            if (definition.maxStack < 1)
            {
                errors.Add(new ConfigValidationError(file, line, "maxStack", "maxStack must be >= 1."));
            }
            else if (!definition.stackable && definition.maxStack != 1)
            {
                errors.Add(new ConfigValidationError(file, line, "maxStack",
                    "Non-stackable item must have maxStack = 1."));
            }

            if (string.IsNullOrWhiteSpace(definition.itemType))
            {
                errors.Add(new ConfigValidationError(file, line, "itemType", "itemType is required."));
            }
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
