namespace Scena.Desktop.Diagnostics.Logging;

public interface IActivityLogger
{
    void Record(string action, string details);
}
