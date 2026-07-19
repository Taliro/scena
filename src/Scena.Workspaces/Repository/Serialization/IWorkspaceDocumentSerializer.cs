using Scena.Workspaces.Repository.Documents;

namespace Scena.Workspaces.Repository.Serialization;

internal interface IWorkspaceDocumentSerializer
{
    WorkspaceDocument Deserialize(string content);

    string Serialize(WorkspaceDocument document);
}
