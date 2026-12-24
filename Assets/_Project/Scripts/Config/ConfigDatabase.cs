namespace _Project.Scripts.Config
{
    public sealed class ConfigDatabase
    {
        public DefinitionRegistry<WeaponDefinition> Weapons { get; } = new DefinitionRegistry<WeaponDefinition>();
        public DefinitionRegistry<ItemDefinition> Items { get; } = new DefinitionRegistry<ItemDefinition>();
        public ItemModifierTable ItemModifiers { get; } = new ItemModifierTable();
    }
}
