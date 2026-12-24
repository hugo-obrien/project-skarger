using _Project.Scripts.Config;
using _Project.Scripts.Items;
using _Project.Scripts.Units;
using _Project.Scripts.Utils;
using UnityEngine;
using ItemsInventory = _Project.Scripts.Items.Inventory;

namespace _Project.Scripts.UI.Console {
    public interface IConsoleCommand {
        string Name { get; }
        string Description { get; }
        void Execute(string[] args);
    }
    
    public class HelpCommand : IConsoleCommand
    {
        private readonly DebugConsole console;

        public HelpCommand(DebugConsole console)
        {
            this.console = console;
        }

        public string Name => "help";
        public string Description => "List of available commands";

        public void Execute(string[] args)
        {
            console.LogToConsole("=== Available commands ===", Color.cyan);
            foreach (var command in console.Commands)
            {
                console.LogToConsole($"{command.Name} - {command.Description}");
            }
            console.LogToConsole("=== === ===", Color.cyan);
        }
    }
    
    public class DamageCommand : IConsoleCommand {

        private readonly DebugConsole console;
        private readonly float defaultDamage;

        public DamageCommand(DebugConsole console, float defaultDamage = 50f) {
            this.console = console;
            this.defaultDamage = defaultDamage;
        }

        public string Name => "damage";
        public string Description => "Deal the damage to selected units";
        
        public void Execute(string[] args)
        {
            var selectionGroup = console.ActiveSelectionGroup;
            if (selectionGroup.SelectedUnits.Count == 0) {
                LogUtil.Info("DamageCommand", "Execute", "No units selected");
                return;
            }

            float damageAmount = defaultDamage;
            if (args.Length > 0  && float.TryParse(args[0], out float parsedDamage)) {
                damageAmount = parsedDamage;
            }

            int affectedCount = 0;
            foreach (var unit in selectionGroup.SelectedUnits) {
                if (unit != null && !unit.IsDead) {
                    // Пока в causer будет null, но потом можно смеху ради будет добавить реакцию юнитов на читы
                    unit.TakeDamage(damageAmount, null, Vector3.zero);
                    affectedCount++;
                }
            }
            
            console.LogToConsole($"damage {damageAmount}");
            LogUtil.Info("DamageCommand", "Execute", $"Afflicted {damageAmount} to {affectedCount} units");
        }
    }
    
    public class SayCommand : IConsoleCommand {

        private readonly DebugConsole console;
        private readonly string defaultMessage;

        public SayCommand(DebugConsole console, string defaultMessage = "Hello, world!") {
            this.console = console;
            this.defaultMessage = defaultMessage;
        }

        public string Name => "message";
        public string Description => "Make selected units say something";
        
        public void Execute(string[] args)
        {
            var selectionGroup = console.ActiveSelectionGroup;
            if (selectionGroup.SelectedUnits.Count == 0) {
                LogUtil.Info("SayCommand", "Execute", "No units selected");
                return;
            }
            
            var message = args.Length > 0 ? args[0] : defaultMessage;

            foreach (var unit in selectionGroup.SelectedUnits) {
                if (unit != null && !unit.IsDead) {
                    unit.SaySomething(message);
                }
            }
            
            LogUtil.Info("DamageCommand", "Execute", $"Someone say {message}");
        }
    }

    public class GiveCommand : IConsoleCommand
    {
        private readonly DebugConsole console;

        public GiveCommand(DebugConsole console)
        {
            this.console = console;
        }

        public string Name => "give";
        public string Description => "Give item to first selected player unit: give <itemId> [count]";

        public void Execute(string[] args)
        {
            if (args.Length == 0)
            {
                console.LogToConsole("Usage: give <itemId> [count]", Color.yellow);
                return;
            }

            string itemId = args[0];
            int count = 1;
            if (args.Length > 1 && (!int.TryParse(args[1], out count) || count <= 0))
            {
                console.LogToConsole($"Invalid count '{args[1]}'", Color.red);
                return;
            }

            var selectionGroup = console.ActiveSelectionGroup;
            Unit target = null;
            if (selectionGroup != null)
            {
                foreach (var unit in selectionGroup.GetPlayerControlledUnits())
                {
                    if (unit != null && !unit.IsDead && unit.GetComponent<ItemsInventory>() != null)
                    {
                        target = unit;
                        break;
                    }
                }
            }

            if (target == null)
            {
                console.LogToConsole("No selected living player unit with inventory", Color.yellow);
                return;
            }

            if (!GameConfig.Database.Items.TryGet(itemId, out ItemDefinition definition))
            {
                console.LogToConsole($"Unknown item '{itemId}'", Color.red);
                return;
            }

            ItemsInventory inventory = target.GetComponent<ItemsInventory>();
            if (!inventory.TryAdd(definition, count))
            {
                console.LogToConsole($"Cannot add {count} x {itemId} (inventory full?)", Color.yellow);
                return;
            }

            console.LogToConsole($"Gave {count} x {itemId} to {target.name}");
        }
    }
}