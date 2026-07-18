using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Matching;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;
using Scena.Workflows.Repository.Documents;
using Scena.Workflows.Repository.Documents.Details;

namespace Scena.Workflows.Repository.Serialization;

internal static class WorkflowDocumentMapper
{
    public static WorkflowDocument ToDocument(IEnumerable<Workflow> workflows)
    {
        ArgumentNullException.ThrowIfNull(workflows);
        return new WorkflowDocument(
            WorkflowDocument.CurrentSchemaVersion,
            workflows.Select(ToDocumentItem).ToArray());
    }

    public static IReadOnlyList<Workflow> ToWorkflows(WorkflowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion != WorkflowDocument.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Workflow schema version {document.SchemaVersion} is not supported. " +
                $"Expected version {WorkflowDocument.CurrentSchemaVersion}.");
        }

        ArgumentNullException.ThrowIfNull(document.Workflows);
        return document.Workflows.Select(ToWorkflow).ToArray();
    }

    private static WorkflowDocumentItem ToDocumentItem(Workflow workflow) =>
        new(
            workflow.Id.Value,
            workflow.Name.Value,
            workflow.Roles.Select(ToRoleDocument).ToArray(),
            workflow.Shortcut is null
                ? null
                : new ShortcutDocument(workflow.Shortcut.Modifiers, workflow.Shortcut.Key));

    private static WorkflowRoleDocument ToRoleDocument(WorkflowRole role) =>
        new(
            role.Id.Value,
            role.Name.Value,
            ToProgramDocument(role.Program),
            ToPlacementDocument(role.Placement),
            role.Intervention is null
                ? null
                : new InterventionDocument(
                    role.Intervention.Shortcut.Modifiers,
                    role.Intervention.Shortcut.Key));

    private static ProgramDocument ToProgramDocument(ProgramReference program) =>
        new(
            program.Id.Value,
            program.DisplayName,
            program.LaunchTarget,
            program.Origin,
            program.LaunchKind,
            program.ExecutablePath,
            program.WindowMatch is null
                ? null
                : new WindowMatchDocument(
                    program.WindowMatch.WindowClass,
                    program.WindowMatch.TitleContains));

    private static PlacementDocument ToPlacementDocument(PlacementPreference placement) =>
        new(
            placement.Monitor.Value,
            placement.Slot.Value,
            placement.Order,
            placement.Orientation,
            placement.Weight);

    private static Workflow ToWorkflow(WorkflowDocumentItem document)
    {
        ArgumentNullException.ThrowIfNull(document.Roles);
        return new Workflow(
            new WorkflowId(document.Id),
            new WorkflowName(document.Name),
            document.Roles.Select(ToRole),
            document.Shortcut is null
                ? null
                : new KeyboardShortcut(document.Shortcut.Modifiers, document.Shortcut.Key));
    }

    private static WorkflowRole ToRole(WorkflowRoleDocument document)
    {
        ArgumentNullException.ThrowIfNull(document.Program);
        ArgumentNullException.ThrowIfNull(document.Placement);
        return new WorkflowRole(
            new WorkflowRoleId(document.Id),
            new WorkflowRoleName(document.Name),
            ToProgram(document.Program),
            ToPlacement(document.Placement),
            document.Intervention is null
                ? null
                : new InterventionSettings(
                    new KeyboardShortcut(
                        document.Intervention.Modifiers,
                        document.Intervention.Key)));
    }

    private static ProgramReference ToProgram(ProgramDocument document) =>
        new(
            new ProgramId(document.Id),
            document.DisplayName,
            document.LaunchTarget,
            document.Origin,
            document.LaunchKind,
            document.ExecutablePath,
            document.WindowMatch is null
                ? null
                : new WindowMatchCriteria(
                    document.WindowMatch.WindowClass,
                    document.WindowMatch.TitleContains));

    private static PlacementPreference ToPlacement(PlacementDocument document) =>
        new(
            new MonitorTarget(document.Monitor),
            new LayoutSlotId(document.Slot),
            document.Order,
            document.Orientation,
            document.Weight);
}
