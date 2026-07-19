using System.Text.Json;
using System.Text.Json.Serialization;
using Scena.Workspaces.Repository.Documents;

namespace Scena.Workspaces.Repository.Serialization;

internal sealed class JsonWorkspaceDocumentSerializer : IWorkspaceDocumentSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    public WorkspaceDocument Deserialize(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return JsonSerializer.Deserialize<WorkspaceDocument>(content, SerializerOptions)
            ?? throw new JsonException("The workspace document cannot be null.");
    }

    public string Serialize(WorkspaceDocument document)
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
