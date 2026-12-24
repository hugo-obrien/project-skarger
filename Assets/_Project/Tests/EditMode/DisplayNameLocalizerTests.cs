using NUnit.Framework;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class DisplayNameLocalizerTests
    {
        [Test]
        public void Resolve_WithTranslation_ReturnsLocalizedValue()
        {
            var provider = new FakeLocalizationProvider();
            provider.Add("item.potion.name", "ru", "Зелье");
            var localizer = new DisplayNameLocalizer(provider);
            var item = new ItemDefinition { id = "potion", displayName = "item.potion.name" };

            Assert.AreEqual("Зелье", localizer.Resolve(item, "ru"));
        }

        [Test]
        public void Resolve_WithoutProvider_ReturnsDisplayNameKeyAsIs()
        {
            var localizer = new DisplayNameLocalizer();
            var weapon = new WeaponDefinition { id = "dagger", displayName = "weapon.dagger.name" };

            Assert.AreEqual("weapon.dagger.name", localizer.Resolve(weapon, "ru"));
            Assert.AreEqual("weapon.dagger.name", localizer.Resolve("weapon.dagger.name", "ru"));
        }

        [Test]
        public void Resolve_MissingTranslation_ReturnsDisplayNameKeyAsIs()
        {
            var provider = new FakeLocalizationProvider();
            var localizer = new DisplayNameLocalizer(provider);
            var item = new ItemDefinition { id = "potion", displayName = "item.potion.name" };

            Assert.AreEqual("item.potion.name", localizer.Resolve(item, "en"));
        }

        [Test]
        public void Resolve_EmptyTranslation_ReturnsDisplayNameKeyAsIs()
        {
            var provider = new FakeLocalizationProvider();
            provider.Add("item.potion.name", "ru", "   ");
            var localizer = new DisplayNameLocalizer(provider);

            Assert.AreEqual("item.potion.name", localizer.Resolve("item.potion.name", "ru"));
        }

        [Test]
        public void Resolve_PassesKeyAndLocaleToProvider()
        {
            var provider = new FakeLocalizationProvider();
            provider.Add("weapon.bow.name", "de", "Bogen");
            var localizer = new DisplayNameLocalizer(provider);

            Assert.AreEqual("Bogen", localizer.Resolve("weapon.bow.name", "de"));
            Assert.AreEqual("weapon.bow.name", provider.LastKey);
            Assert.AreEqual("de", provider.LastLocale);
        }

        [Test]
        public void Resolve_NullDefinitionOrEmptyKey_ReturnsEmptyString()
        {
            var localizer = new DisplayNameLocalizer();

            Assert.AreEqual(string.Empty, localizer.Resolve((IConfigDefinition)null, "ru"));
            Assert.AreEqual(string.Empty, localizer.Resolve(string.Empty, "ru"));
        }

        private sealed class FakeLocalizationProvider : ILocalizationProvider
        {
            private readonly System.Collections.Generic.Dictionary<string, string> values =
                new System.Collections.Generic.Dictionary<string, string>();

            public string LastKey { get; private set; }
            public string LastLocale { get; private set; }

            public void Add(string key, string locale, string value)
            {
                values[key + "|" + locale] = value;
            }

            public bool TryGet(string key, string locale, out string value)
            {
                LastKey = key;
                LastLocale = locale;
                return values.TryGetValue(key + "|" + locale, out value);
            }
        }
    }
}
