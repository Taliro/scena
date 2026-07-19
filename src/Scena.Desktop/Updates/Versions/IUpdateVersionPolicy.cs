namespace Scena.Desktop.Updates.Versions;

public interface IUpdateVersionPolicy
{
    bool IsNewer(Version candidate, Version current);
}
