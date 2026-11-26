using System;

namespace LabaPYAT
{
    public class CPlayer
    {
        private BigNumber gold;
        private BigNumber damage;
        private BigNumber upgradeCost;
        private double damageModifier;
        private double upgradeModifier;
        private int level;

        private CCooldown cooldown;
        private BigNumber cooldownUpgradeCost;

        public CPlayer()
        {
            gold = new BigNumber(0);
            damage = new BigNumber(10);
            upgradeCost = new BigNumber(100);
            damageModifier = 1.2;
            upgradeModifier = 1.2;
            level = 1;
            cooldown = new CCooldown(0.5);
            cooldownUpgradeCost = new BigNumber(150);
        }

        public BigNumber Gold => gold;
        public BigNumber Damage => damage;
        public BigNumber UpgradeCost => upgradeCost;
        public BigNumber CooldownUpgradeCost => cooldownUpgradeCost;
        public int Level => level;
        public CCooldown Cooldown => cooldown;

        public void AddGold(BigNumber amount) => gold = gold.AddValue(amount);

        public bool TryUpgrade()
        {
            if (gold.CompareTo(upgradeCost) < 0) return false;
            gold = gold.SubtractValue(upgradeCost);

            long dmgMul = (long)Math.Round(damageModifier * 100);
            damage = damage.MultiplyValue(dmgMul).DivideValue(100);

            long upMul = (long)Math.Round(upgradeModifier * 100);
            upgradeCost = upgradeCost.MultiplyValue(upMul).DivideValue(100).MultiplyValue(level);

            level++;
            return true;
        }

        public bool TryUpgradeCooldown()
        {
            if (gold.CompareTo(cooldownUpgradeCost) < 0) return false;
            gold = gold.SubtractValue(cooldownUpgradeCost);
            cooldown.ReduceDuration(0.05);
            cooldownUpgradeCost = cooldownUpgradeCost.MultiplyValue(150).DivideValue(100);
            return true;
        }

        public void ReduceCooldown(double amount) => cooldown.ReduceDuration(amount);

        // Сохранение/восстановление прогресса
        public CPlayerState Snapshot() => new CPlayerState
        {
            Gold = gold.ToString(),
            Damage = damage.ToString(),
            UpgradeCost = upgradeCost.ToString(),
            Level = level,
            CooldownUpgradeCost = cooldownUpgradeCost.ToString(),
            CooldownDuration = cooldown.Duration,
        };

        public void Restore(CPlayerState s)
        {
            gold = BigNumber.Parse(s.Gold);
            damage = BigNumber.Parse(s.Damage);
            upgradeCost = BigNumber.Parse(s.UpgradeCost);
            level = s.Level;
            cooldownUpgradeCost = BigNumber.Parse(s.CooldownUpgradeCost);
            cooldown = new CCooldown(s.CooldownDuration);
        }
    }
}