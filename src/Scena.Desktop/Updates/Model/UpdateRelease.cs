namespace Scena.Desktop.Updates.Model;

public sealed record UpdateRelease(
    Version Version,
    string Tag,
    Uri SetupUri,
    Uri ChecksumUri,
    string SetupFileName);
