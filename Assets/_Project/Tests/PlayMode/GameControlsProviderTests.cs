using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using _Project.Scripts.Systems;

namespace ProjectSkarger.Tests.PlayMode
{
    public class GameControlsProviderTests
    {
        private GameControlsProvider provider;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            provider = GameControlsProvider.Instance;
            provider.SetGameplayMode();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (provider != null)
            {
                Object.Destroy(provider.gameObject);
                provider = null;
            }

            yield return null;
        }

        [Test]
        public void StartsInGameplayMode_WithGameplayMapsEnabled()
        {
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            AssertGameplayMaps("Gameplay");
        }

        [Test]
        public void SetConsoleMode_EnablesOnlyConsoleMap()
        {
            provider.SetConsoleMode();

            Assert.AreEqual(InputMode.Console, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.Console.Get().enabled);
            Assert.IsFalse(provider.Controls.GameControl.Get().enabled);
            Assert.IsFalse(provider.Controls.CameraControl.Get().enabled);
            Assert.IsFalse(provider.Controls.DevTools.Get().enabled);
        }

        [Test]
        public void SetGameplayMode_RestoresGameplayMaps()
        {
            provider.SetConsoleMode();
            provider.SetGameplayMode();

            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            AssertGameplayMaps("Gameplay");
        }

        [Test]
        public void RepeatedModeSwitching_KeepsMapsConsistent()
        {
            for (int i = 0; i < 3; i++)
            {
                provider.SetConsoleMode();
                Assert.AreEqual(InputMode.Console, provider.CurrentMode, $"Cycle {i}: console");
                Assert.IsTrue(provider.Controls.Console.Get().enabled, $"Cycle {i}: Console enabled");
                Assert.IsFalse(provider.Controls.GameControl.Get().enabled, $"Cycle {i}: GameControl disabled");
                Assert.IsFalse(provider.Controls.CameraControl.Get().enabled, $"Cycle {i}: CameraControl disabled");
                Assert.IsFalse(provider.Controls.DevTools.Get().enabled, $"Cycle {i}: DevTools disabled");

                provider.SetGameplayMode();
                Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode, $"Cycle {i}: gameplay");
                AssertGameplayMaps($"Cycle {i}");
            }
        }

        [Test]
        public void SettingSameModeTwice_IsIdempotent()
        {
            provider.SetConsoleMode();
            provider.SetConsoleMode();
            Assert.AreEqual(InputMode.Console, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.Console.Get().enabled);
            Assert.IsFalse(provider.Controls.GameControl.Get().enabled);

            provider.SetGameplayMode();
            provider.SetGameplayMode();
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            AssertGameplayMaps("After repeated gameplay mode");
        }

        private void AssertGameplayMaps(string context)
        {
            Assert.IsTrue(provider.Controls.GameControl.Get().enabled, $"{context}: GameControl enabled");
            Assert.IsTrue(provider.Controls.CameraControl.Get().enabled, $"{context}: CameraControl enabled");
            Assert.IsTrue(provider.Controls.DevTools.Get().enabled, $"{context}: DevTools enabled");
            Assert.IsFalse(provider.Controls.Console.Get().enabled, $"{context}: Console disabled");
        }
    }
}
