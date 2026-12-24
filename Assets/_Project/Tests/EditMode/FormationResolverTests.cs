using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using _Project.Scripts.Units;
using _Project.Scripts.Utils;

namespace ProjectSkarger.Tests.EditMode
{
    public class FormationResolverTests
    {
        private const float Spacing = 1.25f;
        private const float OccupancyRadius = 0.5f;

        [Test]
        public void BuildDestinations_SingleUnit_ReturnsTarget()
        {
            var units = new List<Unit> { null };
            var target = new Vector3(3f, 0f, 4f);

            IReadOnlyList<Vector3> destinations = FormationResolver.BuildDestinations(
                units, target, Spacing, new LayerMask { value = 0 }, OccupancyRadius);

            Assert.AreEqual(1, destinations.Count);
            Assert.AreEqual(target, destinations[0]);
        }

        [Test]
        public void BuildDestinations_Group_IsDistributedWithSpacing()
        {
            var units = new List<Unit> { null, null, null, null };
            var target = Vector3.zero;

            IReadOnlyList<Vector3> destinations = FormationResolver.BuildDestinations(
                units, target, Spacing, new LayerMask { value = 0 }, OccupancyRadius);

            Assert.AreEqual(units.Count, destinations.Count);
            Assert.AreEqual(target, destinations[0]);

            float minDistance = Spacing * 0.8f;
            for (int i = 0; i < destinations.Count; i++)
            {
                for (int j = i + 1; j < destinations.Count; j++)
                {
                    Vector3 delta = destinations[i] - destinations[j];
                    delta.y = 0f;
                    Assert.GreaterOrEqual(
                        delta.magnitude,
                        minDistance - 0.001f,
                        $"Destinations {i} and {j} are too close");
                }
            }
        }

        [Test]
        public void BuildDestinations_EmptyGroup_ReturnsEmptyList()
        {
            IReadOnlyList<Vector3> destinations = FormationResolver.BuildDestinations(
                new List<Unit>(), Vector3.zero, Spacing, new LayerMask { value = 0 }, OccupancyRadius);

            Assert.IsNotNull(destinations);
            Assert.AreEqual(0, destinations.Count);
        }
    }
}
