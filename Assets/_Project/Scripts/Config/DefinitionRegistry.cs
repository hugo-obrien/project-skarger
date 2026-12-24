using System;
using System.Collections.Generic;

namespace _Project.Scripts.Config
{
    public sealed class DefinitionRegistry<T> where T : class, IConfigDefinition
    {
        private readonly Dictionary<string, T> byId = new Dictionary<string, T>(StringComparer.Ordinal);

        public int Count => byId.Count;
        public IReadOnlyCollection<T> All => byId.Values;

        public bool Contains(string id) => !string.IsNullOrEmpty(id) && byId.ContainsKey(id);

        public void Register(T definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (string.IsNullOrWhiteSpace(definition.Id))
            {
                throw new ArgumentException("Definition id must not be empty.", nameof(definition));
            }

            if (!byId.TryAdd(definition.Id, definition))
            {
                throw new InvalidOperationException($"Definition with id '{definition.Id}' is already registered.");
            }
        }

        public bool TryGet(string id, out T definition)
        {
            if (string.IsNullOrEmpty(id))
            {
                definition = null;
                return false;
            }

            return byId.TryGetValue(id, out definition);
        }

        public T Get(string id)
        {
            if (TryGet(id, out T definition))
            {
                return definition;
            }

            throw new KeyNotFoundException($"Definition with id '{id}' was not found.");
        }
    }
}
