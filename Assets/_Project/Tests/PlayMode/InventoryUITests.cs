using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using _Project.Scripts.Config;
using _Project.Scripts.Systems;
using _Project.Scripts.UI.Inventory;

namespace ProjectSkarger.Tests.PlayMode
{
    public class InventoryUITests
    {
        private const string PrefabPath = "Prefabs/InventoryUI";

        private InventoryUI ui;
        private GameObject eventSystemObject;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameConfig.Reset();

            foreach (InventoryUI existing in Object.FindObjectsByType<InventoryUI>())
            {
                if (existing != null)
                {
                    Object.Destroy(existing.gameObject);
                }
            }

            yield return null;

            if (Keyboard.current == null)
            {
                InputSystem.AddDevice<Keyboard>();
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                eventSystemObject = new GameObject("TestEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                Object.DontDestroyOnLoad(eventSystemObject);
            }

            GameControlsProvider.Instance.SetGameplayMode();
            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "InventoryUI prefab was not found");
            GameObject instance = Object.Instantiate(prefab);
            instance.name = "TestInventoryUI";
            ui = instance.GetComponent<InventoryUI>();
            Assert.IsNotNull(ui, "InventoryUI component is missing on the prefab");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (ui != null)
            {
                Object.Destroy(ui.gameObject);
                ui = null;
            }

            if (eventSystemObject != null)
            {
                Object.Destroy(eventSystemObject);
                eventSystemObject = null;
            }

            if (GameControlsProvider.InstanceOrNull != null)
            {
                GameControlsProvider.InstanceOrNull.SetGameplayMode();
            }

            GameConfig.Reset();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ToggleInventoryKey_OpensAndClosesWindow()
        {
            Assert.IsFalse(ui.IsOpen);

            yield return PressKey(Key.I);
            Assert.IsTrue(ui.IsOpen);
            Assert.IsTrue(ui.panelRoot.activeSelf);

            yield return PressKey(Key.I);
            Assert.IsFalse(ui.IsOpen);
            Assert.IsFalse(ui.panelRoot.activeSelf);
        }

        [UnityTest]
        public IEnumerator ConsoleMode_BlocksInventoryToggle()
        {
            GameControlsProvider.Instance.SetConsoleMode();

            yield return PressKey(Key.I);

            Assert.IsFalse(ui.IsOpen);
            GameControlsProvider.Instance.SetGameplayMode();
        }

        private static IEnumerator PressKey(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            Assert.IsNotNull(keyboard, "Keyboard device is missing");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}
