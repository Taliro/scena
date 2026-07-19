using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;
using Scena.Workspaces.Repository.Documents;
using Scena.Workspaces.Repository.Documents.Details;

namespace Scena.Workspaces.Repository.Serialization;

internal static class WorkspaceDocumentMapper
{
    public static WorkspaceDocument ToDocument(IEnumerable<Workspace> workspaces)
    {
        ArgumentNullException.ThrowIfNull(workspaces);
        return new WorkspaceDocument(
            WorkspaceDocument.CurrentSchemaVersion,
            workspaces.Select(ToDocumentItem).ToArray());
    }

    public static IReadOnlyList<Workspace> ToWorkspaces(WorkspaceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion != WorkspaceDocument.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Workspace schema version {document.SchemaVersion} is not supported. " +
                $"Expected version {WorkspaceDocument.CurrentSchemaVersion}.");
        }

        ArgumentNullException.ThrowIfNull(document.Workspaces);
        return document.Workspaces.Select(ToWorkspace).ToArray();
    }

    private static WorkspaceDocumentItem ToDocumentItem(Workspace workspace) =>
        new(
            workspace.Id.Value,
            workspace.Name.Value,
            workspace.Roles.Select(ToRoleDocument).ToArray(),
            workspace.Shortcut is null
                ? null
                : new ShortcutDocument(workspace.Shortcut.Modifiers, workspace.Shortcut.Key));

    private static WorkspaceRoleDocument ToRoleDocument(WorkspaceRole role) =>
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

    private static Workspace ToWorkspace(WorkspaceDocumentItem document)
    {
        ArgumentNullException.ThrowIfNull(document.Roles);
        return new Workspace(
            new WorkspaceId(document.Id),
            new WorkspaceName(document.Name),
            document.Roles.Select(ToRole),
            document.Shortcut is null
                ? null
                : new KeyboardShortcut(document.Shortcut.Modifiers, document.Shortcut.Key));
    }

    private static WorkspaceRole ToRole(WorkspaceRoleDocument document)
    {
        ArgumentNullException.ThrowIfNull(document.Program);
        ArgumentNullException.ThrowIfNull(document.Placement);
        return new WorkspaceRole(
            new WorkspaceRoleId(document.Id),
            new WorkspaceRoleName(document.Name),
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
