using Scena.Workflows.Repository.Documents;

namespace Scena.Workflows.Repository.Serialization;

internal interface IWorkflowDocumentSerializer
{
    WorkflowDocument Deserialize(string content);

    string Serialize(WorkflowDocument document);
}
