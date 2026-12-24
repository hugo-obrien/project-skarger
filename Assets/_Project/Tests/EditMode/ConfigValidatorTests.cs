using NUnit.Framework;
using _Project.Scripts.Config;

namespace ProjectSkarger.Tests.EditMode
{
    public class ConfigValidatorTests
    {
        [TestCase("dagger", true)]
        [TestCase("health_potion", true)]
        [TestCase("item.v2-beta", true)]
        [TestCase("Dagger", false)]
        [TestCase("", false)]
        [TestCase(" bad", false)]
        [TestCase("_bad", false)]
        [TestCase(".bad", false)]
        [TestCase("bad id", false)]
        [TestCase("bad/id", false)]
        public void IsValidId_ReturnsExpected(string id, bool expected)
        {
            Assert.AreEqual(expected, ConfigValidator.IsValidId(id));
        }
    }
}
