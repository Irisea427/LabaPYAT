using LabaPYAT;
using System.Collections.Generic;
using System.Linq;

namespace LabaPYAT
{
    public class CEnemyTemplateList
    {
        private List<CEnemyTemplate> enemies = new List<CEnemyTemplate>();

        // Работаем через интерфейс — конкретную реализацию можно заменить одной строкой.
        private readonly ISaveList<List<CEnemyTemplate>> serializer = new JsonEnemySaver();

        public int Count => enemies.Count;

        public IReadOnlyList<CEnemyTemplate> All => enemies;

        public void Add(CEnemyTemplate template) => enemies.Add(template);

        public CEnemyTemplate? GetEnemyByName(string name) =>
            enemies.FirstOrDefault(e => e.Name == name);

        public void Delete(CEnemyTemplate template) => enemies.Remove(template);

        public void Replace(CEnemyTemplate old, CEnemyTemplate newTemplate)
        {
            int i = enemies.IndexOf(old);
            if (i < 0) return;
            enemies[i] = newTemplate;
        }

        public void Clear() => enemies.Clear();

        public List<CEnemyTemplate> NormalizeChances()
        {
            double sum = enemies.Sum(e => e.SpawnChance);
            if (sum <= 0) sum = 1;
            return enemies.Select(e => e.WithChance(e.SpawnChance / sum)).ToList();
        }

        public CEnemyTemplate? FindByChance(List<CEnemyTemplate> normalized, double roll)
        {
            if (normalized.Count == 0) return null;
            double sum = 0;
            foreach (var t in normalized)
            {
                sum += t.SpawnChance;
                if (sum >= roll) return t;
            }
            return normalized[normalized.Count - 1];
        }

        // Сохранение/загрузка через ISaveList
        public void SaveToJson(string path) => serializer.Save(enemies, path);

        public void LoadFromJson(string path)
        {
            var loaded = serializer.Load(path);
            enemies = loaded ?? new List<CEnemyTemplate>();
        }
    }
}