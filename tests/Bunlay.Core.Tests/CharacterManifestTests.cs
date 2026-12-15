using Bunlay.Core.Characters;

namespace Bunlay.Core.Tests;

public sealed class CharacterManifestTests
{
    private static CharacterManifest Manifest(int displaySize) => new(
        1, "fixture", 32, 32, displaySize,
        new Dictionary<string, AnimationSpec>(),
        new Dictionary<string, BehaviorSpec>());

    [Theory]
    [InlineData(128, 1, true)]
    [InlineData(128, 1.25, true)]
    [InlineData(128, 0.25, true)]
    [InlineData(142, 1, false)]
    [InlineData(128, 1.1, false)]
    [InlineData(128, 0.125, false)]
    [InlineData(128, 0, false)]
    public void RendersClean_RequiresAWholePixelSize(
        int displaySize, double scale, bool clean)
    {
        Assert.Equal(clean, Manifest(displaySize).RendersClean(scale));
    }
}
