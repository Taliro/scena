using Scena.Desktop.Interventions.Hotkeys.Mapping;

namespace Scena.Core.Tests.Desktop.Hotkeys;

public sealed class WindowsShortcutKeyMapperTests
{
    private readonly WindowsShortcutKeyMapper _mapper = new();

    [Theory]
    [InlineData("a", 0x41u)]
    [InlineData("Z", 0x5Au)]
    [InlineData("0", 0x30u)]
    [InlineData("9", 0x39u)]
    public void MapsLettersAndDigits(string key, uint expected)
    {
        Assert.True(_mapper.TryMap(key, out uint actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("F1", 0x70u)]
    [InlineData("f12", 0x7Bu)]
    [InlineData("F24", 0x87u)]
    public void MapsFunctionKeys(string key, uint expected)
    {
        Assert.True(_mapper.TryMap(key, out uint actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Escape", 0x1Bu)]
    [InlineData("Échap", 0x1Bu)]
    [InlineData("Page Up", 0x21u)]
    [InlineData("Arrow_Left", 0x25u)]
    [InlineData("Print-Screen", 0x2Cu)]
    [InlineData("Media Play Pause", 0xB3u)]
    [InlineData("-", 0xBDu)]
    public void MapsNamedKeysAndAliases(string key, uint expected)
    {
        Assert.True(_mapper.TryMap(key, out uint actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Numpad0", 0x60u)]
    [InlineData("Num9", 0x69u)]
    [InlineData("NumpadDivide", 0x6Fu)]
    public void MapsNumpadKeys(string key, uint expected)
    {
        Assert.True(_mapper.TryMap(key, out uint actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("F0")]
    [InlineData("F25")]
    [InlineData("NotAWindowsKey")]
    public void RejectsUnmappableKeys(string? key)
    {
        Assert.False(_mapper.TryMap(key, out uint virtualKey));
        Assert.Equal(0u, virtualKey);
    }
}
