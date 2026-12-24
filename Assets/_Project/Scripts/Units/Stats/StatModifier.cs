namespace _Project.Scripts.Units.Stats
{
    public struct StatModifier
    {
        public StatType stat;
        public float value;

        public StatModifier(StatType stat, float value)
        {
            this.stat = stat;
            this.value = value;
        }
    }
}
