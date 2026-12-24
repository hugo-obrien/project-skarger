using System;
using System.Collections.Generic;
using _Project.Scripts.Units.Stats;

namespace _Project.Scripts.Config
{
    public sealed class ItemModifierTable
    {
        private readonly Dictionary<string, List<StatModifier>> byItemId =
            new Dictionary<string, List<StatModifier>>(StringComparer.Ordinal);

        public int ItemCount => byItemId.Count;

        public void Add(string itemId, StatModifier modifier)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                throw new ArgumentException("Item id must not be empty.", nameof(itemId));
            }

            if (!byItemId.TryGetValue(itemId, out List<StatModifier> modifiers))
            {
                modifiers = new List<StatModifier>();
                byItemId[itemId] = modifiers;
            }

            modifiers.Add(modifier);
        }

        public IReadOnlyList<StatModifier> Get(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !byItemId.TryGetValue(itemId, out List<StatModifier> modifiers))
            {
                return Array.Empty<StatModifier>();
            }

            return modifiers;
        }
    }
}
