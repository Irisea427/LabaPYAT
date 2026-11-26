using LabaPYAT;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LabaPYAT
{
    public class JsonEnemySaver : ISaveList<List<CEnemyTemplate>>
    {
        private readonly JsonSerializerOptions options;

        public JsonEnemySaver()
        {
            options = new JsonSerializerOptions
            {
                WriteIndented = true,
            };
            options.Converters.Add(new EnemyTemplateConverter());
        }

        public List<CEnemyTemplate> Load(string path)
        {
            if (!File.Exists(path)) return new List<CEnemyTemplate>();
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<CEnemyTemplate>>(json, options)
                   ?? new List<CEnemyTemplate>();
        }

        public void Save(List<CEnemyTemplate> data, string path)
        {
            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(path, json);
        }
    }
}