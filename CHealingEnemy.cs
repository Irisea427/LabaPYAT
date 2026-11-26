using LabaPYAT;
using System;
using System.Numerics;
using System.Windows.Documents;

namespace LabaPYAT
{
    public class CHealingEnemy : CEnemy
    {
        private double healChance;
        private double healPercent;
        private static readonly Random rng = new Random();

        public CHealingEnemy(CEnemyTemplate template, int stageLevel)
            : base(template, stageLevel)
        {
            if (template is CHealingEnemyTemplate h)
            {
                healChance = h.HealChance;
                healPercent = h.HealPercent;
            }
        }

        public override bool TakeDamage(BigNumber damage, out BigNumber prize)
        {
            prize = Gold;

            // Сначала наносим урон
            CurrentLife = CurrentLife.SubtractValue(damage);

            // Если выжил — с шансом лечится на healPercent от нанесённого урона
            if (!IsDead && rng.NextDouble() < healChance)
            {
                long pct = (long)Math.Round(healPercent * 100);
                var heal = damage.MultiplyValue(pct).DivideValue(100);
                var newLife = CurrentLife.AddValue(heal);
                if (newLife.CompareTo(BaseLife) > 0) newLife = BaseLife.Clone();
                CurrentLife = newLife;
            }

            return IsDead;
        }
    }
}