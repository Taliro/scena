namespace Scena.Desktop.Programs.Launching;

public interface IExecutableLaunchTargetResolver
{
    string Resolve(string target);
}
