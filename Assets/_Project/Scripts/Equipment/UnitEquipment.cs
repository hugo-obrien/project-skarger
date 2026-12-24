using System;
using System.Collections.Generic;
using _Project.Scripts.Combat;
using _Project.Scripts.Config;
using _Project.Scripts.Items;
using _Project.Scripts.Units;
using _Project.Scripts.Units.Stats;
using _Project.Scripts.Utils;
using UnityEngine;

namespace _Project.Scripts.Equipment
{
    [DisallowMultipleComponent]
    public sealed class UnitEquipment : MonoBehaviour
    {
        private const int SlotCount = 4;

        private Item[] slots;
        private Unit unit;
        private StatsBaseline baseline;
        private bool baselineCaptured;
        private IWeaponProvider fallbackWeaponProvider;
        private EquipmentWeaponProvider equipmentWeaponProvider;
        private bool weaponProviderBound;

        public event Action Changed;

        private void Awake()
        {
            ResolveUnit();
            CaptureBaseline();
        }

        private void Start()
        {
            ApplyStatsFromEquipment();
            ApplyWeaponFromEquipment();
        }

        public Item Get(EquipmentSlotType slot)
        {
            EnsureInitialized();
            return IsValidSlot(slot) ? slots[(int) slot] : null;
        }

        public bool CanEquip(EquipmentSlotType slot, Item item)
        {
            EnsureInitialized();
            if (IsDead() || !IsValidSlot(slot) || item == null || item.Definition == null)
            {
                return false;
            }

            return item.Definition.TryGetEquipSlot(out ItemEquipSlot itemSlot) &&
                   EquipmentSlotRules.Accepts(slot, itemSlot);
        }

        public bool TryEquip(EquipmentSlotType slot, Item item, out Item replaced)
        {
            replaced = null;
            if (!CanEquip(slot, item))
            {
                return false;
            }

            int index = (int) slot;
            replaced = slots[index];
            slots[index] = item;
            RaiseChanged(slot);
            return true;
        }

        public bool TryUnequip(EquipmentSlotType slot, out Item item)
        {
            item = null;
            EnsureInitialized();
            if (IsDead() || !IsValidSlot(slot))
            {
                return false;
            }

            int index = (int) slot;
            if (slots[index] == null)
            {
                return false;
            }

            item = slots[index];
            slots[index] = null;
            RaiseChanged(slot);
            return true;
        }

        public bool TryEquipFromInventory(Inventory inventory, int inventorySlotIndex, EquipmentSlotType slot)
        {
            EnsureInitialized();
            if (IsDead() || inventory == null || !IsValidSlot(slot) || inventorySlotIndex < 0 ||
                inventorySlotIndex >= inventory.Slots.Count)
            {
                return false;
            }

            ItemStack stack = inventory.Slots[inventorySlotIndex];
            if (stack == null || stack.Count != 1 || stack.Item == null || !CanEquip(slot, stack.Item))
            {
                return false;
            }

            int index = (int) slot;
            Item previousEquipment = slots[index];
            Item incoming = stack.Item;

            slots[index] = incoming;
            if (!inventory.TryReplaceItemAt(inventorySlotIndex, previousEquipment, out _))
            {
                slots[index] = previousEquipment;
                return false;
            }

            RaiseChanged(slot);
            return true;
        }

        public bool TryUnequipToInventory(EquipmentSlotType slot, Inventory inventory)
        {
            EnsureInitialized();
            if (IsDead() || inventory == null || !IsValidSlot(slot))
            {
                return false;
            }

            int index = (int) slot;
            Item item = slots[index];
            if (item == null || !inventory.CanAdd(item.Definition, 1))
            {
                return false;
            }

            slots[index] = null;
            if (!inventory.TryAddItem(item))
            {
                slots[index] = item;
                return false;
            }

            RaiseChanged(slot);
            return true;
        }

        public bool TryUnequipToInventorySlot(EquipmentSlotType slot, Inventory inventory, int inventorySlotIndex)
        {
            EnsureInitialized();
            if (IsDead() || inventory == null || !IsValidSlot(slot) || inventorySlotIndex < 0 ||
                inventorySlotIndex >= inventory.Slots.Count)
            {
                return false;
            }

            int index = (int) slot;
            Item item = slots[index];
            if (item == null)
            {
                return false;
            }

            ItemStack target = inventory.Slots[inventorySlotIndex];
            if (target != null && (target.Count != 1 || target.Item == null || !CanEquip(slot, target.Item)))
            {
                return false;
            }

            Item incoming = target?.Item;
            slots[index] = incoming;
            if (!inventory.TryReplaceItemAt(inventorySlotIndex, item, out _))
            {
                slots[index] = item;
                return false;
            }

            RaiseChanged(slot);
            return true;
        }

        private void EnsureInitialized()
        {
            if (slots != null)
            {
                return;
            }

            slots = new Item[SlotCount];
        }

        private Unit ResolveUnit()
        {
            if (unit == null)
            {
                unit = GetComponent<Unit>();
            }

            return unit;
        }

        private bool IsDead()
        {
            Unit resolved = ResolveUnit();
            return resolved != null && resolved.IsDead;
        }

        private void CaptureBaseline()
        {
            if (baselineCaptured)
            {
                return;
            }

            Unit resolved = ResolveUnit();
            if (resolved == null || resolved.Stats == null)
            {
                return;
            }

            baseline = StatsBaseline.Capture(resolved.Stats);
            baselineCaptured = true;
        }

        private void ApplyStatsFromEquipment()
        {
            Unit resolved = ResolveUnit();
            if (resolved == null || resolved.Stats == null)
            {
                return;
            }

            CaptureBaseline();
            if (!baselineCaptured)
            {
                return;
            }

            IReadOnlyDictionary<StatType, float> sums =
                EquipmentEffects.GetAllModifiers(GetEquippedItems(), GameConfig.Database);
            EquipmentEffects.Apply(resolved.Stats, baseline, sums);
            resolved.RefreshStats();
        }

        private IReadOnlyList<Item> GetEquippedItems()
        {
            EnsureInitialized();
            var equipped = new List<Item>(SlotCount);
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    equipped.Add(slots[i]);
                }
            }

            return equipped;
        }

        private void BindWeaponProvider()
        {
            if (weaponProviderBound)
            {
                return;
            }

            Unit resolved = ResolveUnit();
            if (resolved == null || resolved.Combat == null)
            {
                return;
            }

            IWeaponProvider fallback = GetComponent<IWeaponProvider>();
            if (fallback == null)
            {
                return;
            }

            fallbackWeaponProvider = fallback;
            equipmentWeaponProvider = new EquipmentWeaponProvider(fallback);
            resolved.Combat.SetWeaponProvider(equipmentWeaponProvider);
            weaponProviderBound = true;
        }

        private void ApplyWeaponFromEquipment()
        {
            Unit resolved = ResolveUnit();
            if (resolved == null || resolved.Combat == null)
            {
                return;
            }

            BindWeaponProvider();
            if (!weaponProviderBound)
            {
                return;
            }

            EnsureInitialized();
            Item weaponItem = slots[(int) EquipmentSlotType.Weapon];
            if (!TryBuildWeaponProfile(weaponItem, out WeaponProfile profile, out AttackType attackType))
            {
                equipmentWeaponProvider.ClearWeapon();
                if (weaponItem != null)
                {
                    LogUtil.Warn(nameof(UnitEquipment), nameof(ApplyWeaponFromEquipment),
                        $"Cannot resolve weapon profile for item '{weaponItem.Id}' (weaponId '{weaponItem.Definition?.weaponId}').");
                }

                RefreshActiveAttack(resolved);
                return;
            }

            equipmentWeaponProvider.SetWeapon(profile, attackType);
            RefreshActiveAttack(resolved);
        }

        private bool TryBuildWeaponProfile(Item weaponItem, out WeaponProfile profile, out AttackType attackType)
        {
            profile = null;
            attackType = default;
            if (weaponItem == null || weaponItem.Definition == null)
            {
                return false;
            }

            string weaponId = weaponItem.Definition.weaponId;
            if (string.IsNullOrWhiteSpace(weaponId) ||
                !GameConfig.Database.Weapons.TryGet(weaponId.Trim(), out WeaponDefinition definition) ||
                !definition.TryGetAttackType(out attackType))
            {
                return false;
            }

            WeaponProfile fallbackProfile = GetFallbackProfile(attackType);
            profile = WeaponProfileFactory.Create(definition, GameConfig.Assets, fallbackProfile);
            return true;
        }

        private WeaponProfile GetFallbackProfile(AttackType attackType)
        {
            if (fallbackWeaponProvider == null)
            {
                return null;
            }

            switch (attackType)
            {
                case AttackType.Melee: return fallbackWeaponProvider.MeleeProfile;
                case AttackType.Ranged: return fallbackWeaponProvider.RangedProfile;
                case AttackType.Spell: return fallbackWeaponProvider.SpellProfile;
                default: return null;
            }
        }

        private static void RefreshActiveAttack(Unit resolved)
        {
            if (resolved.Combat != null && resolved.Combat.IsActive && resolved.Combat.HasValidTarget)
            {
                resolved.Combat.Attack(resolved.Combat.Target, force: true);
            }
        }

        private static bool IsValidSlot(EquipmentSlotType slot)
        {
            return slot >= EquipmentSlotType.Weapon && slot <= EquipmentSlotType.Ring2 &&
                   Enum.IsDefined(typeof(EquipmentSlotType), slot);
        }

        private void RaiseChanged(EquipmentSlotType changedSlot)
        {
            ApplyStatsFromEquipment();
            if (changedSlot == EquipmentSlotType.Weapon)
            {
                ApplyWeaponFromEquipment();
            }

            Changed?.Invoke();
        }
    }
}
