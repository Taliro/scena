using System.Text.Json.Serialization;

namespace Scena.Scenes.Model;

public readonly record struct RoleId
{
    [JsonConstructor]
    public RoleId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim().ToLowerInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
