using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    // Reads a JSON object into a string map, accepting numbers and true/false as well as strings, so mission authors can
    // write { "seconds": 10 } instead of { "seconds": "10" }
    internal class LooseStringMapConverter : JsonConverter<Dictionary<string, string>>
    {
        public override Dictionary<string, string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException("expected an object");
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                string key = reader.GetString();
                reader.Read();
                switch (reader.TokenType)
                {
                    case JsonTokenType.String:
                        map[key] = reader.GetString();
                        break;
                    case JsonTokenType.Number:
                        map[key] = reader.GetDouble().ToString(CultureInfo.InvariantCulture);
                        break;
                    case JsonTokenType.True:
                    case JsonTokenType.False:
                        map[key] = reader.GetBoolean() ? "true" : "false";
                        break;
                    case JsonTokenType.StartObject:
                        // One text per language: kept as text.en, text.es... (MissionEvent.TextArg picks one)
                        LocalizedText text = JsonSerializer.Deserialize<LocalizedText>(ref reader, options);
                        foreach (KeyValuePair<string, string> kv in text.texts)
                            map[key + "." + kv.Key] = kv.Value;
                        break;
                    default:
                        throw new JsonException("'" + key + "' must be text, a number, true/false or one text per language");
                }
            }
            return map;
        }

        public override void Write(Utf8JsonWriter writer, Dictionary<string, string> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            foreach (KeyValuePair<string, string> kv in value)
                writer.WriteString(kv.Key, kv.Value);
            writer.WriteEndObject();
        }
    }
}
