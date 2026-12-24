using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Equipment;
using _Project.Scripts.Items;

namespace ProjectSkarger.Tests.EditMode
{
    public class UnitEquipmentTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        private ItemDefinition sword;
        private ItemDefinition dagger;
        private ItemDefinition armor;
        private ItemDefinition armor2;
        private ItemDefinition ring;
        private ItemDefinition potion;

        [SetUp]
        public void SetUp()
        {
            sword = CreateEquippable("sword", "Weapon");
            dagger = CreateEquippable("dagger", "Weapon");
            armor = CreateEquippable("armor", "Armor");
            armor2 = CreateEquippable("armor2", "Armor");
            ring = CreateEquippable("ring", "Ring");
            potion = new ItemDefinition
            {
                id = "potion", displayName = "item.potion.name", weight = 0.5f, stackable = true, maxStack = 10,
                itemType = "Consumable", equipSlot = ""
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            spawned.Clear();
        }

        [Test]
        public void EquipmentSlotRules_AcceptsCompatibleCombinations()
        {
            Assert.IsTrue(EquipmentSlotRules.Accepts(EquipmentSlotType.Weapon, ItemEquipSlot.Weapon));
            Assert.IsTrue(EquipmentSlotRules.Accepts(EquipmentSlotType.Armor, ItemEquipSlot.Armor));
            Assert.IsTrue(EquipmentSlotRules.Accepts(EquipmentSlotType.Ring1, ItemEquipSlot.Ring));
            Assert.IsTrue(EquipmentSlotRules.Accepts(EquipmentSlotType.Ring2, ItemEquipSlot.Ring));

            Assert.IsFalse(EquipmentSlotRules.Accepts(EquipmentSlotType.Weapon, ItemEquipSlot.Armor));
            Assert.IsFalse(EquipmentSlotRules.Accepts(EquipmentSlotType.Armor, ItemEquipSlot.Ring));
            Assert.IsFalse(EquipmentSlotRules.Accepts(EquipmentSlotType.Ring1, ItemEquipSlot.Weapon));
            Assert.IsFalse(EquipmentSlotRules.Accepts(EquipmentSlotType.Weapon, ItemEquipSlot.None));
        }

        [Test]
        public void TryEquip_CompatibleItem_EquipsAndReportsReplaced()
        {
            UnitEquipment equipment = CreateEquipment();
            Item swordItem = new Item(sword);
            Item daggerItem = new Item(dagger);
            int changes = 0;
            equipment.Changed += () => changes++;

            Assert.IsFalse(equipment.CanEquip(EquipmentSlotType.Weapon, new Item(armor)));
            Assert.IsFalse(equipment.TryEquip(EquipmentSlotType.Weapon, new Item(armor), out Item replaced));
            Assert.IsNull(replaced);
            Assert.AreEqual(0, changes);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, swordItem, out replaced));
            Assert.IsNull(replaced);
            Assert.AreSame(swordItem, equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreEqual(1, changes);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, daggerItem, out replaced));
            Assert.AreSame(swordItem, replaced);
            Assert.AreSame(daggerItem, equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Rings_CanBeEquippedInBothSlots()
        {
            UnitEquipment equipment = CreateEquipment();
            Item ring1 = new Item(ring);
            Item ring2 = new Item(ring);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring1, ring1, out _));
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Ring2, ring2, out _));
            Assert.AreSame(ring1, equipment.Get(EquipmentSlotType.Ring1));
            Assert.AreSame(ring2, equipment.Get(EquipmentSlotType.Ring2));
        }

        [Test]
        public void TryUnequip_RemovesItemAndRaisesEvent()
        {
            UnitEquipment equipment = CreateEquipment();
            Item swordItem = new Item(sword);
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, swordItem, out _));
            int changes = 0;
            equipment.Changed += () => changes++;

            Assert.IsTrue(equipment.TryUnequip(EquipmentSlotType.Weapon, out Item removed));
            Assert.AreSame(swordItem, removed);
            Assert.IsNull(equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreEqual(1, changes);

            Assert.IsFalse(equipment.TryUnequip(EquipmentSlotType.Weapon, out removed));
            Assert.IsNull(removed);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void TryEquipFromInventory_MovesOrSwapsItem()
        {
            UnitEquipment equipment = CreateEquipment();
            Inventory inventory = CreateInventory(2);
            Item swordItem = new Item(sword);
            Item daggerItem = new Item(dagger);
            Assert.IsTrue(inventory.TryAddItem(swordItem));

            int equipmentChanges = 0;
            int inventoryChanges = 0;
            equipment.Changed += () => equipmentChanges++;
            inventory.Changed += () => inventoryChanges++;

            Assert.IsTrue(equipment.TryEquipFromInventory(inventory, 0, EquipmentSlotType.Weapon));
            Assert.AreSame(swordItem, equipment.Get(EquipmentSlotType.Weapon));
            Assert.IsNull(inventory.Slots[0]);
            Assert.AreEqual(1, equipmentChanges);
            Assert.AreEqual(1, inventoryChanges);

            Assert.IsTrue(inventory.TryAddItem(daggerItem));
            Assert.IsTrue(equipment.TryEquipFromInventory(inventory, 0, EquipmentSlotType.Weapon));
            Assert.AreSame(daggerItem, equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreSame(swordItem, inventory.Slots[0].Item);
            Assert.AreEqual(2, equipmentChanges);
            Assert.AreEqual(3, inventoryChanges);
        }

        [Test]
        public void TryEquipFromInventory_RejectsIncompatibleOrStackedItem()
        {
            UnitEquipment equipment = CreateEquipment();
            Inventory inventory = CreateInventory(2);
            Assert.IsTrue(inventory.TryAdd(potion, 2));
            Assert.IsFalse(equipment.TryEquipFromInventory(inventory, 0, EquipmentSlotType.Weapon));

            Assert.IsTrue(inventory.TryRemoveAt(0, 2, out _));
            Assert.IsTrue(inventory.TryAddItem(new Item(potion)));
            Assert.IsFalse(equipment.TryEquipFromInventory(inventory, 0, EquipmentSlotType.Weapon));
            Assert.IsNull(equipment.Get(EquipmentSlotType.Weapon));
        }

        [Test]
        public void TryUnequipToInventory_MovesToInventoryOrFailsWhenFull()
        {
            UnitEquipment equipment = CreateEquipment();
            Inventory inventory = CreateInventory(1);
            Item swordItem = new Item(sword);
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, swordItem, out _));
            int equipmentChanges = 0;
            int inventoryChanges = 0;
            equipment.Changed += () => equipmentChanges++;
            inventory.Changed += () => inventoryChanges++;

            Assert.IsTrue(equipment.TryUnequipToInventory(EquipmentSlotType.Weapon, inventory));
            Assert.IsNull(equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreSame(swordItem, inventory.Slots[0].Item);
            Assert.AreEqual(1, equipmentChanges);
            Assert.AreEqual(1, inventoryChanges);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Weapon, swordItem, out _));
            Assert.IsFalse(equipment.TryUnequipToInventory(EquipmentSlotType.Weapon, inventory));
            Assert.AreSame(swordItem, equipment.Get(EquipmentSlotType.Weapon));
            Assert.AreSame(swordItem, inventory.Slots[0].Item);
            Assert.AreEqual(2, equipmentChanges);
            Assert.AreEqual(1, inventoryChanges);
        }

        [Test]
        public void TryUnequipToInventorySlot_SwapsCompatibleOrRejects()
        {
            UnitEquipment equipment = CreateEquipment();
            Inventory inventory = CreateInventory(3);
            Item armorItem = new Item(armor);
            Item armorItem2 = new Item(armor2);
            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, armorItem, out _));
            Assert.IsTrue(inventory.TryAddItem(armorItem2));
            int equipmentChanges = 0;
            int inventoryChanges = 0;
            equipment.Changed += () => equipmentChanges++;
            inventory.Changed += () => inventoryChanges++;

            Assert.IsTrue(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Armor, inventory, 0));
            Assert.AreEqual(1, equipmentChanges);
            Assert.AreEqual(1, inventoryChanges);
            Assert.AreSame(armorItem2, equipment.Get(EquipmentSlotType.Armor));
            Assert.AreSame(armorItem, inventory.Slots[0].Item);

            Assert.IsTrue(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Armor, inventory, 1));
            Assert.AreEqual(2, equipmentChanges);
            Assert.AreEqual(2, inventoryChanges);
            Assert.IsNull(equipment.Get(EquipmentSlotType.Armor));
            Assert.AreSame(armorItem2, inventory.Slots[1].Item);

            Assert.IsTrue(equipment.TryEquip(EquipmentSlotType.Armor, new Item(armor), out _));
            Assert.IsTrue(inventory.TryAdd(potion, 2));
            int eqBefore = equipmentChanges;
            int invBefore = inventoryChanges;
            Assert.IsFalse(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Armor, inventory, 2));
            Assert.AreEqual(eqBefore, equipmentChanges);
            Assert.AreEqual(invBefore, inventoryChanges);
            Assert.IsTrue(inventory.TryRemoveAt(2, 2, out _));
            Assert.IsTrue(inventory.TryAdd(potion, 1));
            eqBefore = equipmentChanges;
            invBefore = inventoryChanges;
            Assert.IsFalse(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Armor, inventory, 2));
            Assert.AreEqual(eqBefore, equipmentChanges);
            Assert.AreEqual(invBefore, inventoryChanges);
        }

        [Test]
        public void Operations_InvalidArgumentsOrEmptySlots_ReturnFalse()
        {
            UnitEquipment equipment = CreateEquipment();
            Inventory inventory = CreateInventory(2);

            Assert.IsFalse(equipment.TryUnequip(EquipmentSlotType.Weapon, out _));
            Assert.IsFalse(equipment.TryEquip(EquipmentSlotType.Weapon, null, out _));
            Assert.IsFalse(equipment.TryEquip((EquipmentSlotType) 99, new Item(sword), out _));
            Assert.IsFalse(equipment.TryUnequip((EquipmentSlotType) 99, out _));
            Assert.IsFalse(equipment.TryEquipFromInventory(inventory, 0, EquipmentSlotType.Weapon));
            Assert.IsFalse(equipment.TryEquipFromInventory(inventory, -1, EquipmentSlotType.Weapon));
            Assert.IsFalse(equipment.TryEquipFromInventory(inventory, 99, EquipmentSlotType.Weapon));
            Assert.IsFalse(equipment.TryEquipFromInventory(null, 0, EquipmentSlotType.Weapon));
            Assert.IsFalse(equipment.TryUnequipToInventory(EquipmentSlotType.Weapon, inventory));
            Assert.IsFalse(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Weapon, inventory, 0));
            Assert.IsFalse(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Weapon, inventory, -1));
            Assert.IsFalse(equipment.TryUnequipToInventorySlot(EquipmentSlotType.Weapon, inventory, 99));
            Assert.IsNull(equipment.Get((EquipmentSlotType) 99));
        }

        private ItemDefinition CreateEquippable(string id, string slot)
        {
            return new ItemDefinition
            {
                id = id,
                displayName = $"item.{id}.name",
                weight = 1f,
                stackable = false,
                maxStack = 1,
                itemType = slot,
                equipSlot = slot
            };
        }

        private UnitEquipment CreateEquipment()
        {
            var go = new GameObject("EquipmentTest");
            spawned.Add(go);
            return go.AddComponent<UnitEquipment>();
        }

        private Inventory CreateInventory(int capacity)
        {
            var go = new GameObject("EquipmentInventoryTest");
            spawned.Add(go);
            Inventory inventory = go.AddComponent<Inventory>();
            inventory.Initialize(capacity);
            return inventory;
        }
    }
}
