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

    /// <summary>The animation that plays now.</summary>
    public AnimationSpec Animation => _animation;

    /// <summary>Switches to another animation and restarts the time.</summary>
    public void Play(AnimationSpec animation)
    {
        _animation = animation;
        _elapsedSeconds = 0;
    }

    /// <summary>Moves the playback forward by the given time.</summary>
    public void Advance(double seconds)
    {
        _elapsedSeconds += seconds;
    }

    /// <summary>The frame to show now.</summary>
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

    /// <summary>True when an animation that does not loop is complete.</summary>
    public bool Finished =>
        !_animation.Loop && _elapsedSeconds * _animation.Fps >= _animation.Frames;
}
