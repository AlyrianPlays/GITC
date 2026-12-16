using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    // "text" or { "en": "text", "es": "texto", "fr": "texte" }
    internal class LocalizedTextConverter : JsonConverter<LocalizedText>
    {
        public override LocalizedText Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
                return new LocalizedText(reader.GetString());
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException("expected text, or an object with one text per language");
            LocalizedText text = new LocalizedText();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                string language = reader.GetString();
                reader.Read();
                if (reader.TokenType != JsonTokenType.String)
                    throw new JsonException("the '" + language + "' text must be a string");
                text.texts[language] = reader.GetString();
            }
            return text;
        }

        public override void Write(Utf8JsonWriter writer, LocalizedText value, JsonSerializerOptions options)
        {
            if (value.isPlain)
            {
                writer.WriteStringValue(value.ToString());
                return;
            }
            writer.WriteStartObject();
            foreach (KeyValuePair<string, string> kv in value.texts)
                writer.WriteString(kv.Key, kv.Value);
            writer.WriteEndObject();
        }
    }
}
