using LabaPYAT;
using System;

namespace LabaPYAT
{
    // Укорачивающийся: с каждым ударом дополнительно теряет % от базового HP.
    public class CShrinkingEnemyTemplate : CEnemyTemplate
    {
        private double shrinkRate = 5;
        public double ShrinkRate
        {
            get => shrinkRate;
            set => shrinkRate = value >= 0 ? Math.Min(value, 100) : 5;
        }

        public CShrinkingEnemyTemplate() : base() { }

        public CShrinkingEnemyTemplate(string name, string iconName, int baseLife,
            double lifeModifier, int baseGold, double goldModifier, double spawnChance, double shrinkRate)
            : base(name, iconName, baseLife, lifeModifier, baseGold, goldModifier, spawnChance)
        { ShrinkRate = shrinkRate; }
    }
}