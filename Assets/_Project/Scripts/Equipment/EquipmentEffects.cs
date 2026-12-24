using System.Collections.Generic;
using _Project.Scripts.Config;
using _Project.Scripts.Items;
using _Project.Scripts.Units.Stats;
using UnityEngine;

namespace _Project.Scripts.Equipment
{
    public struct StatsBaseline
    {
        public float maxHealth;
        public float walkSpeed;
        public float runSpeed;
        public float acceleration;
        public float turnSpeed;

        public static StatsBaseline Capture(UnitStats stats)
        {
            if (stats == null)
            {
                return default;
            }

            return new StatsBaseline
            {
                maxHealth = stats.maxHealth,
                walkSpeed = stats.walkSpeed,
                runSpeed = stats.runSpeed,
                acceleration = stats.acceleration,
                turnSpeed = stats.turnSpeed
            };
        }
    }

    public static class EquipmentEffects
    {
        public const float MinMaxHealth = UnitStats.MinMaxHealth;
        public const float MinSpeed = UnitStats.MinSpeed;

        public static IReadOnlyDictionary<StatType, float> GetAllModifiers(IEnumerable<Item> equipped,
            ConfigDatabase database)
        {
            var sums = new Dictionary<StatType, float>();
            if (equipped == null || database == null)
            {
                return sums;
            }

            foreach (Item item in equipped)
            {
                if (item == null || item.Definition == null)
                {
                    continue;
                }

                foreach (StatModifier modifier in database.ItemModifiers.Get(item.Id))
                {
                    sums.TryGetValue(modifier.stat, out float current);
                    sums[modifier.stat] = current + modifier.value;
                }
            }

            return sums;
        }

        public static float Sum(IEnumerable<Item> equipped, ConfigDatabase database, StatType stat)
        {
            IReadOnlyDictionary<StatType, float> sums = GetAllModifiers(equipped, database);
            return sums.TryGetValue(stat, out float value) ? value : 0f;
        }

        public static void Apply(UnitStats target, StatsBaseline baseline, IReadOnlyDictionary<StatType, float> sums)
        {
            if (target == null)
            {
                return;
            }

            target.maxHealth = Mathf.Max(MinMaxHealth,
                baseline.maxHealth + Get(sums, StatType.MaxHealth));
            target.walkSpeed = Mathf.Max(MinSpeed,
                baseline.walkSpeed + Get(sums, StatType.WalkSpeed));
            target.runSpeed = Mathf.Max(MinSpeed,
                baseline.runSpeed + Get(sums, StatType.RunSpeed));
            target.acceleration = Mathf.Max(0f,
                baseline.acceleration + Get(sums, StatType.Acceleration));
            target.turnSpeed = Mathf.Max(0f,
                baseline.turnSpeed + Get(sums, StatType.TurnSpeed));
        }

        private static float Get(IReadOnlyDictionary<StatType, float> sums, StatType stat)
        {
            if (sums == null)
            {
                return 0f;
            }

            return sums.TryGetValue(stat, out float value) ? value : 0f;
        }
    }
}
