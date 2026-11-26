using System;
using System.Numerics;

namespace LabaPYAT
{
    public abstract class CEnemy : IEnemy
    {
        public string Name { get; protected set; } = "";
        public string TypeLabel { get; protected set; } = "";
        public string IconName { get; protected set; } = "";
        public BigNumber BaseLife { get; protected set; } = new BigNumber(1);
        public BigNumber CurrentLife { get; protected set; } = new BigNumber(1);
        public BigNumber Gold { get; protected set; } = new BigNumber(0);
        public bool IsDead => CurrentLife.IsZero;

        protected CEnemy(CEnemyTemplate template, int stageLevel)
        {
            Name = template.Name;
            TypeLabel = template.TypeLabel;
            IconName = template.IconName;

            long lifeMul = (long)Math.Round(template.LifeModifier * 100);
            long goldMul = (long)Math.Round(template.GoldModifier * 100);

            var scaledLife = new BigNumber(template.BaseLife);
            var scaledGold = new BigNumber(template.BaseGold);
            for (int i = 0; i < stageLevel; i++)
            {
                scaledLife = scaledLife.MultiplyValue(lifeMul).DivideValue(100);
                scaledGold = scaledGold.MultiplyValue(goldMul).DivideValue(100);
            }

            BaseLife = scaledLife;
            CurrentLife = scaledLife.Clone();
            Gold = scaledGold;
        }

        public virtual bool TakeDamage(BigNumber damage, out BigNumber prize)
        {
            prize = Gold;
            CurrentLife = CurrentLife.SubtractValue(damage);
            return IsDead;
        }
    }
}