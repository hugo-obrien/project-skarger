using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using _Project.Scripts.Systems;
using _Project.Scripts.UI.Console;

namespace ProjectSkarger.Tests.PlayMode
{
    public class DebugConsolePlayModeTests
    {
        private const string PrefabPath = "Prefabs/DebugConsoleManager";

        private DebugConsole console;
        private GameControlsProvider provider;
        private GameObject eventSystemObject;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (DebugConsole existing in Object.FindObjectsByType<DebugConsole>())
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

            provider = GameControlsProvider.Instance;
            provider.SetGameplayMode();

            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "DebugConsole prefab was not found");
            GameObject instance = Object.Instantiate(prefab);
            instance.name = "TestDebugConsole";
            console = instance.GetComponent<DebugConsole>();
            Assert.IsNotNull(console, "DebugConsole component is missing on the prefab");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (console != null)
            {
                Object.Destroy(console.gameObject);
                console = null;
            }

            if (eventSystemObject != null)
            {
                Object.Destroy(eventSystemObject);
                eventSystemObject = null;
            }

            if (provider != null)
            {
                provider.SetGameplayMode();
                Object.Destroy(provider.gameObject);
                provider = null;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Backquote_TogglesConsoleAndSwitchesInputMode()
        {
            yield return PressKey(Key.Backquote);
            Assert.IsTrue(console.IsOpen);
            Assert.AreEqual(InputMode.Console, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.Console.Get().enabled);
            Assert.IsFalse(provider.Controls.GameControl.Get().enabled);
            Assert.IsFalse(provider.Controls.CameraControl.Get().enabled);
            Assert.IsFalse(provider.Controls.DevTools.Get().enabled);

            yield return PressKey(Key.Backquote);
            Assert.IsFalse(console.IsOpen);
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.GameControl.Get().enabled);
            Assert.IsTrue(provider.Controls.CameraControl.Get().enabled);
            Assert.IsTrue(provider.Controls.DevTools.Get().enabled);
            Assert.IsFalse(provider.Controls.Console.Get().enabled);
        }

        [UnityTest]
        public IEnumerator Escape_ClosesOpenConsoleAndRestoresGameplay()
        {
            yield return PressKey(Key.Backquote);
            Assert.IsTrue(console.IsOpen);

            yield return PressKey(Key.Escape);
            Assert.IsFalse(console.IsOpen);
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.GameControl.Get().enabled);
            Assert.IsFalse(provider.Controls.Console.Get().enabled);
        }

        [UnityTest]
        public IEnumerator RepeatedOpenClose_KeepsModesConsistent()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return PressKey(Key.Backquote);
                Assert.IsTrue(console.IsOpen, $"Cycle {i}: console should be open");
                Assert.AreEqual(InputMode.Console, provider.CurrentMode);
                Assert.IsFalse(provider.Controls.GameControl.Get().enabled);
                Assert.IsTrue(provider.Controls.Console.Get().enabled);

                yield return PressKey(Key.Backquote);
                Assert.IsFalse(console.IsOpen, $"Cycle {i}: console should be closed");
                Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
                Assert.IsTrue(provider.Controls.GameControl.Get().enabled);
                Assert.IsFalse(provider.Controls.Console.Get().enabled);
            }
        }

        [UnityTest]
        public IEnumerator ExternalGameplayMode_ClosesVisibleConsole()
        {
            yield return PressKey(Key.Backquote);
            Assert.IsTrue(console.IsOpen);

            provider.SetGameplayMode();
            yield return null;
            yield return null;

            Assert.IsFalse(console.IsOpen);
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.GameControl.Get().enabled);
        }

        [UnityTest]
        public IEnumerator DisablingConsole_RestoresGameplayMode()
        {
            yield return PressKey(Key.Backquote);
            Assert.IsTrue(console.IsOpen);
            Assert.AreEqual(InputMode.Console, provider.CurrentMode);

            console.enabled = false;
            yield return null;

            Assert.IsFalse(console.IsOpen);
            Assert.AreEqual(InputMode.Gameplay, provider.CurrentMode);
            Assert.IsTrue(provider.Controls.GameControl.Get().enabled);

            console.enabled = true;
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
