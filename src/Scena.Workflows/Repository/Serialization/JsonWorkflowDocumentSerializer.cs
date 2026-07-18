using System.Text.Json;
using System.Text.Json.Serialization;
using Scena.Workflows.Repository.Documents;

namespace Scena.Workflows.Repository.Serialization;

internal sealed class JsonWorkflowDocumentSerializer : IWorkflowDocumentSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    public WorkflowDocument Deserialize(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return JsonSerializer.Deserialize<WorkflowDocument>(content, SerializerOptions)
            ?? throw new JsonException("The workflow document cannot be null.");
    }

    public string Serialize(WorkflowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return string.Concat(JsonSerializer.Serialize(document, SerializerOptions), "\n");
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        JsonSerializerOptions options = new()
        {
            AllowTrailingCommas = false,
            PropertyNameCaseInsensitive = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        };
        options.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        return options;
    }
}
