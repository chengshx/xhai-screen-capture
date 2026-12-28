using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture.Tests;

public class AppVersionComparerTests
{
    [Theory]
    [InlineData("0.5.0", 0, 5, 0, 0)]
    [InlineData("0.3.0", 0, 3, 0, 0)]
    [InlineData("0.3", 0, 3, 0, 0)]
    [InlineData("v0.3.0", 0, 3, 0, 0)]
    [InlineData("V1.2.3.4", 1, 2, 3, 4)]
    [InlineData(" 0.4.0 ", 0, 4, 0, 0)]
    [InlineData("0.5.0-beta.1", 0, 5, 0, 0)]
    [InlineData("0.5.0+build7", 0, 5, 0, 0)]
    [InlineData("10.20.30", 10, 20, 30, 0)]
    public void TryParse_ValidVersions(string text, int major, int minor, int build, int revision)
    {
        Assert.True(AppVersionComparer.TryParse(text, out Version version));
        Assert.Equal(new Version(major, minor, build, revision), version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1..2")]
    [InlineData("1.2.3.4.5")]
    [InlineData("1.a")]
    [InlineData("1.-2")]
    [InlineData("v")]
    [InlineData("1. 2.3")]
    [InlineData("999999999999.1")]
    public void TryParse_InvalidVersions_ReturnsFalse(string? text)
    {
        Assert.False(AppVersionComparer.TryParse(text, out _));
    }

    [Theory]
    [InlineData("0.3.0", InstalledRelation.Older)]
    [InlineData("0.4.0", InstalledRelation.Older)]
    [InlineData("0.4.9.9", InstalledRelation.Older)]
    [InlineData("0.5", InstalledRelation.Same)]
    [InlineData("0.5.0", InstalledRelation.Same)]
    [InlineData("0.5.0.0", InstalledRelation.Same)]
    [InlineData("v0.5.0", InstalledRelation.Same)]
    [InlineData("0.5.1", InstalledRelation.Newer)]
    [InlineData("0.6.0", InstalledRelation.Newer)]
    [InlineData("1.0.0", InstalledRelation.Newer)]
    [InlineData("9.9.9", InstalledRelation.Newer)]
    public void Classify_KnownInstalledVersion(string installed, InstalledRelation expected)
    {
        InstalledRelation relation = AppVersionComparer.Classify(installed, "0.5.0", out bool known);

        Assert.True(known);
        Assert.Equal(expected, relation);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    [InlineData("0.x")]
    public void Classify_UnknownInstalledVersion_TreatedAsOlderAndNotKnown(string? installed)
    {
        InstalledRelation relation = AppVersionComparer.Classify(installed, "0.5.0", out bool known);

        Assert.False(known);
        Assert.Equal(InstalledRelation.Older, relation);
    }

    [Fact]
    public void Classify_InvalidNewVersion_Throws()
    {
        Assert.Throws<ArgumentException>(() => AppVersionComparer.Classify("0.3.0", "bad", out _));
        Assert.Throws<ArgumentException>(() => AppVersionComparer.Classify("0.3.0", null, out _));
    }

    [Theory]
    [InlineData(@"F:\xhai-screen-capture\", @"F:\xhai-screen-capture")]
    [InlineData("  \"F:\\xhai-screen-capture\"  ", @"F:\xhai-screen-capture")]
    [InlineData(@"C:\", @"C:\")]
    [InlineData("C:/Program Files/App/", @"C:\Program Files\App")]
    [InlineData(@"F:/xhai-screen-capture///", @"F:\xhai-screen-capture")]
    [InlineData(@"\\server\share\app\", @"\\server\share\app")]
    public void NormalizeDirectoryPath_TrimsQuotesWhitespaceAndTrailingSlashes(string input, string expected)
    {
        Assert.Equal(expected, AppVersionComparer.NormalizeDirectoryPath(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\"\"")]
    public void NormalizeDirectoryPath_EmptyOrQuotesOnly_ReturnsNull(string? input)
    {
        Assert.Null(AppVersionComparer.NormalizeDirectoryPath(input));
    }

    [Theory]
    [InlineData(@"F:\xhai-screen-capture\", @"f:\XHAI-SCREEN-CAPTURE")]
    [InlineData(" \"C:\\Program Files\\App\" ", @"C:/Program Files/App/")]
    public void AreSameDirectory_CaseInsensitiveAndNormalized(string left, string right)
    {
        Assert.True(AppVersionComparer.AreSameDirectory(left, right));
    }

    [Fact]
    public void AreSameDirectory_DifferentOrMissing()
    {
        Assert.False(AppVersionComparer.AreSameDirectory(@"F:\xhai-screen-capture", @"C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture"));
        Assert.False(AppVersionComparer.AreSameDirectory(null, @"F:\xhai-screen-capture"));
        Assert.False(AppVersionComparer.AreSameDirectory(@"F:\xhai-screen-capture", ""));
    }
}
