using Scena.Desktop.Programs.Icons;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces;

public sealed class WorkspaceInterventionViewModel
{
    public WorkspaceInterventionViewModel(WorkspaceRole role, IProgramIconProvider iconProvider)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (role.Intervention is null)
        {
            throw new ArgumentException("Le rôle doit être une intervention ponctuelle.", nameof(role));
        }

        Role = role;
        Icon = iconProvider.GetIcon(role.Program.ExecutablePath ?? role.Program.LaunchTarget);
    }

    public WorkspaceRole Role { get; }

    public string Name => Role.Name.Value;

    public string Shortcut => Role.Intervention!.Shortcut.ToString();

    public object? Icon { get; }
}
