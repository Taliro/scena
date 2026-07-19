using Scena.Desktop.Updates.Model;

namespace Scena.Desktop.Updates.Prompt;

public interface IUpdateConsentPrompt
{
    Task<bool> RequestAsync(UpdateRelease release);
}
