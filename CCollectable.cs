using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace LabaPYAT
{
    public abstract class CCollectable
    {
        protected Point position;
        protected Size size;
        protected double lifetime;
        protected double age;
        protected Ellipse sprite;

        public CCollectable(Point position, double size, double lifetime)
        {
            this.position = position;
            this.size = new Size(size, size);
            this.lifetime = lifetime;
            this.age = 0;

            sprite = new Ellipse();
            sprite.Width = this.size.Width;
            sprite.Height = this.size.Height;
            sprite.HorizontalAlignment = HorizontalAlignment.Left;
            sprite.VerticalAlignment = VerticalAlignment.Top;
            sprite.RenderTransform = new TranslateTransform(position.X, position.Y);
            sprite.StrokeThickness = 2;
            sprite.Stroke = Brushes.Black;
        }

        public Ellipse Sprite => sprite;
        public bool IsExpired => age >= lifetime;
        public virtual string SoundName => "hit.wav";
        public virtual string CollectMessage => "Сфера";

        public void Update(double dt)
        {
            age += dt;
            sprite.Opacity = Math.Max(0, 1.0 - age / lifetime);
        }

        public bool IsMouseOnObject(Point mousePosition)
        {
            double cx = position.X + size.Width / 2.0;
            double cy = position.Y + size.Height / 2.0;
            double r = size.Width / 2.0;
            double dx = mousePosition.X - cx;
            double dy = mousePosition.Y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        public abstract bool OnClick(CPlayer player, CControllerBase controller, Point mousePosition);
    }
}