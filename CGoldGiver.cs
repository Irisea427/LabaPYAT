using System;
using System.Numerics;
using System.Windows;
using System.Windows.Media;

namespace LabaPYAT
{
    public class CGoldGiver : CCollectable
    {
        private BigNumber reward;

        public CGoldGiver(Point position, double size, double lifetime, int tier)
            : base(position, size, lifetime)
        {
            sprite.Fill = Brushes.Gold;
            long[] amounts = { 50, 100, 500 };
            reward = new BigNumber(amounts[Math.Min(tier, amounts.Length - 1)]);
        }

        public override string SoundName => "bonus.wav";
        public override string CollectMessage => $"Золото: +{reward}";

        public override bool OnClick(CPlayer player, CControllerBase controller, Point mousePosition)
        {
            if (!IsMouseOnObject(mousePosition)) return false;
            player.AddGold(reward);
            return true;
        }
    }
}