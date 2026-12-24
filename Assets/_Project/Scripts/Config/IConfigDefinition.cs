namespace _Project.Scripts.Config
{
    public interface IConfigDefinition
    {
        string Id { get; }

        /// <summary>
        /// Localization key from the definition's displayName field (not localized text).
        /// </summary>
        string DisplayNameKey { get; }
    }
}
