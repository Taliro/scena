using System.Text.Json;
using System.Text.Json.Nodes;

namespace Scena.Workspaces.Repository.Paths;

public static class LegacyWorkspaceStorageMigrator
{
    private static readonly JsonSerializerOptions OutputOptions = new() { WriteIndented = true };

    public static void Migrate(string destinationPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        if (File.Exists(destinationPath))
        {
            return;
        }

        string directory = Path.GetDirectoryName(destinationPath)
            ?? throw new InvalidOperationException("A workspace storage directory is required.");
        string legacyPath = Path.Combine(directory, string.Concat("work", "flows.json"));
        if (!File.Exists(legacyPath))
        {
            return;
        }

        JsonObject document = JsonNode.Parse(File.ReadAllText(legacyPath))?.AsObject()
            ?? throw new JsonException("The legacy workspace document cannot be null.");
        string legacyCollection = string.Concat("work", "flows");
        if (!document.Remove(legacyCollection, out JsonNode? workspaces))
        {
            throw new JsonException("The legacy workspace collection is missing.");
        }

        document["workspaces"] = workspaces;
        Directory.CreateDirectory(directory);
        string temporaryPath = string.Concat(destinationPath, ".migration.tmp");
        File.WriteAllText(temporaryPath, string.Concat(document.ToJsonString(OutputOptions), "\n"));
        File.Move(temporaryPath, destinationPath, false);
    }
}
