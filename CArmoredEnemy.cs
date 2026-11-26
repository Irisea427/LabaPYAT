using LabaPYAT;
using System;
using System.Numerics;
using System.Windows.Documents;

namespace LabaPYAT
{
    public class CArmoredEnemy : CEnemy
    {
        private double armor;

        public CArmoredEnemy(CEnemyTemplate template, int stageLevel)
            : base(template, stageLevel)
        {
            if (template is CArmoredEnemyTemplate a) armor = a.Armor;
        }

        public override bool TakeDamage(BigNumber damage, out BigNumber prize)
        {
            prize = Gold;
            long effectivePercent = 100 - (long)Math.Round(armor);
            if (effectivePercent < 0) effectivePercent = 0;
            var effective = damage.MultiplyValue(effectivePercent).DivideValue(100);
            CurrentLife = CurrentLife.SubtractValue(effective);
            return IsDead;
        }
    }
}