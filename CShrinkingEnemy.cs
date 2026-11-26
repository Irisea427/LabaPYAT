using LabaPYAT;
using System;
using System.Numerics;
using System.Windows.Documents;

namespace LabaPYAT
{
    public class CShrinkingEnemy : CEnemy
    {
        private double shrinkRate;

        public CShrinkingEnemy(CEnemyTemplate template, int stageLevel)
            : base(template, stageLevel)
        {
            if (template is CShrinkingEnemyTemplate s) shrinkRate = s.ShrinkRate;
        }

        public override bool TakeDamage(BigNumber damage, out BigNumber prize)
        {
            prize = Gold;
            CurrentLife = CurrentLife.SubtractValue(damage);

            // Дополнительная "усадка" — % от базового HP при каждом ударе
            long pct = (long)Math.Round(shrinkRate);
            var extra = BaseLife.MultiplyValue(pct).DivideValue(100);
            CurrentLife = CurrentLife.SubtractValue(extra);
            return IsDead;
        }
    }
}