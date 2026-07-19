using System.Globalization;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Tests.Localization;

public sealed class SupportedLanguageResolverTests
{
    private readonly SupportedLanguageResolver _resolver = new();

    [Theory]
    [InlineData("fr-FR", SupportedLanguageResolver.French)]
    [InlineData("fr-CA", SupportedLanguageResolver.French)]
    [InlineData("zh-CN", SupportedLanguageResolver.SimplifiedChinese)]
    [InlineData("zh-SG", SupportedLanguageResolver.SimplifiedChinese)]
    [InlineData("zh-TW", SupportedLanguageResolver.English)]
    [InlineData("en-US", SupportedLanguageResolver.English)]
    [InlineData("de-DE", SupportedLanguageResolver.English)]
    public void ResolvesSupportedLanguageOrFallsBackToEnglish(string culture, string expected)
    {
        Assert.Equal(expected, _resolver.Resolve(CultureInfo.GetCultureInfo(culture)));
    }
}
