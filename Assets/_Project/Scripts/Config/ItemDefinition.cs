using System;

namespace _Project.Scripts.Config
{
    [Serializable]
    public class ItemDefinition : IConfigDefinition
    {
        public string id;
        /// <summary>Localization key (not localized text).</summary>
        public string displayName;
        public float weight;
        public bool stackable;
        public int maxStack;
        public string itemType;

        public string iconKey;

        public string Id => id;
        public string DisplayNameKey => displayName;
    }
}
