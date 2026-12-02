using Bunlay.Core.Animation;
using Bunlay.Core.Characters;

namespace Bunlay.Core.Tests;

public sealed class AnimationPlayerTests
{
    private static AnimationSpec Spec(int frames, double fps, bool loop) =>
        new("sheet.png", frames, fps, loop, ["front"]);

    [Fact]
    public void FrameIndex_LoopingAnimation_WrapsAround()
    {
        AnimationPlayer player = new(Spec(frames: 2, fps: 2, loop: true));

        Assert.Equal(0, player.FrameIndex);
        player.Advance(0.5);
        Assert.Equal(1, player.FrameIndex);
        player.Advance(0.5);
        Assert.Equal(0, player.FrameIndex);
        Assert.False(player.Finished);
    }

    [Fact]
    public void FrameIndex_OneShotAnimation_HoldsLastFrameAndFinishes()
    {
        AnimationPlayer player = new(Spec(frames: 3, fps: 1, loop: false));

        player.Advance(0.5);
        Assert.Equal(0, player.FrameIndex);
        Assert.False(player.Finished);
        player.Advance(9.5);
        Assert.Equal(2, player.FrameIndex);
        Assert.True(player.Finished);
    }

    [Fact]
    public void Play_SwitchesAnimationAndRestartsTime()
    {
        AnimationPlayer player = new(Spec(frames: 2, fps: 2, loop: true));
        player.Advance(0.5);
        Assert.Equal(1, player.FrameIndex);

        AnimationSpec walk = Spec(frames: 4, fps: 8, loop: true);
        player.Play(walk);

        Assert.Same(walk, player.Animation);
        Assert.Equal(0, player.FrameIndex);
    }
}
