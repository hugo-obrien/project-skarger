using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Config
{
    [CreateAssetMenu(menuName = "Configs/Asset Catalog", fileName = "ConfigAssetCatalog")]
    public sealed class ConfigAssetCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string key;
            [SerializeField] private UnityEngine.Object asset;

            public string Key => key;
            public UnityEngine.Object Asset => asset;

            private Entry()
            {
            }

            public Entry(string key, UnityEngine.Object asset)
            {
                this.key = key;
                this.asset = asset;
            }
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<string, UnityEngine.Object> lookup;

        public IReadOnlyList<Entry> Entries => entries;

        public void AddOrUpdateEntry(string key, UnityEngine.Object asset)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Key == key)
                {
                    entries[i] = new Entry(key, asset);
                    lookup = null;
                    return;
                }
            }

            entries.Add(new Entry(key, asset));
            lookup = null;
        }

        public IReadOnlyList<string> GetDuplicateKeys()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var duplicates = new List<string>();

            foreach (Entry entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Key))
                {
                    continue;
                }

                if (!seen.Add(entry.Key) && !duplicates.Contains(entry.Key))
                {
                    duplicates.Add(entry.Key);
                }
            }

            return duplicates;
        }

        public bool TryGet<T>(string key, out T asset) where T : UnityEngine.Object
        {
            asset = null;
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            if (lookup == null)
            {
                BuildLookup();
            }

            if (!lookup.TryGetValue(key, out UnityEngine.Object candidate) || candidate == null)
            {
                return false;
            }

            asset = candidate as T;
            return asset != null;
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, UnityEngine.Object>(StringComparer.Ordinal);
            foreach (Entry entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Key) || entry.Asset == null)
                {
                    continue;
                }

                if (!lookup.ContainsKey(entry.Key))
                {
                    lookup[entry.Key] = entry.Asset;
                }
            }
        }

        private void OnValidate()
        {
            lookup = null;
        }
    }
}
