using System.IO;
using System.Text.Json;

namespace LabaPYAT
{
    public class PlayerSaver : ISaveList<CPlayerState>
    {
        private readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
        };

        public CPlayerState Load(string path)
        {
            if (!File.Exists(path)) return new CPlayerState();
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<CPlayerState>(json, options)
                   ?? new CPlayerState();
        }

        public void Save(CPlayerState data, string path)
        {
            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(path, json);
        }
    }
}