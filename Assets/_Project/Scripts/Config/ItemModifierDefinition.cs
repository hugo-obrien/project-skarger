using System;
using _Project.Scripts.Units.Stats;

namespace _Project.Scripts.Config
{
    [Serializable]
    public class ItemModifierDefinition
    {
        public string itemId;
        public string stat;
        public float value;

        public bool TryGetStat(out StatType result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(stat))
            {
                return false;
            }

            string candidate = stat.Trim();
            if (candidate.IndexOf(',') >= 0 || int.TryParse(candidate, out _))
            {
                return false;
            }

            if (!Enum.TryParse(candidate, true, out StatType parsed) ||
                !Enum.IsDefined(typeof(StatType), parsed))
            {
                return false;
            }

            result = parsed;
            return true;
        }
    }
}
