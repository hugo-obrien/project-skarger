using UnityEngine;

namespace _Project.Scripts.Systems
{
    public enum InputMode
    {
        Gameplay,
        Console
    }

    /// <summary>
    /// Owns the single <see cref="GameControls"/> instance shared by all input consumers.
    /// Created automatically on first access and survives scene loads.
    /// Also owns switching between gameplay and console ActionMaps.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameControlsProvider : MonoBehaviour
    {
        private static GameControlsProvider instance;

        public static GameControlsProvider Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject(nameof(GameControlsProvider)).AddComponent<GameControlsProvider>();
                }

                return instance;
            }
        }

        public static GameControlsProvider InstanceOrNull => instance;

        public GameControls Controls { get; private set; }
        public InputMode CurrentMode { get; private set; } = InputMode.Gameplay;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            Controls = new GameControls();
            ApplyMode(InputMode.Gameplay);
        }

        private void OnDestroy()
        {
            if (instance != this)
            {
                return;
            }

            instance = null;
            Controls?.Disable();
            Controls?.Dispose();
        }

        public void SetInputMode(InputMode mode)
        {
            if (Controls == null || CurrentMode == mode)
            {
                return;
            }

            ApplyMode(mode);
        }

        public void SetGameplayMode() => SetInputMode(InputMode.Gameplay);

        public void SetConsoleMode() => SetInputMode(InputMode.Console);

        private void ApplyMode(InputMode mode)
        {
            CurrentMode = mode;

            switch (mode)
            {
                case InputMode.Console:
                    Controls.GameControl.Disable();
                    Controls.CameraControl.Disable();
                    Controls.DevTools.Disable();
                    Controls.Console.Enable();
                    break;
                case InputMode.Gameplay:
                default:
                    Controls.Console.Disable();
                    Controls.GameControl.Enable();
                    Controls.CameraControl.Enable();
                    Controls.DevTools.Enable();
                    break;
            }
        }
    }
}
