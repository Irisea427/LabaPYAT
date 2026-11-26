namespace LabaPYAT
{
    public enum ActiveEffectType { Damage }

    public class ActiveEffect
    {
        public ActiveEffectType Type { get; set; }
        public double Value { get; set; }
        public double Remaining { get; set; }

        public ActiveEffect(ActiveEffectType type, double value, double duration)
        { Type = type; Value = value; Remaining = duration; }

        public bool Update(double dt)
        {
            Remaining -= dt;
            return Remaining <= 0;
        }
    }
}