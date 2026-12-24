using System;
using NUnit.Framework;
using _Project.Scripts.Config;
using _Project.Scripts.Items;

namespace ProjectSkarger.Tests.EditMode
{
    public class ItemStackTests
    {
        private ItemDefinition stackableDefinition;
        private ItemDefinition nonStackableDefinition;

        [SetUp]
        public void SetUp()
        {
            stackableDefinition = new ItemDefinition
            {
                id = "potion",
                displayName = "item.potion.name",
                stackable = true,
                maxStack = 10
            };
            nonStackableDefinition = new ItemDefinition
            {
                id = "sword",
                displayName = "item.sword.name",
                stackable = false,
                maxStack = 1
            };
        }

        [Test]
        public void Constructor_ValidatesCountAndItem()
        {
            var item = new Item(stackableDefinition);

            Assert.Throws<ArgumentNullException>(() => new ItemStack(null, 1));
            Assert.Throws<ArgumentException>(() => new ItemStack(item, 0));
            Assert.Throws<ArgumentException>(() => new ItemStack(item, -1));
            Assert.Throws<ArgumentException>(() => new ItemStack(item, 11));

            var stack = new ItemStack(item, 10);
            Assert.AreEqual(10, stack.Count);
            Assert.AreEqual(10, stack.MaxStack);
            Assert.IsTrue(stack.IsFull);
            Assert.IsFalse(stack.IsEmpty);
        }

        [Test]
        public void Item_NullDefinition_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Item(null));
        }

        [Test]
        public void CanStackWith_SameStackableItem_ReturnsTrue()
        {
            var stack = new ItemStack(new Item(stackableDefinition), 1);
            var other = new Item(stackableDefinition);
            var anotherInstance = new Item(stackableDefinition);

            Assert.IsTrue(stack.CanStackWith(other));
            Assert.IsTrue(stack.CanStackWith(anotherInstance));
        }

        [Test]
        public void CanStackWith_DifferentOrNonStackableItem_ReturnsFalse()
        {
            var potionStack = new ItemStack(new Item(stackableDefinition), 1);
            var swordStack = new ItemStack(new Item(nonStackableDefinition), 1);

            Assert.IsFalse(potionStack.CanStackWith(null));
            Assert.IsFalse(potionStack.CanStackWith(new Item(nonStackableDefinition)));
            Assert.IsFalse(swordStack.CanStackWith(new Item(nonStackableDefinition)));
        }

        [Test]
        public void Add_AcceptsUpToMaxStack()
        {
            var stack = new ItemStack(new Item(stackableDefinition), 7);

            Assert.AreEqual(3, stack.Add(5));
            Assert.AreEqual(10, stack.Count);
            Assert.IsTrue(stack.IsFull);
            Assert.AreEqual(0, stack.Add(1));
            Assert.AreEqual(0, stack.Add(0));
            Assert.AreEqual(0, stack.Add(-2));
            Assert.AreEqual(10, stack.Count);
        }

        [Test]
        public void Add_NonStackableItem_DoesNotAcceptMoreThanOne()
        {
            var stack = new ItemStack(new Item(nonStackableDefinition), 1);

            Assert.AreEqual(1, stack.MaxStack);
            Assert.AreEqual(0, stack.Add(1));
            Assert.AreEqual(1, stack.Count);
        }

        [Test]
        public void Remove_ValidAmount_DecreasesCount()
        {
            var stack = new ItemStack(new Item(stackableDefinition), 5);

            Assert.IsTrue(stack.Remove(3));
            Assert.AreEqual(2, stack.Count);

            Assert.IsTrue(stack.Remove(2));
            Assert.AreEqual(0, stack.Count);
            Assert.IsTrue(stack.IsEmpty);
        }

        [Test]
        public void Remove_InvalidAmount_DoesNotChangeState()
        {
            var stack = new ItemStack(new Item(stackableDefinition), 5);

            Assert.IsFalse(stack.Remove(6));
            Assert.IsFalse(stack.Remove(0));
            Assert.IsFalse(stack.Remove(-1));
            Assert.AreEqual(5, stack.Count);
        }
    }
}
