using System.Globalization;

namespace Scena.Desktop.Interventions.Hotkeys.Mapping;

public sealed class WindowsShortcutKeyMapper : IShortcutKeyMapper
{
    private const uint FirstFunctionKey = 0x70;
    private const uint NumpadZero = 0x60;

    private static readonly Dictionary<string, uint> NamedKeys =
        new Dictionary<string, uint>(StringComparer.Ordinal)
        {
            ["BACKSPACE"] = 0x08,
            ["BACK"] = 0x08,
            ["TAB"] = 0x09,
            ["ENTER"] = 0x0D,
            ["RETURN"] = 0x0D,
            ["ENTRÉE"] = 0x0D,
            ["PAUSE"] = 0x13,
            ["CAPSLOCK"] = 0x14,
            ["ESCAPE"] = 0x1B,
            ["ESC"] = 0x1B,
            ["ÉCHAP"] = 0x1B,
            ["SPACE"] = 0x20,
            ["SPACEBAR"] = 0x20,
            ["ESPACE"] = 0x20,
            ["PAGEUP"] = 0x21,
            ["PGUP"] = 0x21,
            ["PRIOR"] = 0x21,
            ["PAGEDOWN"] = 0x22,
            ["PGDOWN"] = 0x22,
            ["PGDN"] = 0x22,
            ["NEXT"] = 0x22,
            ["END"] = 0x23,
            ["HOME"] = 0x24,
            ["LEFT"] = 0x25,
            ["ARROWLEFT"] = 0x25,
            ["GAUCHE"] = 0x25,
            ["UP"] = 0x26,
            ["ARROWUP"] = 0x26,
            ["HAUT"] = 0x26,
            ["RIGHT"] = 0x27,
            ["ARROWRIGHT"] = 0x27,
            ["DROITE"] = 0x27,
            ["DOWN"] = 0x28,
            ["ARROWDOWN"] = 0x28,
            ["BAS"] = 0x28,
            ["PRINTSCREEN"] = 0x2C,
            ["PRTSC"] = 0x2C,
            ["SNAPSHOT"] = 0x2C,
            ["INSERT"] = 0x2D,
            ["INS"] = 0x2D,
            ["DELETE"] = 0x2E,
            ["DEL"] = 0x2E,
            ["SUPPR"] = 0x2E,
            ["HELP"] = 0x2F,
            ["NUMPADMULTIPLY"] = 0x6A,
            ["MULTIPLY"] = 0x6A,
            ["NUMPADADD"] = 0x6B,
            ["ADD"] = 0x6B,
            ["NUMPADSEPARATOR"] = 0x6C,
            ["SEPARATOR"] = 0x6C,
            ["NUMPADSUBTRACT"] = 0x6D,
            ["SUBTRACT"] = 0x6D,
            ["NUMPADDECIMAL"] = 0x6E,
            ["DECIMAL"] = 0x6E,
            ["NUMPADDIVIDE"] = 0x6F,
            ["DIVIDE"] = 0x6F,
            ["NUMLOCK"] = 0x90,
            ["SCROLLLOCK"] = 0x91,
            ["BROWSERBACK"] = 0xA6,
            ["BROWSERFORWARD"] = 0xA7,
            ["VOLUMEMUTE"] = 0xAD,
            ["VOLUMEDOWN"] = 0xAE,
            ["VOLUMEUP"] = 0xAF,
            ["MEDIANEXT"] = 0xB0,
            ["MEDIAPREVIOUS"] = 0xB1,
            ["MEDIASTOP"] = 0xB2,
            ["MEDIAPLAYPAUSE"] = 0xB3,
            ["SEMICOLON"] = 0xBA,
            ["EQUALS"] = 0xBB,
            ["COMMA"] = 0xBC,
            ["MINUS"] = 0xBD,
            ["PERIOD"] = 0xBE,
            ["SLASH"] = 0xBF,
            ["BACKTICK"] = 0xC0,
            ["OPENBRACKET"] = 0xDB,
            ["BACKSLASH"] = 0xDC,
            ["CLOSEBRACKET"] = 0xDD,
            ["QUOTE"] = 0xDE,
        };

    public bool TryMap(string? key, out uint virtualKey)
    {
        virtualKey = 0;
        if (TryMapPunctuation(key, out virtualKey))
        {
            return true;
        }

        string normalizedKey = Normalize(key);
        if (normalizedKey.Length == 0)
        {
            return false;
        }

        if (normalizedKey.Length == 1 && IsLetterOrDigit(normalizedKey[0]))
        {
            virtualKey = normalizedKey[0];
            return true;
        }

        if (TryMapFunctionKey(normalizedKey, out virtualKey) ||
            TryMapNumpadDigit(normalizedKey, out virtualKey))
        {
            return true;
        }

        return NamedKeys.TryGetValue(normalizedKey, out virtualKey);
    }

    private static bool TryMapPunctuation(string? key, out uint virtualKey)
    {
        virtualKey = key?.Trim() switch
        {
            ";" => 0xBA,
            "=" => 0xBB,
            "," => 0xBC,
            "-" => 0xBD,
            "." => 0xBE,
            "/" => 0xBF,
            "`" => 0xC0,
            "[" => 0xDB,
            "\\" => 0xDC,
            "]" => 0xDD,
            "'" => 0xDE,
            _ => 0,
        };
        return virtualKey != 0;
    }

    private static string Normalize(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        return string.Concat(key.Where(character =>
                !char.IsWhiteSpace(character) && character is not '_' and not '-'))
            .ToUpperInvariant();
    }

    private static bool IsLetterOrDigit(char key) => key is >= 'A' and <= 'Z' or >= '0' and <= '9';

    private static bool TryMapFunctionKey(string key, out uint virtualKey)
    {
        virtualKey = 0;
        if (key.Length < 2 || key[0] != 'F' ||
            !int.TryParse(key.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ||
            number is < 1 or > 24)
        {
            return false;
        }

        virtualKey = FirstFunctionKey + (uint)(number - 1);
        return true;
    }

    private static bool TryMapNumpadDigit(string key, out uint virtualKey)
    {
        virtualKey = 0;
        string digits = key.StartsWith("NUMPAD", StringComparison.Ordinal)
            ? key[6..]
            : key.StartsWith("NUM", StringComparison.Ordinal)
                ? key[3..]
                : string.Empty;

        if (digits.Length != 1 || digits[0] is < '0' or > '9')
        {
            return false;
        }

        virtualKey = NumpadZero + (uint)(digits[0] - '0');
        return true;
    }
}
