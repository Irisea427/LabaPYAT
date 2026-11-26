using LabaPYAT;
using System;

namespace LabaPYAT
{
    // С шансом healChance лечится на healPercent от нанесённого урона.
    public class CHealingEnemyTemplate : CEnemyTemplate
    {
        private double healChance = 0.25;
        private double healPercent = 0.5;

        public double HealChance
        {
            get => healChance;
            set => healChance = value >= 0 ? Math.Min(value, 1) : 0.25;
        }
        public double HealPercent
        {
            get => healPercent;
            set => healPercent = value >= 0 ? Math.Min(value, 1) : 0.5;
        }

        public CHealingEnemyTemplate() : base() { }

        public CHealingEnemyTemplate(string name, string iconName, int baseLife,
            double lifeModifier, int baseGold, double goldModifier, double spawnChance,
            double healChance, double healPercent)
            : base(name, iconName, baseLife, lifeModifier, baseGold, goldModifier, spawnChance)
        { HealChance = healChance; HealPercent = healPercent; }
    }
}