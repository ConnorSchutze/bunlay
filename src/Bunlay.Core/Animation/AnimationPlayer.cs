using Bunlay.Core.Characters;

namespace Bunlay.Core.Animation;

/// <summary>Tracks playback time for 1 animation and selects the frame.</summary>
public sealed class AnimationPlayer
{
    private AnimationSpec _animation;
    private double _elapsedSeconds;

    public AnimationPlayer(AnimationSpec animation)
    {
        _animation = animation;
    }

    public AnimationSpec Animation => _animation;

    /// <summary>Switches to another animation and restarts the time.</summary>
    public void Play(AnimationSpec animation)
    {
        _animation = animation;
        _elapsedSeconds = 0;
    }

    public void Advance(double seconds)
    {
        _elapsedSeconds += seconds;
    }

    /// <summary>The frame to show now. A loop wraps; a 1-shot animation
    /// holds its last frame.</summary>
    public int FrameIndex
    {
        get
        {
            int raw = (int)(_elapsedSeconds * _animation.Fps);
            return _animation.Loop
                ? raw % _animation.Frames
                : Math.Min(raw, _animation.Frames - 1);
        }
    }

    /// <summary>True when a 1-shot animation has shown its last frame
    /// for a full frame duration. A loop is never finished.</summary>
    public bool Finished =>
        !_animation.Loop && _elapsedSeconds * _animation.Fps >= _animation.Frames;
}
