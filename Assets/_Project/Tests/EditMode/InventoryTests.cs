using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Config;
using _Project.Scripts.Items;

namespace ProjectSkarger.Tests.EditMode
{
    public class InventoryTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        private ItemDefinition potion;
        private ItemDefinition sword;
        private ItemDefinition armor;

        [SetUp]
        public void SetUp()
        {
            potion = new ItemDefinition
            {
                id = "potion", displayName = "item.potion.name", weight = 0.5f, stackable = true, maxStack = 10
            };
            sword = new ItemDefinition
            {
                id = "sword", displayName = "item.sword.name", weight = 3f, stackable = false, maxStack = 1
            };
            armor = new ItemDefinition
            {
                id = "armor", displayName = "item.armor.name", weight = 5f, stackable = false, maxStack = 1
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
        public void TryAdd_Stackable_IsAtomicAndStacksInExpectedOrder()
        {
            Inventory inventory = CreateInventory(2);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsFalse(inventory.CanAdd(potion, 25));
            Assert.IsFalse(inventory.TryAdd(potion, 25));
            Assert.AreEqual(0, inventory.CountOf("potion"));
            Assert.AreEqual(0, changes);

            Assert.IsTrue(inventory.TryAdd(potion, 7));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(7, inventory.Slots[0].Count);

            Assert.IsTrue(inventory.TryAdd(potion, 13));
            Assert.AreEqual(2, changes);
            Assert.AreEqual(10, inventory.Slots[0].Count);
            Assert.AreEqual(10, inventory.Slots[1].Count);
            Assert.AreEqual(20, inventory.CountOf("potion"));

            Assert.IsFalse(inventory.TryAdd(potion, 1));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void TryAdd_Stackable_FillsExistingStacksBeforeEmptySlotsInIndexOrder()
        {
            Inventory inventory = CreateInventory(3);
            Assert.IsTrue(inventory.TryAdd(potion, 15));
            Assert.IsTrue(inventory.TryRemoveAt(0, 10, out _));
            Assert.IsNull(inventory.Slots[0]);
            Assert.AreEqual(5, inventory.Slots[1].Count);

            Assert.IsTrue(inventory.TryAdd(potion, 3));
            Assert.IsNull(inventory.Slots[0]);
            Assert.AreEqual(8, inventory.Slots[1].Count);

            Inventory indexed = CreateInventory(3);
            Assert.IsTrue(indexed.TryAdd(potion, 20));
            Assert.IsTrue(indexed.TryRemoveAt(0, 5, out _));
            Assert.IsTrue(indexed.TryRemoveAt(1, 4, out _));
            Assert.AreEqual(5, indexed.Slots[0].Count);
            Assert.AreEqual(6, indexed.Slots[1].Count);

            Assert.IsTrue(indexed.TryAdd(potion, 3));
            Assert.AreEqual(8, indexed.Slots[0].Count);
            Assert.AreEqual(6, indexed.Slots[1].Count);
        }

        [Test]
        public void TryAdd_NonStackable_CreatesSeparateStacks()
        {
            Inventory inventory = CreateInventory(3);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsTrue(inventory.TryAdd(sword, 2));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, inventory.Slots[0].Count);
            Assert.AreEqual(1, inventory.Slots[1].Count);
            Assert.AreNotSame(inventory.Slots[0].Item, inventory.Slots[1].Item);
            Assert.AreEqual(2, inventory.CountOf("sword"));
            Assert.AreEqual(6f, inventory.TotalWeight);

            Assert.IsFalse(inventory.TryAdd(sword, 2));
            Assert.AreEqual(2, inventory.CountOf("sword"));
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void TryAdd_InvalidArguments_ReturnsFalseWithoutChanges()
        {
            Inventory inventory = CreateInventory(2);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsFalse(inventory.TryAdd(null, 1));
            Assert.IsFalse(inventory.TryAdd(potion, 0));
            Assert.IsFalse(inventory.TryAdd(potion, -1));
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void TryAddItem_PreservesItemIdentity()
        {
            Inventory inventory = CreateInventory(1);
            var item = new Item(sword);

            Assert.IsTrue(inventory.TryAddItem(item));
            Assert.AreSame(item, inventory.Slots[0].Item);
            Assert.IsFalse(inventory.TryAddItem(new Item(sword)));
            Assert.IsFalse(inventory.TryAddItem(null));
            var invalid = new ItemDefinition { id = "invalid", maxStack = 0 };
            Assert.IsFalse(inventory.TryAddItem(new Item(invalid)));
        }

        [Test]
        public void TryAddItem_Stackable_MergesIntoExistingStackFirst()
        {
            Inventory inventory = CreateInventory(3);
            Assert.IsTrue(inventory.TryAdd(potion, 15));
            Assert.IsTrue(inventory.TryRemoveAt(0, 10, out _));
            int changes = 0;
            inventory.Changed += () => changes++;

            var incoming = new Item(potion);
            Assert.IsTrue(inventory.TryAddItem(incoming));

            Assert.IsNull(inventory.Slots[0]);
            Assert.AreEqual(6, inventory.Slots[1].Count);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void TryRemove_RemovesFromLastMatchingSlots()
        {
            Inventory inventory = CreateInventory(3);
            Assert.IsTrue(inventory.TryAdd(potion, 25));
            int changes = 1;
            inventory.Changed += () => changes++;

            Assert.IsFalse(inventory.TryRemove("potion", 26));
            Assert.IsFalse(inventory.TryRemove("potion", 0));
            Assert.IsFalse(inventory.TryRemove("missing", 1));
            Assert.AreEqual(25, inventory.CountOf("potion"));
            Assert.AreEqual(1, changes);

            Assert.IsTrue(inventory.TryRemove("potion", 12));
            Assert.AreEqual(2, changes);
            Assert.AreEqual(10, inventory.Slots[0].Count);
            Assert.AreEqual(3, inventory.Slots[1].Count);
            Assert.IsNull(inventory.Slots[2]);
            Assert.AreEqual(13, inventory.CountOf("potion"));
        }

        [Test]
        public void TryRemoveAt_ReturnsRemovedStackAndUpdatesSlot()
        {
            Inventory inventory = CreateInventory(2);
            Assert.IsTrue(inventory.TryAdd(potion, 10));
            Item originalItem = inventory.Slots[0].Item;
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsFalse(inventory.TryRemoveAt(0, 11, out _));
            Assert.IsFalse(inventory.TryRemoveAt(2, 1, out _));
            Assert.IsFalse(inventory.TryRemoveAt(-1, 1, out _));
            Assert.IsFalse(inventory.TryRemoveAt(0, 0, out _));
            Assert.AreEqual(0, changes);

            Assert.IsTrue(inventory.TryRemoveAt(0, 3, out ItemStack removed));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(3, removed.Count);
            Assert.AreSame(originalItem, removed.Item);
            Assert.AreEqual(7, inventory.Slots[0].Count);

            Assert.IsTrue(inventory.TryRemoveAt(0, 7, out removed));
            Assert.AreEqual(2, changes);
            Assert.AreEqual(7, removed.Count);
            Assert.IsNull(inventory.Slots[0]);
            Assert.IsFalse(inventory.TryRemoveAt(0, 1, out removed));
            Assert.IsNull(removed);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void TryMoveStack_MovesMergesSwapsAndValidates()
        {
            Inventory inventory = CreateInventory(5);
            Assert.IsTrue(inventory.TryAdd(potion, 16));
            Assert.IsTrue(inventory.TryRemoveAt(0, 4, out _));
            Assert.IsTrue(inventory.TryAdd(sword, 1));
            int changes = 3;
            inventory.Changed += () => changes++;

            Assert.IsTrue(inventory.TryMoveStack(1, 0));
            Assert.AreEqual(10, inventory.Slots[0].Count);
            Assert.AreEqual(2, inventory.Slots[1].Count);
            Assert.AreEqual(4, changes);

            Assert.IsFalse(inventory.TryMoveStack(1, 0));
            Assert.AreEqual(2, inventory.Slots[1].Count);
            Assert.AreEqual(4, changes);

            Assert.IsTrue(inventory.TryMoveStack(2, 1));
            Assert.AreEqual("sword", inventory.Slots[1].Item.Id);
            Assert.AreEqual("potion", inventory.Slots[2].Item.Id);

            Assert.IsTrue(inventory.TryMoveStack(0, 3));
            Assert.IsNull(inventory.Slots[0]);
            Assert.AreEqual(10, inventory.Slots[3].Count);

            Assert.IsFalse(inventory.TryMoveStack(0, 1));
            Assert.IsFalse(inventory.TryMoveStack(-1, 1));
            Assert.IsFalse(inventory.TryMoveStack(1, 1));
            Assert.IsFalse(inventory.TryMoveStack(1, 99));
        }

        [Test]
        public void TryMoveStack_SameNonStackableDefinition_SwapsItemInstances()
        {
            Inventory inventory = CreateInventory(2);
            var first = new Item(sword);
            var second = new Item(sword);
            Assert.IsTrue(inventory.TryAddItem(first));
            Assert.IsTrue(inventory.TryAddItem(second));

            Assert.IsTrue(inventory.TryMoveStack(0, 1));
            Assert.AreSame(second, inventory.Slots[0].Item);
            Assert.AreSame(first, inventory.Slots[1].Item);
        }

        [Test]
        public void TryReplaceItemAt_ReplacesSingleItemAndReportsOutgoing()
        {
            Inventory inventory = CreateInventory(2);
            var swordItem = new Item(sword);
            var armorItem = new Item(armor);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsTrue(inventory.TryReplaceItemAt(0, swordItem, out Item outgoing));
            Assert.AreEqual(1, changes);
            Assert.IsNull(outgoing);
            Assert.AreSame(swordItem, inventory.Slots[0].Item);

            Assert.IsTrue(inventory.TryReplaceItemAt(0, armorItem, out outgoing));
            Assert.AreEqual(2, changes);
            Assert.AreSame(swordItem, outgoing);
            Assert.AreSame(armorItem, inventory.Slots[0].Item);

            Assert.IsTrue(inventory.TryReplaceItemAt(0, null, out outgoing));
            Assert.AreEqual(3, changes);
            Assert.AreSame(armorItem, outgoing);
            Assert.IsNull(inventory.Slots[0]);

            Assert.IsFalse(inventory.TryReplaceItemAt(0, null, out outgoing));
            Assert.IsFalse(inventory.TryReplaceItemAt(9, swordItem, out outgoing));
            Assert.AreEqual(3, changes);

            Assert.IsTrue(inventory.TryAdd(potion, 2));
            Assert.IsFalse(inventory.TryReplaceItemAt(0, swordItem, out outgoing));
            Assert.AreEqual(2, inventory.Slots[0].Count);
            Assert.AreEqual(4, changes);

            var invalid = new Item(new ItemDefinition { id = "invalid", maxStack = 0 });
            Assert.IsFalse(inventory.TryReplaceItemAt(0, invalid, out outgoing));
            Assert.AreEqual(2, inventory.Slots[0].Count);
            Assert.AreEqual(4, changes);
        }

        [Test]
        public void TryMoveStack_FullMerge_EmptiesSource()
        {
            Inventory inventory = CreateInventory(3);
            Assert.IsTrue(inventory.TryAdd(potion, 12));
            Assert.IsTrue(inventory.TryRemoveAt(0, 2, out _));
            Assert.AreEqual(8, inventory.Slots[0].Count);
            Assert.AreEqual(2, inventory.Slots[1].Count);
            int changes = 0;
            inventory.Changed += () => changes++;

            Assert.IsTrue(inventory.TryMoveStack(1, 0));
            Assert.AreEqual(10, inventory.Slots[0].Count);
            Assert.IsNull(inventory.Slots[1]);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void DefaultCapacity_IsTwentyAndLazyInitialized()
        {
            Inventory inventory = CreateInventoryWithDefaultCapacity();

            Assert.AreEqual(20, inventory.Capacity);
            Assert.AreEqual(20, inventory.Slots.Count);
            Assert.IsTrue(inventory.TryAdd(sword, 1));
            Assert.AreEqual(1, inventory.CountOf("sword"));
        }

        [Test]
        public void Initialize_ChangesCapacityOnlyWhileEmpty()
        {
            Inventory inventory = CreateInventoryWithDefaultCapacity();
            int changes = 0;
            inventory.Changed += () => changes++;
            inventory.Initialize(3);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(3, inventory.Capacity);
            Assert.AreEqual(3, inventory.Slots.Count);

            Assert.IsTrue(inventory.TryAdd(sword, 1));
            Assert.AreEqual(2, changes);
            Assert.Throws<InvalidOperationException>(() => inventory.Initialize(4));
            Assert.AreEqual(2, changes);
            Assert.AreEqual(3, inventory.Capacity);
            Assert.AreEqual(1, inventory.CountOf("sword"));

            Inventory another = CreateInventoryWithDefaultCapacity();
            int anotherChanges = 0;
            another.Changed += () => anotherChanges++;
            Assert.Throws<ArgumentOutOfRangeException>(() => another.Initialize(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => another.Initialize(-1));
            Assert.AreEqual(0, anotherChanges);
            Assert.AreEqual(20, another.Capacity);
        }

        private Inventory CreateInventory(int capacity)
        {
            Inventory inventory = CreateInventoryWithDefaultCapacity();
            inventory.Initialize(capacity);
            return inventory;
        }

        private Inventory CreateInventoryWithDefaultCapacity()
        {
            var go = new GameObject("InventoryTest");
            spawned.Add(go);
            return go.AddComponent<Inventory>();
        }
    }
}
