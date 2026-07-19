namespace Scena.Desktop.Updates.Versions;

public sealed class AssemblyCurrentVersionProvider : ICurrentVersionProvider
{
    public Version Current { get; } = typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);
}
