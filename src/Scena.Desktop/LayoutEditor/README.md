# Adaptive split editor

`AdaptiveSplitEditor` renders every pane from a `SplitMonitorViewModel`. Horizontal
layouts use resizable columns; vertical layouts use resizable rows. No transition
or animation is applied while a divider is dragged.

## Binding contract

```xml
<layoutEditor:AdaptiveSplitEditor
    Monitor="{x:Bind ViewModel.SplitMonitor, Mode=OneWay}"
    PaneTemplate="{StaticResource WorkspacePaneTemplate}"
    DividerThickness="8"
    LayoutChanged="OnSplitLayoutChanged" />
```

- `Monitor` is a dependency property and can use `Binding` or `x:Bind`.
- `PaneTemplate` receives one `SplitPaneViewModel` as its data context.
- `ResizeStrategy` defaults to `AdjacentPaneResizeStrategy`. Assign an injected
  `ISplitResizeStrategy`, such as `ProportionalGroupResizeStrategy`, in code or
  with a one-time `x:Bind`.
- `Layout` exposes the current immutable `AdaptiveSplitLayout`.
- `LayoutChanged` is raised after every effective drag delta and describes
  clamping as well as the requested and applied deltas.
- `LayoutChangedCallback` is the code-behind-free equivalent of the event.

`IWorkspaceSplitMonitorFactory.Create(workspace, monitor, slot)` orders the roles
from their `PlacementPreference`, normalizes their weights, maps every
`WorkspaceRoleId` to a stable `RoleId`, and creates the view model consumed by the
control.
