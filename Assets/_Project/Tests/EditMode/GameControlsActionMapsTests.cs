using NUnit.Framework;
using UnityEngine.InputSystem;
using _Project.Scripts.Systems;

namespace ProjectSkarger.Tests.EditMode
{
    public class GameControlsActionMapsTests
    {
        private GameControls controls;

        [SetUp]
        public void SetUp()
        {
            controls = new GameControls();
        }

        [TearDown]
        public void TearDown()
        {
            controls.Disable();
            UnityEngine.Object.DestroyImmediate(controls.asset);
        }

        [Test]
        public void AllExpectedActionMapsExist()
        {
            Assert.IsNotNull(controls.GameControl.Get());
            Assert.IsNotNull(controls.CameraControl.Get());
            Assert.IsNotNull(controls.DevTools.Get());
            Assert.IsNotNull(controls.Console.Get());
        }

        [Test]
        public void ToggleConsole_IsBoundInGameplayAndConsoleMaps()
        {
            Assert.AreEqual(1, controls.DevTools.ToggleConsole.bindings.Count);
            Assert.AreEqual("<Keyboard>/backquote", controls.DevTools.ToggleConsole.bindings[0].path);

            Assert.AreEqual(1, controls.Console.ToggleConsole.bindings.Count);
            Assert.AreEqual("<Keyboard>/backquote", controls.Console.ToggleConsole.bindings[0].path);
        }

        [Test]
        public void Escape_IsBoundToCloseConsoleInConsoleMap()
        {
            Assert.AreEqual(1, controls.Console.CloseConsole.bindings.Count);
            Assert.AreEqual("<Keyboard>/escape", controls.Console.CloseConsole.bindings[0].path);
        }

        [Test]
        public void GameplayActions_StayInGameControlMap()
        {
            Assert.AreEqual("<Keyboard>/space", controls.GameControl.Pause.bindings[0].path);
            Assert.AreEqual("<Keyboard>/tab", controls.GameControl.SpeedUp.bindings[0].path);
        }

        [Test]
        public void ToggleInventory_IsBoundInGameControlMap()
        {
            Assert.AreEqual(1, controls.GameControl.ToggleInventory.bindings.Count);
            Assert.AreEqual("<Keyboard>/i", controls.GameControl.ToggleInventory.bindings[0].path);
        }

        [Test]
        public void EnablingOnlyConsoleMap_DisablesGameplayInput()
        {
            controls.Console.Enable();

            Assert.IsTrue(controls.Console.Get().enabled);
            Assert.IsFalse(controls.GameControl.Get().enabled);
            Assert.IsFalse(controls.CameraControl.Get().enabled);
            Assert.IsFalse(controls.DevTools.Get().enabled);

            controls.Console.Disable();
        }
    }
}
