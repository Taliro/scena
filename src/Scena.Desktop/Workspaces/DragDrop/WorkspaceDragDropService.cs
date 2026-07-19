using Windows.ApplicationModel.DataTransfer;
using Scena.Desktop.Discovery;
using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.Workspaces.DragDrop;

public sealed class WorkspaceDragDropService(IObservedWindowSource observedWindows) : IWorkspaceDragDropService
{
    private const string KindProperty = "Scena.WorkspaceDrag.Kind";
    private const string IdentifierProperty = "Scena.WorkspaceDrag.Identifier";
    private const string ObservedWindowKind = "observed-window";
    private const string WorkspaceRoleKind = "workspace-role";

    public void StartObservedWindow(DataPackage data, ObservedWindowViewModel window)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(window);

        Write(data, ObservedWindowKind, window.Handle, DataPackageOperation.Copy);
    }

    public void StartWorkspaceRole(DataPackage data, WorkspaceRoleEditorViewModel role)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(role);

        Write(data, WorkspaceRoleKind, role.Id.Value.ToString(), DataPackageOperation.Move);
    }

    public bool CanDrop(DataPackageView data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return TryRead(data, out _, out _);
    }

    public bool Drop(
        DataPackageView data,
        WorkspaceEditorViewModel editor,
        WorkspaceRoleEditorViewModel? beforeRole = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(editor);
        if (!TryRead(data, out string kind, out string identifier))
        {
            return false;
        }

        WorkspaceRoleEditorViewModel? movedRole = kind switch
        {
            ObservedWindowKind => AddObservedWindow(editor, identifier),
            WorkspaceRoleKind => FindRole(editor, identifier),
            _ => null,
        };
        if (movedRole is null)
        {
            return false;
        }

        if (beforeRole is null)
        {
            editor.MoveToEnd(movedRole);
        }
        else
        {
            editor.MoveBefore(movedRole, beforeRole);
        }

        return true;
    }

    private static void Write(
        DataPackage data,
        string kind,
        string identifier,
        DataPackageOperation operation)
    {
        data.SetText(identifier);
        data.Properties[KindProperty] = kind;
        data.Properties[IdentifierProperty] = identifier;
        data.RequestedOperation = operation;
    }

    private static bool TryRead(
        DataPackageView data,
        out string kind,
        out string identifier)
    {
        kind = data.Properties.TryGetValue(KindProperty, out object? kindValue)
            ? kindValue as string ?? string.Empty
            : string.Empty;
        identifier = data.Properties.TryGetValue(IdentifierProperty, out object? identifierValue)
            ? identifierValue as string ?? string.Empty
            : string.Empty;
        return kind is ObservedWindowKind or WorkspaceRoleKind &&
               !string.IsNullOrWhiteSpace(identifier);
    }

    private WorkspaceRoleEditorViewModel? AddObservedWindow(
        WorkspaceEditorViewModel editor,
        string identifier)
    {
        ObservedWindowViewModel? window = observedWindows.AvailableWindows.FirstOrDefault(candidate =>
            string.Equals(candidate.Handle, identifier, StringComparison.OrdinalIgnoreCase));
        return window is null ? null : editor.AddObservedWindow(window);
    }

    private static WorkspaceRoleEditorViewModel? FindRole(
        WorkspaceEditorViewModel editor,
        string identifier) => editor.Roles.FirstOrDefault(role =>
            string.Equals(role.Id.Value.ToString(), identifier, StringComparison.OrdinalIgnoreCase));
}
