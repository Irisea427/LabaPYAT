using LabaPYAT;
using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LabaPYAT
{
    public class EnemyTemplateConverter : JsonConverter<CEnemyTemplate>
    {
        public override CEnemyTemplate? Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            var root = doc.RootElement;

            if (!root.TryGetProperty("$type", out var typeEl))
                throw new JsonException("В JSON отсутствует поле $type");

            string typeName = typeEl.GetString() ?? "";
            var concrete = typeof(CEnemyTemplate).Assembly.GetTypes()
                .FirstOrDefault(t => t.Name == typeName
                    && typeof(CEnemyTemplate).IsAssignableFrom(t)
                    && !t.IsAbstract);

            if (concrete == null)
                throw new NotSupportedException($"Неизвестный тип шаблона: {typeName}");

            string json = root.GetRawText();
            return (CEnemyTemplate?)JsonSerializer.Deserialize(json, concrete, Inner(options));
        }

        public override void Write(Utf8JsonWriter writer, CEnemyTemplate value,
            JsonSerializerOptions options)
        {
            string typeName = value.GetType().Name;
            string json = JsonSerializer.Serialize(value, value.GetType(), Inner(options));
            using var doc = JsonDocument.Parse(json);

            writer.WriteStartObject();
            writer.WriteString("$type", typeName);
            foreach (var prop in doc.RootElement.EnumerateObject())
                prop.WriteTo(writer);
            writer.WriteEndObject();
        }

        // Копия options без нашего конвертера — на случай, если CanConvert начнёт
        // покрывать подтипы в будущих версиях .NET.
        private static JsonSerializerOptions Inner(JsonSerializerOptions outer)
        {
            var o = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = outer.PropertyNameCaseInsensitive,
                WriteIndented = outer.WriteIndented,
                AllowTrailingCommas = outer.AllowTrailingCommas,
                ReadCommentHandling = outer.ReadCommentHandling,
                NumberHandling = outer.NumberHandling,
            };
            foreach (var c in outer.Converters)
                if (c is not JsonConverter<CEnemyTemplate>)
                    o.Converters.Add(c);
            return o;
        }
    }
}