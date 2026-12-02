using MishkaHelper.Pages;
using Xunit;

namespace MishkaHelper.Tests;

public class RadialAppPickerTests
{
    [Theory]
    [InlineData("  Acrobat.EXE  ", "Acrobat")]
    [InlineData("launcher.exe.backup", "launcher.exe.backup")]
    [InlineData("  ", "")]
    public void NormalizesOnlyExeSuffix(string value, string expected) =>
        Assert.Equal(expected, RadialPage.ProcessKey(value));

    [Fact]
    public void FindsByPartOfExecutableNameWithoutRequiringExactCase() =>
        Assert.Equal(new[] { "Acrobat.exe", "AcrobatInfo.exe" },
            RadialPage.FilterExeNames(new[] { "Acrobat", "AcrobatInfo", "ChatGPT" }, "CROBAT.exe"));

    [Fact]
    public void ReturnsNoMatchForUnknownExecutable() =>
        Assert.Empty(RadialPage.FilterExeNames(new[] { "Acrobat" }, "notepad"));
}
