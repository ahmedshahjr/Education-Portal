using System.Text.Json;
using System.Text.Json.Serialization;

namespace EducationPortal.Web.Mcp;

/// <summary>Cuts every string a tool returns at 200 characters, so one record cannot flood a client (ADR-029).</summary>
internal sealed class McpTextLimitConverter : JsonConverter<string>
{
    public const int MaxLength = 200;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString();

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Length <= MaxLength ? value : value[..MaxLength]);
}
