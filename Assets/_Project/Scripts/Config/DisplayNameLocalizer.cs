using System;

namespace _Project.Scripts.Config
{
    /// <summary>
    /// Resolves a definition's displayName localization key.
    /// Fallback: if the localization system is unavailable or has no value for the key/locale,
    /// returns the key itself as-is.
    /// </summary>
    public sealed class DisplayNameLocalizer
    {
        private readonly ILocalizationProvider provider;

        public DisplayNameLocalizer(ILocalizationProvider provider = null)
        {
            this.provider = provider;
        }

        public string Resolve(IConfigDefinition definition, string locale)
        {
            if (definition == null)
            {
                return string.Empty;
            }

            return Resolve(definition.DisplayNameKey, locale);
        }

        public string Resolve(string displayNameKey, string locale)
        {
            if (string.IsNullOrEmpty(displayNameKey))
            {
                return string.Empty;
            }

            if (provider != null &&
                provider.TryGet(displayNameKey, locale, out string localized) &&
                !string.IsNullOrWhiteSpace(localized))
            {
                return localized;
            }

            return displayNameKey;
        }
    }
}
