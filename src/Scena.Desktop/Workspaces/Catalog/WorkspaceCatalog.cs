using System.Collections.ObjectModel;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Workspaces.Model;
using Scena.Desktop.Localization;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Repository;

namespace Scena.Desktop.Workspaces.Catalog;

public sealed class WorkspaceCatalog(
    IWorkspaceRepository repository,
    ITextLocalizer text,
    IActivityLogger? activity = null) : IWorkspaceCatalog
{
    private WorkspaceTabViewModel? _activeTab;
    private bool _initialized;

    public event Action<Workspace>? ActiveWorkspaceChanged;

    public ObservableCollection<WorkspaceTabViewModel> Workspaces { get; } = [];

    public Workspace? ActiveWorkspace => _activeTab?.Workspace;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        IReadOnlyList<Workspace> workspaces = await repository.ListAsync(cancellationToken);
        if (workspaces.Count == 0)
        {
            Workspace initial = Workspace.Create(new WorkspaceName(text["DefaultWorkspaceName"]));
            await repository.SaveAsync(initial, cancellationToken);
            workspaces = [initial];
        }

        Replace(workspaces);
        await SelectAsync(Workspaces[0]);
        _initialized = true;
    }

    public Workspace CreateDraft() => Workspace.Create(new WorkspaceName(GetAvailableName()));

    public async Task AddAsync(Workspace workspace, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (Workspaces.Any(tab => tab.Workspace.Id == workspace.Id))
        {
            throw new InvalidOperationException(text["WorkspaceAlreadyExists"]);
        }

        EnsureShortcutAvailable(workspace);
        await repository.SaveAsync(workspace, cancellationToken);
        activity?.Record("Create workspace", $"workspace=\"{workspace.Name.Value}\"; id={workspace.Id}.");
        WorkspaceTabViewModel tab = CreateTab(workspace);
        Workspaces.Add(tab);
        await SelectAsync(tab);
    }

    public async Task SaveActiveAsync(Workspace workspace, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        WorkspaceTabViewModel activeTab = _activeTab
            ?? throw new InvalidOperationException(text["NoActiveWorkspace"]);
        if (activeTab.Workspace.Id != workspace.Id)
        {
            throw new InvalidOperationException(text["EditedWorkspaceMismatch"]);
        }

        EnsureShortcutAvailable(workspace);

        await repository.SaveAsync(workspace, cancellationToken);
        activity?.Record("Save workspace", $"workspace=\"{workspace.Name.Value}\"; id={workspace.Id}.");
        activeTab.Update(workspace);
        PublishActiveWorkspace(workspace);
    }

    public async Task<bool> DeleteActiveAsync(CancellationToken cancellationToken = default)
    {
        if (_activeTab is null)
        {
            return false;
        }

        WorkspaceTabViewModel removed = _activeTab;
        activity?.Record(
            "Delete workspace",
            $"workspace=\"{removed.Workspace.Name.Value}\"; id={removed.Workspace.Id}.");
        await repository.DeleteAsync(removed.Workspace.Id, cancellationToken);
        Workspaces.Remove(removed);
        _activeTab = null;

        bool replacementCreated = Workspaces.Count == 0;
        WorkspaceTabViewModel next;
        if (replacementCreated)
        {
            Workspace replacement = await CreateStoredWorkspaceAsync(cancellationToken);
            next = CreateTab(replacement);
            Workspaces.Add(next);
        }
        else
        {
            next = Workspaces[0];
        }

        await SelectAsync(next);
        return replacementCreated;
    }

    private async Task<Workspace> CreateStoredWorkspaceAsync(CancellationToken cancellationToken)
    {
        Workspace workspace = Workspace.Create(new WorkspaceName(GetAvailableName()));
        await repository.SaveAsync(workspace, cancellationToken);
        return workspace;
    }

    private void EnsureShortcutAvailable(Workspace workspace)
    {
        if (workspace.Shortcut is not null && Workspaces.Any(tab =>
                tab.Workspace.Id != workspace.Id && tab.Workspace.Shortcut == workspace.Shortcut))
        {
            throw new InvalidOperationException(
                text.Format("WorkspaceShortcutConflictFormat", workspace.Shortcut));
        }
    }

    private WorkspaceTabViewModel CreateTab(Workspace workspace) => new(workspace, SelectAsync);

    private Task SelectAsync(WorkspaceTabViewModel tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!Workspaces.Contains(tab))
        {
            throw new InvalidOperationException(text["WorkspaceNotInCatalog"]);
        }

        _activeTab = tab;
        foreach (WorkspaceTabViewModel workspace in Workspaces)
        {
            workspace.IsActive = false;
        }

        tab.IsActive = true;

        activity?.Record(
            "Select workspace",
            $"workspace=\"{tab.Workspace.Name.Value}\"; id={tab.Workspace.Id}.");

        PublishActiveWorkspace(tab.Workspace);
        return Task.CompletedTask;
    }

    private void PublishActiveWorkspace(Workspace workspace) => ActiveWorkspaceChanged?.Invoke(workspace);

    private string GetAvailableName()
    {
        int suffix = 1;
        string candidate;
        do
        {
            candidate = text.Format("NewSpaceNameFormat", suffix++);
        }
        while (Workspaces.Any(workspace =>
                   string.Equals(workspace.Name, candidate, StringComparison.OrdinalIgnoreCase)));

        return candidate;
    }

    private void Replace(IEnumerable<Workspace> workspaces)
    {
        Workspaces.Clear();
        foreach (Workspace workspace in workspaces)
        {
            Workspaces.Add(CreateTab(workspace));
        }
    }
}
