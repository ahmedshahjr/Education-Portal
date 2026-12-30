using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.Mcp.Tools;

/// <summary>Publishes a tool's input schema and reads its arguments, refusing unknown, missing and mistyped ones.</summary>
public static class McpArguments
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        NumberHandling = JsonNumberHandling.Strict,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    public static JsonElement Schema<TInput>()
    {
        var schema = (JsonObject)Options.GetJsonSchemaAsNode(
            typeof(TInput), new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true });
        schema["type"] = "object";
        schema["additionalProperties"] = false;
        return JsonSerializer.SerializeToElement(schema);
    }

    public static TInput Bind<TInput>(IReadOnlyDictionary<string, JsonElement> arguments)
        where TInput : class
    {
        var properties = Options.GetTypeInfo(typeof(TInput)).Properties;
        var wrong = arguments.Keys.Except(properties.Select(p => p.Name))
            .Concat(properties.Where(p => p.IsRequired && !arguments.ContainsKey(p.Name)).Select(p => p.Name))
            .ToArray();
        if (wrong.Length > 0)
        {
            throw Invalid(wrong);
        }

        try
        {
            return JsonSerializer.SerializeToElement(arguments).Deserialize<TInput>(Options)!;
        }
        catch (JsonException e)
        {
            throw Invalid(e.Path?.TrimStart('$', '.') ?? string.Empty);
        }
    }

    public static ValidationException Invalid(params string[] fields) =>
        new(fields.Select(field => new ValidationFailure(field, "Invalid value.")));
}
