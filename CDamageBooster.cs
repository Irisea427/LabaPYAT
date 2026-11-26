using System;
using System.Windows;
using System.Windows.Media;

namespace LabaPYAT
{
    public class CDamageBooster : CCollectable
    {
        private double multiplier;

        public CDamageBooster(Point position, double size, double lifetime, int tier)
            : base(position, size, lifetime)
        {
            sprite.Fill = Brushes.Crimson;
            multiplier = 2 + Math.Min(tier, 2);
        }

        public override string SoundName => "bonus.wav";
        public override string CollectMessage => $"Бонус урона: x{multiplier}";

        public override bool OnClick(CPlayer player, CControllerBase controller, Point mousePosition)
        {
            if (!IsMouseOnObject(mousePosition)) return false;
            controller.AddActiveEffect(new ActiveEffect(ActiveEffectType.Damage, multiplier, 5.0));
            return true;
        }
    }
}