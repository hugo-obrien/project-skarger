using System;

namespace _Project.Scripts.Items
{
    // shortcut: mutators are public while tests live in a separate assembly;
    // restrict access when external consumers appear.
    public sealed class ItemStack
    {
        public Item Item { get; }
        public int Count { get; private set; }
        public int MaxStack => Item.Definition.maxStack;

        public bool IsFull => Count >= MaxStack;
        public bool IsEmpty => Item == null || Count <= 0;

        public ItemStack(Item item, int count)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            if (count < 1 || count > item.Definition.maxStack)
            {
                throw new ArgumentException(
                    $"Stack count must be between 1 and {item.Definition.maxStack}.", nameof(count));
            }

            Count = count;
        }

        public bool CanStackWith(Item other)
        {
            return other != null && Item != null && Item.Id == other.Id && Item.Definition.stackable;
        }

        public int Add(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int accepted = Math.Min(amount, MaxStack - Count);
            if (accepted <= 0)
            {
                return 0;
            }

            Count += accepted;
            return accepted;
        }

        public bool Remove(int amount)
        {
            if (amount <= 0 || amount > Count)
            {
                return false;
            }

            Count -= amount;
            return true;
        }
    }
}
