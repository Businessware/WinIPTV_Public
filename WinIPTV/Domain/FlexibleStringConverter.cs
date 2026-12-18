// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;

namespace WinIPTV.Domain
{
    public class FlexibleStringConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => ReadNumber(ref reader),
                JsonTokenType.True => bool.TrueString,
                JsonTokenType.False => bool.FalseString,
                JsonTokenType.Null => null,
                _ => throw new JsonException($"Unexpected token type: {reader.TokenType}")
            };

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
            => writer.WriteStringValue(value);

        private static string ReadNumber(ref Utf8JsonReader reader)
        {
            if (reader.TryGetInt64(out var integerValue))
            {
                return integerValue.ToString(CultureInfo.InvariantCulture);
            }

            if (reader.TryGetDecimal(out var decimalValue))
            {
                return decimalValue.ToString(CultureInfo.InvariantCulture);
            }

            return reader.GetDouble().ToString(CultureInfo.InvariantCulture);
        }
    }
}
