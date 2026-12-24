namespace _Project.Scripts.Equipment
{
    public static class EquipmentSlotRules
    {
        public static bool Accepts(EquipmentSlotType slot, ItemEquipSlot itemSlot)
        {
            return itemSlot switch
            {
                ItemEquipSlot.Weapon => slot == EquipmentSlotType.Weapon,
                ItemEquipSlot.Armor => slot == EquipmentSlotType.Armor,
                ItemEquipSlot.Ring => slot == EquipmentSlotType.Ring1 || slot == EquipmentSlotType.Ring2,
                _ => false
            };
        }
    }
}
