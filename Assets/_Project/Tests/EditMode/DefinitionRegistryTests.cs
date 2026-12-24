using System;
using NUnit.Framework;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class DefinitionRegistryTests
    {
        [Test]
        public void Register_ThenTryGetAndGet_ReturnDefinition()
        {
            var registry = new DefinitionRegistry<ItemDefinition>();
            var definition = new ItemDefinition { id = "health_potion", displayName = "Potion" };

            registry.Register(definition);

            Assert.AreEqual(1, registry.Count);
            Assert.IsTrue(registry.Contains("health_potion"));
            Assert.IsTrue(registry.TryGet("health_potion", out ItemDefinition found));
            Assert.AreSame(definition, found);
            Assert.AreSame(definition, registry.Get("health_potion"));
        }

        [Test]
        public void TryGet_UnknownId_ReturnsFalse()
        {
            var registry = new DefinitionRegistry<ItemDefinition>();

            Assert.IsFalse(registry.TryGet("unknown", out ItemDefinition found));
            Assert.IsNull(found);
        }

        [Test]
        public void Get_UnknownId_Throws()
        {
            var registry = new DefinitionRegistry<ItemDefinition>();

            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => registry.Get("unknown"));
        }

        [Test]
        public void Register_DuplicateId_Throws()
        {
            var registry = new DefinitionRegistry<ItemDefinition>();
            registry.Register(new ItemDefinition { id = "potion" });

            Assert.Throws<InvalidOperationException>(() =>
                registry.Register(new ItemDefinition { id = "potion" }));
        }

        [Test]
        public void Register_NullOrEmptyId_Throws()
        {
            var registry = new DefinitionRegistry<ItemDefinition>();

            Assert.Throws<ArgumentNullException>(() => registry.Register(null));
            Assert.Throws<ArgumentException>(() => registry.Register(new ItemDefinition { id = "" }));
        }
    }
}
