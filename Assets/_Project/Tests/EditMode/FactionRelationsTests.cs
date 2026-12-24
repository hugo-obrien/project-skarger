using System;
using NUnit.Framework;
using _Project.Scripts.Units.Factions;

namespace ProjectSkarger.Tests.EditMode
{
    public class FactionRelationsTests
    {
        [TestCase(UnitFaction.User, UnitFaction.Enemy, true)]
        [TestCase(UnitFaction.Enemy, UnitFaction.User, true)]
        [TestCase(UnitFaction.Allied, UnitFaction.Enemy, true)]
        [TestCase(UnitFaction.Enemy, UnitFaction.Allied, true)]
        [TestCase(UnitFaction.User, UnitFaction.Allied, false)]
        [TestCase(UnitFaction.Allied, UnitFaction.User, false)]
        [TestCase(UnitFaction.Neutral, UnitFaction.Enemy, false)]
        [TestCase(UnitFaction.Enemy, UnitFaction.Neutral, false)]
        [TestCase(UnitFaction.Neutral, UnitFaction.User, false)]
        [TestCase(UnitFaction.User, UnitFaction.Neutral, false)]
        [TestCase(UnitFaction.User, UnitFaction.User, false)]
        [TestCase(UnitFaction.Allied, UnitFaction.Allied, false)]
        [TestCase(UnitFaction.Enemy, UnitFaction.Enemy, false)]
        [TestCase(UnitFaction.Neutral, UnitFaction.Neutral, false)]
        public void AreHostile_ReturnsExpected(UnitFaction a, UnitFaction b, bool expected)
        {
            Assert.AreEqual(expected, FactionRelations.AreHostile(a, b));
        }

        [Test]
        public void AreHostile_IsSymmetric()
        {
            foreach (UnitFaction a in Enum.GetValues(typeof(UnitFaction)))
            {
                foreach (UnitFaction b in Enum.GetValues(typeof(UnitFaction)))
                {
                    Assert.AreEqual(
                        FactionRelations.AreHostile(a, b),
                        FactionRelations.AreHostile(b, a),
                        $"Relations should be symmetric for {a} and {b}");
                }
            }
        }

        [Test]
        public void AreHostile_SameFactionIsNeverHostile()
        {
            foreach (UnitFaction faction in Enum.GetValues(typeof(UnitFaction)))
            {
                Assert.IsFalse(FactionRelations.AreHostile(faction, faction), faction.ToString());
            }
        }

        [Test]
        public void Neutral_IsNeverHostile()
        {
            foreach (UnitFaction faction in Enum.GetValues(typeof(UnitFaction)))
            {
                Assert.IsFalse(FactionRelations.AreHostile(UnitFaction.Neutral, faction));
                Assert.IsFalse(FactionRelations.AreHostile(faction, UnitFaction.Neutral));
            }
        }
    }
}
