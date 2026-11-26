using LabaPYAT;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows;
using System.Windows.Shapes;

namespace LabaPYAT
{
    // Делегаты событий
    public delegate void SceneEvent(object sender, CControllerEventArgs e);
    public delegate void EnemyEvent(object sender, CEnemyEventArgs e);

    // Аргументы события сцены
    public class CControllerEventArgs : EventArgs
    {
        public Ellipse? Sprite { get; set; }
        public string Msg { get; set; } = "";

        public CControllerEventArgs(Ellipse? sprite)
        {
            Sprite = sprite;
        }
    }

    // Аргументы события противника
    public class CEnemyEventArgs : EventArgs
    {
        public IEnemy? Enemy { get; set; }
        public string Msg { get; set; } = "";

        public CEnemyEventArgs(IEnemy? enemy)
        {
            Enemy = enemy;
        }
    }

    public class CController : CControllerBase
    {
        private List<ActiveEffect> activeEffects = new List<ActiveEffect>();
        private Size sceneSize;
        private int stageLevel;
        private double elapsed;
        private double timeSinceSpawn;
        private double nextSpawnDelay;

        private const double FirstSpawnDelay = 5.0;
        private const double MinSpawnDelay = 2.0;
        private const double MaxSpawnDelay = 4.0;

        // События противника (Лаба 5)
        public event EnemyEvent? EnemySpawned;
        public event EnemyEvent? EnemyDamaged;
        public event SceneEvent? LogMessage;

        public IEnemy? CurrentEnemy { get; private set; }

        public CController(Size sceneSize)
        {
            this.sceneSize = sceneSize;
            nextSpawnDelay = FirstSpawnDelay;
        }

        public int StageLevel { get => stageLevel; set => stageLevel = value; }
        public void SetSceneSize(Size size) { sceneSize = size; }

        public override void AddActiveEffect(ActiveEffect e) => activeEffects.Add(e);

        public override void Update(double dt)
        {
            elapsed += dt;

            for (int i = activeEffects.Count - 1; i >= 0; i--)
                if (activeEffects[i].Update(dt)) activeEffects.RemoveAt(i);

            for (int i = objects.Count - 1; i >= 0; i--)
            {
                objects[i].Update(dt);
                if (objects[i].IsExpired)
                {
                    OnRemoveObject(objects[i].Sprite, "");
                    objects.RemoveAt(i);
                }
            }

            timeSinceSpawn += dt;
            if (timeSinceSpawn >= nextSpawnDelay)
            {
                timeSinceSpawn = 0;
                nextSpawnDelay = MinSpawnDelay + rng.NextDouble() * (MaxSpawnDelay - MinSpawnDelay);
                Spawn();
            }
        }

        private void Spawn()
        {
            double cw = sceneSize.Width > 1 ? sceneSize.Width : 220;
            double ch = sceneSize.Height > 1 ? sceneSize.Height : 200;
            double size = 25 + rng.NextDouble() * 20;
            double lifetime = 5 + rng.NextDouble() * 3;
            double cx = cw / 2.0, cy = ch / 2.0;
            double angle = rng.NextDouble() * Math.PI * 2.0;
            double radius = 55 + rng.NextDouble() * 35.0;

            double x = Math.Max(0, Math.Min(cw - size, cx + Math.Cos(angle) * radius - size / 2.0));
            double y = Math.Max(0, Math.Min(ch - size, cy + Math.Sin(angle) * radius - size / 2.0));

            Point pos = new Point(x, y);
            int tier = elapsed < 30 ? 0 : (elapsed < 60 ? 1 : 2);

            CCollectable c = rng.NextDouble() < 0.5
                ? new CGoldGiver(pos, size, lifetime, tier)
                : new CDamageBooster(pos, size, lifetime, tier);

            AddObject(c);
        }

        public double GetDamageMultiplier()
        {
            double m = 1.0;
            foreach (var e in activeEffects)
                if (e.Type == ActiveEffectType.Damage) m *= e.Value;
            return m;
        }

        // Создаёт нового противника — UI обновится через EnemySpawned
        public IEnemy? SpawnNextEnemy(CEnemyTemplateList list, Random rng)
        {
            var normalized = list.NormalizeChances();
            var template = list.FindByChance(normalized, rng.NextDouble());
            if (template == null) return null;

            try
            {
                CurrentEnemy = EnemyFactory.CreateFromTemplate(template, StageLevel);
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, new CControllerEventArgs(null) { Msg = "Ошибка: " + ex.Message });
                CurrentEnemy = null;
                return null;
            }

            EnemySpawned?.Invoke(this, new CEnemyEventArgs(CurrentEnemy));
            return CurrentEnemy;
        }

        // Урон — UI и лог обновляются через события
        public bool AttackCurrentEnemy(BigNumber damage, out BigNumber prize)
        {
            prize = new BigNumber(0);
            if (CurrentEnemy == null) return false;

            bool dead = CurrentEnemy.TakeDamage(damage, out prize);
            EnemyDamaged?.Invoke(this, new CEnemyEventArgs(CurrentEnemy));

            if (dead)
                LogMessage?.Invoke(this, new CControllerEventArgs(null)
                { Msg = $"Победа! +{prize} золота" });

            return dead;
        }
    }
}