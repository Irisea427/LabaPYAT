namespace LabaPYAT
{
    public abstract class CEnemyTemplate
    {
        private string name = "unknown";

        public string Name
        {
            get => name;
            set => name = string.IsNullOrWhiteSpace(value) ? "unknown" : value;
        }

        public string IconName { get; set; } = "";
        public int BaseLife { get; set; }
        public double LifeModifier { get; set; } = 1.0;
        public int BaseGold { get; set; }
        public double GoldModifier { get; set; } = 1.0;
        public double SpawnChance { get; set; } = 1.0;

        public string TypeLabel
        {
            get
            {
                string t = GetType().Name;
                if (t.StartsWith("C")) t = t.Substring(1);
                if (t.EndsWith("EnemyTemplate"))
                    t = t.Substring(0, t.Length - "EnemyTemplate".Length);
                return t;
            }
        }

        protected CEnemyTemplate() { }

        protected CEnemyTemplate(string name, string iconName, int baseLife,
            double lifeModifier, int baseGold, double goldModifier, double spawnChance)
        {
            Name = name; IconName = iconName; BaseLife = baseLife;
            LifeModifier = lifeModifier; BaseGold = baseGold;
            GoldModifier = goldModifier; SpawnChance = spawnChance;
        }

        // Копия с новым шансом. MemberwiseClone сохраняет конкретный подтип и все поля.
        public CEnemyTemplate WithChance(double newChance)
        {
            var clone = (CEnemyTemplate)MemberwiseClone();
            clone.SpawnChance = newChance;
            return clone;
        }

        public override string ToString() => $"[{TypeLabel}] {Name}";
    }
}