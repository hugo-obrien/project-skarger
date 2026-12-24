using System;
using System.Collections.Generic;
using _Project.Scripts.Config;
using UnityEngine;

namespace _Project.Scripts.Items
{
    [DisallowMultipleComponent]
    public sealed class Inventory : MonoBehaviour
    {
        [SerializeField] [Min(0)] private int capacity = 20;

        private ItemStack[] slots;
        private IReadOnlyList<ItemStack> slotsView;

        public int Capacity
        {
            get
            {
                EnsureInitialized();
                return capacity;
            }
        }

        public IReadOnlyList<ItemStack> Slots
        {
            get
            {
                EnsureInitialized();
                return slotsView;
            }
        }

        public event Action Changed;

        public void Initialize(int newCapacity)
        {
            if (newCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(newCapacity));
            }

            EnsureInitialized();
            if (HasAnyItems())
            {
                throw new InvalidOperationException("Inventory must be empty before changing capacity.");
            }

            capacity = newCapacity;
            slots = new ItemStack[capacity];
            slotsView = Array.AsReadOnly(slots);
            RaiseChanged();
        }

        public int CountOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            EnsureInitialized();
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                ItemStack stack = slots[i];
                if (stack != null && stack.Item.Id == itemId)
                {
                    total += stack.Count;
                }
            }

            return total;
        }

        public float TotalWeight
        {
            get
            {
                EnsureInitialized();
                float total = 0f;
                for (int i = 0; i < slots.Length; i++)
                {
                    ItemStack stack = slots[i];
                    if (stack != null)
                    {
                        total += stack.Item.Definition.weight * stack.Count;
                    }
                }

                return total;
            }
        }

        public bool CanAdd(ItemDefinition definition, int count)
        {
            if (definition == null || count <= 0 || definition.maxStack < 1)
            {
                return false;
            }

            EnsureInitialized();
            if (!definition.stackable)
            {
                return FreeSlotCount() >= count;
            }

            long available = (long) FreeSlotCount() * definition.maxStack;
            for (int i = 0; i < slots.Length; i++)
            {
                ItemStack stack = slots[i];
                if (stack != null && stack.Item.Definition.stackable &&
                    stack.Item.Id == definition.id && stack.Count < stack.MaxStack)
                {
                    available += stack.MaxStack - stack.Count;
                }
            }

            return available >= count;
        }

        public bool TryAdd(ItemDefinition definition, int count)
        {
            if (!CanAdd(definition, count))
            {
                return false;
            }

            int remaining = count;
            if (definition.stackable)
            {
                for (int i = 0; i < slots.Length && remaining > 0; i++)
                {
                    ItemStack stack = slots[i];
                    if (stack != null && stack.Item.Definition.stackable &&
                        stack.Item.Id == definition.id && stack.Count < stack.MaxStack)
                    {
                        remaining -= stack.Add(remaining);
                    }
                }

                for (int i = 0; i < slots.Length && remaining > 0; i++)
                {
                    if (slots[i] != null)
                    {
                        continue;
                    }

                    int amount = Math.Min(remaining, definition.maxStack);
                    slots[i] = new ItemStack(new Item(definition), amount);
                    remaining -= amount;
                }
            }
            else
            {
                for (int i = 0; i < slots.Length && remaining > 0; i++)
                {
                    if (slots[i] != null)
                    {
                        continue;
                    }

                    slots[i] = new ItemStack(new Item(definition), 1);
                    remaining--;
                }
            }

            RaiseChanged();
            return true;
        }

        public bool TryAddItem(Item item)
        {
            if (item == null || item.Definition.maxStack < 1)
            {
                return false;
            }

            EnsureInitialized();

            if (item.Definition.stackable)
            {
                // Stackable items merge into an existing stack and keep its representative Item instance.
                for (int i = 0; i < slots.Length; i++)
                {
                    ItemStack stack = slots[i];
                    if (stack != null && stack.CanStackWith(item) && !stack.IsFull)
                    {
                        stack.Add(1);
                        RaiseChanged();
                        return true;
                    }
                }
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    slots[i] = new ItemStack(item, 1);
                    RaiseChanged();
                    return true;
                }
            }

            return false;
        }

        public bool TryRemove(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0)
            {
                return false;
            }

            EnsureInitialized();
            if (CountOf(itemId) < count)
            {
                return false;
            }

            int remaining = count;
            for (int i = slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                ItemStack stack = slots[i];
                if (stack == null || stack.Item.Id != itemId)
                {
                    continue;
                }

                int taken = Math.Min(remaining, stack.Count);
                if (taken == stack.Count)
                {
                    slots[i] = null;
                }
                else
                {
                    stack.Remove(taken);
                }

                remaining -= taken;
            }

            RaiseChanged();
            return true;
        }

        public bool TryRemoveAt(int slotIndex, int count, out ItemStack removed)
        {
            removed = null;
            if (!IsValidIndex(slotIndex) || count <= 0)
            {
                return false;
            }

            EnsureInitialized();
            ItemStack stack = slots[slotIndex];
            if (stack == null || count > stack.Count)
            {
                return false;
            }

            removed = new ItemStack(stack.Item, count);
            if (count == stack.Count)
            {
                slots[slotIndex] = null;
            }
            else
            {
                stack.Remove(count);
            }

            RaiseChanged();
            return true;
        }

        public bool TryMoveStack(int from, int to)
        {
            if (!IsValidIndex(from) || !IsValidIndex(to) || from == to)
            {
                return false;
            }

            EnsureInitialized();
            ItemStack source = slots[from];
            if (source == null)
            {
                return false;
            }

            ItemStack target = slots[to];
            if (target == null)
            {
                slots[to] = source;
                slots[from] = null;
            }
            else if (target.CanStackWith(source.Item))
            {
                int moved = target.Add(source.Count);
                if (moved <= 0)
                {
                    return false;
                }

                if (moved == source.Count)
                {
                    slots[from] = null;
                }
                else
                {
                    source.Remove(moved);
                }
            }
            else
            {
                slots[to] = source;
                slots[from] = target;
            }

            RaiseChanged();
            return true;
        }

        public bool TryReplaceItemAt(int slotIndex, Item incoming, out Item outgoing)
        {
            outgoing = null;
            if (!IsValidIndex(slotIndex))
            {
                return false;
            }

            EnsureInitialized();
            ItemStack existing = slots[slotIndex];
            if (existing != null && existing.Count != 1)
            {
                return false;
            }

            if (incoming == null)
            {
                if (existing == null)
                {
                    return false;
                }

                outgoing = existing.Item;
                slots[slotIndex] = null;
                RaiseChanged();
                return true;
            }

            if (incoming.Definition.maxStack < 1)
            {
                return false;
            }

            outgoing = existing?.Item;
            slots[slotIndex] = new ItemStack(incoming, 1);
            RaiseChanged();
            return true;
        }

        private void EnsureInitialized()
        {
            if (slots != null)
            {
                return;
            }

            if (capacity < 0)
            {
                capacity = 0;
            }

            slots = new ItemStack[capacity];
            slotsView = Array.AsReadOnly(slots);
        }

        private bool HasAnyItems()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && !slots[i].IsEmpty)
                {
                    return true;
                }
            }

            return false;
        }

        private int FreeSlotCount()
        {
            int free = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    free++;
                }
            }

            return free;
        }

        private bool IsValidIndex(int index)
        {
            EnsureInitialized();
            return index >= 0 && index < slots.Length;
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
        }
    }
}
