using LabaPYAT;
using System;
using System.Linq;
using System.Reflection;

namespace LabaPYAT
{
    public static class EnemyFactory
    {
        // Создать по строковому имени, например "CArmoredEnemy".
        public static IEnemy CreateEnemy(string typeName, params object[] args)
        {
            var type = Assembly.GetExecutingAssembly().GetTypes()
                .FirstOrDefault(t =>
                    t.Name == typeName
                    && typeof(IEnemy).IsAssignableFrom(t)
                    && !t.IsAbstract);

            if (type == null)
                throw new ArgumentException($"Неизвестный тип противника: {typeName}");

            var instance = Activator.CreateInstance(type, args);
            if (instance is not IEnemy enemy)
                throw new InvalidOperationException($"{typeName} не реализует IEnemy");
            return enemy;
        }

        // Удобная обёртка: имя типа противника берём из типа шаблона.
        // CNormalEnemyTemplate → CNormalEnemy, CArmoredEnemyTemplate → CArmoredEnemy и т.д.
        public static IEnemy CreateFromTemplate(CEnemyTemplate template, int stageLevel)
        {
            string templateName = template.GetType().Name;
            string enemyName = templateName.EndsWith("Template")
                ? templateName.Substring(0, templateName.Length - "Template".Length)
                : templateName;
            return CreateEnemy(enemyName, template, stageLevel);
        }
    }
}