using LabaPYAT;
using System;

namespace LabaPYAT
{
    public class CArmoredEnemyTemplate : CEnemyTemplate
    {
        private double armor = 25;
        public double Armor
        {
            get => armor;
            set => armor = value >= 0 ? Math.Min(value, 100) : 25;
        }

        public CArmoredEnemyTemplate() : base() { }

        public CArmoredEnemyTemplate(string name, string iconName, int baseLife,
            double lifeModifier, int baseGold, double goldModifier, double spawnChance, double armor)
            : base(name, iconName, baseLife, lifeModifier, baseGold, goldModifier, spawnChance)
        { Armor = armor; }
    }
}