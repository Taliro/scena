namespace Scena.Scenes.Model;

public readonly record struct SceneId
{
    public SceneId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A scene identifier cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    public static SceneId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString("D");
}

