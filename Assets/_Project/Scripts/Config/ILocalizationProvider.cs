namespace _Project.Scripts.Config
{
    /// <summary>
    /// Stereotyped hook for the future localization system.
    /// Returns false when the system is unavailable or there is no value for key/locale.
    /// </summary>
    public interface ILocalizationProvider
    {
        bool TryGet(string key, string locale, out string value);
    }
}
