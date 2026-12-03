using Bunlay.Core.Animation;
using Bunlay.Core.Characters;

namespace Bunlay.Core.Engine;

/// <summary>Decides what the pet does, and where it stands.</summary>
public sealed class PetEngine
{
    private const double MinIdleSeconds = 3;
    private const double MaxIdleSeconds = 8;

    private readonly CharacterManifest _manifest;
    private readonly Random _random;
    private readonly AnimationPlayer _player;

    private bool _acting;
    private bool _held;
    private bool _paused;
    private double _activity = 1;
    private double _speed;
    private int _moveSign;
    private string? _then;
    private double _remainingSeconds;
    private double _minX;
    private double _maxX = double.MaxValue;

    public PetEngine(CharacterManifest manifest, Random random)
    {
        _manifest = manifest;
        _random = random;
        _player = new AnimationPlayer(
            manifest.Animations[ManifestLoader.RequiredAnimation]);
        StartIdle();
    }

    /// <summary>The animation to show now.</summary>
    public string AnimationName { get; private set; } = ManifestLoader.RequiredAnimation;

    /// <summary>The direction row to show now.</summary>
    public string Direction { get; private set; } = "front";

    /// <summary>The frame to show now.</summary>
    public int FrameIndex => _player.FrameIndex;

    /// <summary>The horizontal position of the pet.</summary>
    public double X { get; private set; }

    /// <summary>True while the pet is held and does not act.</summary>
    public bool Held => _held;

    /// <summary>True while the user paused the pet. A paused pet idles
    /// in place.</summary>
    public bool Paused
    {
        get => _paused;
        set
        {
            if (_paused == value)
            {
                return;
            }
            _paused = value;
            if (value)
            {
                EnterIdle();
            }
            else
            {
                StartIdle();
            }
        }
    }

    /// <summary>How lively the pet is. 1 is normal; a higher value
    /// shortens the rests between actions.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not
    /// above 0.</exception>
    public double Activity
    {
        get => _activity;
        set
        {
            if (double.IsNaN(value) || value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            _activity = value;
        }
    }

    /// <summary>Holds the pet: it idles in place until Release.</summary>
    public void Hold()
    {
        EnterIdle();
        _held = true;
    }

    /// <summary>Releases the held pet into a fresh idle.</summary>
    public void Release()
    {
        _held = false;
        StartIdle();
    }

    /// <summary>Sets the walkable range and keeps the pet inside it.</summary>
    public void SetBounds(double minX, double maxX)
    {
        _minX = minX;
        _maxX = maxX;
        X = Math.Clamp(X, minX, maxX);
    }

    /// <summary>Places the pet inside the walkable range.</summary>
    public void SetPosition(double x) => X = Math.Clamp(x, _minX, _maxX);

    /// <summary>Moves the behavior and the animation forward by the given
    /// time.</summary>
    public void Advance(double seconds)
    {
        _player.Advance(seconds);
        if (_held || _paused)
        {
            return;
        }
        if (_then is not null && _player.Finished)
        {
            PlayThen();
        }
        if (_speed > 0)
        {
            Move(seconds);
        }
        _remainingSeconds -= seconds;
        if (_remainingSeconds <= 0)
        {
            if (_acting)
            {
                StartIdle();
            }
            else
            {
                ChooseBehavior();
            }
        }
    }

    /// <summary>Starts the idle state with a fresh duration.</summary>
    private void StartIdle()
    {
        EnterIdle();
        _remainingSeconds = Range(MinIdleSeconds, MaxIdleSeconds) / _activity;
    }

    /// <summary>Shows the idle animation and stops movement. The facing
    /// stays when the idle animation has a row for it.</summary>
    private void EnterIdle()
    {
        AnimationSpec idle = _manifest.Animations[ManifestLoader.RequiredAnimation];
        _player.Play(idle);
        AnimationName = ManifestLoader.RequiredAnimation;
        Direction = idle.Directions.Contains(Direction)
            ? Direction
            : idle.Directions[0];
        _acting = false;
        _speed = 0;
        _then = null;
    }

    /// <summary>Picks the next behavior by weight.</summary>
    private void ChooseBehavior()
    {
        double total = _manifest.Behaviors.Values.Sum(behavior => behavior.Weight);
        if (total <= 0)
        {
            StartIdle();
            return;
        }
        double roll = _random.NextDouble() * total;
        foreach ((string name, BehaviorSpec behavior) in _manifest.Behaviors)
        {
            roll -= behavior.Weight;
            if (roll < 0)
            {
                if (TryStartBehavior(name, behavior))
                {
                    return;
                }
                break;
            }
        }
        StartIdle();
    }

    /// <summary>Starts a behavior when its animation permits it.</summary>
    /// <returns>True when the behavior starts.</returns>
    private bool TryStartBehavior(string name, BehaviorSpec behavior)
    {
        if (!_manifest.Animations.TryGetValue(name, out AnimationSpec? animation))
        {
            return false;
        }
        if (behavior.Speed > 0)
        {
            bool left = animation.Directions.Contains("left");
            bool right = animation.Directions.Contains("right");
            if (!left && !right)
            {
                return false;
            }
            _moveSign = left && right
                ? (_random.NextDouble() < 0.5 ? -1 : 1)
                : (left ? -1 : 1);
            Direction = _moveSign < 0 ? "left" : "right";
            _speed = behavior.Speed;
        }
        else
        {
            Direction = animation.Directions.Count == 1
                ? animation.Directions[0]
                : animation.Directions[
                    (int)(_random.NextDouble() * animation.Directions.Count)];
            _speed = 0;
        }
        _player.Play(animation);
        AnimationName = name;
        _acting = true;
        _then = behavior.Then;
        _remainingSeconds = Range(behavior.MinSeconds, behavior.MaxSeconds);
        return true;
    }

    /// <summary>Switches to the follow animation. The facing stays when
    /// the animation has a row for it.</summary>
    private void PlayThen()
    {
        AnimationSpec animation = _manifest.Animations[_then!];
        _player.Play(animation);
        AnimationName = _then!;
        Direction = animation.Directions.Contains(Direction)
            ? Direction
            : animation.Directions[0];
        _then = null;
    }

    /// <summary>Moves the pet and turns it at a bound.</summary>
    private void Move(double seconds)
    {
        X += _moveSign * _speed * seconds;
        if (X <= _minX)
        {
            X = _minX;
            Turn(1);
        }
        else if (X >= _maxX)
        {
            X = _maxX;
            Turn(-1);
        }
    }

    /// <summary>Changes the movement direction.</summary>
    private void Turn(int sign)
    {
        string direction = sign < 0 ? "left" : "right";
        if (!_player.Animation.Directions.Contains(direction))
        {
            StartIdle();
            return;
        }
        _moveSign = sign;
        Direction = direction;
    }

    /// <summary>Picks a random duration.</summary>
    /// <returns>A value between min and max.</returns>
    private double Range(double min, double max) =>
        min + _random.NextDouble() * (max - min);
}
