using Bunlay.Core.Settings;

namespace Bunlay.Core.Tests;

public sealed class SettingDefinitionTests
{
    private static readonly SettingDefinition Definition =
        new(Default: 1, Min: 0.2, Max: 3);

    [Fact]
    public void Sanitize_ValueInsideRange_ReturnsTheValue()
    {
        Assert.Equal(0.5, Definition.Sanitize(0.5));
        Assert.Equal(0.2, Definition.Sanitize(0.2));
        Assert.Equal(3, Definition.Sanitize(3));
    }

    [Fact]
    public void Sanitize_ValueOutsideRange_ReturnsTheDefault()
    {
        Assert.Equal(1, Definition.Sanitize(0.1));
        Assert.Equal(1, Definition.Sanitize(4));
    }

    [Fact]
    public void Sanitize_NotANumber_ReturnsTheDefault()
    {
        Assert.Equal(1, Definition.Sanitize(double.NaN));
    }

    [Fact]
    public void Clamp_ValueOutsideRange_ReturnsTheNearestBound()
    {
        Assert.Equal(0.2, Definition.Clamp(-5));
        Assert.Equal(3, Definition.Clamp(100));
        Assert.Equal(0.5, Definition.Clamp(0.5));
    }

    [Fact]
    public void Clamp_NotANumber_ReturnsTheDefault()
    {
        Assert.Equal(1, Definition.Clamp(double.NaN));
    }
}
