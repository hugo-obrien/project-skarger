using System;
using System.Collections.Generic;
using _Project.Scripts.Systems;
using _Project.Scripts.Units;
using _Project.Scripts.Utils;
using TMPro;
using UnityEngine;

namespace _Project.Scripts.UI.Console {
    public class DebugConsole : MonoBehaviour {
        private SelectionGroup cachedSelectionGroup;
        
        [Header("References")]
        [SerializeField] private ConsoleLogItemUI consoleLogItemUI;
        [SerializeField] private TMP_InputField inputField;

        [Header("Settings")] 
        
        [SerializeField] private float defaultDamage = 50f;
        [SerializeField] private GameObject consolePanel;

        private Dictionary<string, IConsoleCommand> commands;
        private bool isOpen;
        private bool isInitialized;
        
        private GameControls Controls => GameControlsProvider.Instance.Controls;

        public IReadOnlyCollection<IConsoleCommand> Commands => commands.Values;
        public bool IsOpen => isOpen;

        public SelectionGroup ActiveSelectionGroup
        {
            get
            {
                if (cachedSelectionGroup == null)
                {
                    cachedSelectionGroup = FindAnyObjectByType<SelectionGroup>();
                    if (cachedSelectionGroup == null)
                    {
                        LogToConsole("Selection group not found at scene");
                    }
                }

                return cachedSelectionGroup;
            }
            set => cachedSelectionGroup = value;
        }

        private void Awake() {
            DontDestroyOnLoad(gameObject);
            Initialize();
        }

        private void Update() {
            if (isOpen && GameControlsProvider.InstanceOrNull != null &&
                GameControlsProvider.InstanceOrNull.CurrentMode != InputMode.Console)
            {
                CloseConsole();
                return;
            }

            if (Controls.DevTools.ToggleConsole.WasPressedThisFrame()) {
                ToggleConsole();
                return;
            }

            if (isOpen && (Controls.Console.ToggleConsole.WasPressedThisFrame() ||
                           Controls.Console.CloseConsole.WasPressedThisFrame()))
            {
                ToggleConsole();
            }
        }

        private void OnDisable()
        {
            if (!isOpen) return;

            CloseConsole();
        }

        private void OnDestroy()
        {
            if (inputField != null)
            {
                inputField.onSubmit.RemoveListener(OnInputSubmitted);
            }
        }
        
        private void Initialize()
        {
            if (isInitialized)
            {
                return;
            }
            
            commands = new Dictionary<string, IConsoleCommand>(StringComparer.OrdinalIgnoreCase);
            
            RegisterCommand(new DamageCommand(this, defaultDamage));
            RegisterCommand(new SayCommand(this));
            RegisterCommand(new GiveCommand(this));
            RegisterCommand(new HelpCommand(this));

            isInitialized = true;
            
            inputField.onSubmit.AddListener(OnInputSubmitted);
            
            consolePanel.SetActive(false);
        }

        private void ToggleConsole()
        {
            if (isOpen)
            {
                CloseConsole();
                return;
            }

            OpenConsole();
        }

        private void OpenConsole()
        {
            isOpen = true;
            consolePanel.SetActive(true);
            GameControlsProvider.Instance.SetConsoleMode();
            inputField.ActivateInputField();
            inputField.Select();
        }

        private void CloseConsole()
        {
            isOpen = false;
            if (inputField != null)
            {
                inputField.DeactivateInputField();
            }

            if (consolePanel != null)
            {
                consolePanel.SetActive(false);
            }

            GameControlsProvider.InstanceOrNull?.SetGameplayMode();
        }

        public void RegisterCommand(IConsoleCommand command) {
            if (string.IsNullOrEmpty(command.Name)) return;
            
            commands[command.Name] = command;
            LogToConsole($"{command.Name} registered");
        }
        
        public void LogToConsole(string message, Color? color = null)
        {
            consoleLogItemUI?.AddLogEntry(message, color);
            if (color == Color.red)
            {
                Debug.LogError(message);
            }
            else if (color == Color.yellow)
            {
                Debug.LogWarning(message);
            }
            else
            {
                Debug.Log(message);
            }
        }
        
        private void OnInputSubmitted(string text)
        {
            if (isOpen)
            {
                ExecuteCommand(text);
            }
        }

        private void ExecuteCommand(string input) {
            if (string.IsNullOrWhiteSpace(input)) return;
            
            string[] parts = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string commandName = parts[0];
            string[] args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();

            if (commands.TryGetValue(commandName, out IConsoleCommand command))
            {
                try
                {
                    command.Execute(args);
                }
                catch (Exception ex)
                {
                    LogToConsole($"Execution error: {ex.Message}", Color.red);
                }
            }
            else
            {
                LogToConsole($"Unknown command: {commandName}. Enter help to get commands");
            }

            inputField.text = "";
            inputField.ActivateInputField();
        }
    }
}