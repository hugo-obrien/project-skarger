using System;
using _Project.Scripts.Config;

namespace _Project.Scripts.Items
{
    public sealed class Item
    {
        public ItemDefinition Definition { get; }

        public string Id => Definition.id;

        public Item(ItemDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }
    }
}
