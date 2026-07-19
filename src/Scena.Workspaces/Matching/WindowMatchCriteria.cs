namespace Scena.Workspaces.Matching;

public sealed record WindowMatchCriteria
{
    public WindowMatchCriteria(string? windowClass = null, string? titleContains = null)
    {
        WindowClass = Normalize(windowClass);
        TitleContains = Normalize(titleContains);

        if (WindowClass is null && TitleContains is null)
        {
            throw new ArgumentException("At least one window matching criterion is required.");
        }
    }

    public string? WindowClass { get; }

    public string? TitleContains { get; }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
