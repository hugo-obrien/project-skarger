using System;
using _Project.Scripts.Equipment;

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
        public string equipSlot;
        public string weaponId;

        public string Id => id;
        public string DisplayNameKey => displayName;

        public bool TryGetEquipSlot(out ItemEquipSlot result)
        {
            result = ItemEquipSlot.None;
            if (string.IsNullOrWhiteSpace(equipSlot))
            {
                return true;
            }

            string candidate = equipSlot.Trim();
            if (candidate.IndexOf(',') >= 0 || int.TryParse(candidate, out _))
            {
                return false;
            }

            if (!Enum.TryParse(candidate, true, out ItemEquipSlot parsed) ||
                !Enum.IsDefined(typeof(ItemEquipSlot), parsed))
            {
                return false;
            }

            result = parsed;
            return true;
        }
    }
}
