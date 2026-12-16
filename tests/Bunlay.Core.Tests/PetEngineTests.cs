using Bunlay.Core.Characters;
using Bunlay.Core.Engine;

namespace Bunlay.Core.Tests;

public sealed class PetEngineTests
{
    private static CharacterManifest Manifest(double walkWeight = 0.3) => new(
        1, "fixture", 8, 8, 8,
        new Dictionary<string, AnimationSpec>
        {
            ["idle"] = new("idle.png", 2, 2, true, ["front"]),
            ["walk"] = new("walk.png", 4, 8, true, ["right", "left"]),
        },
        new Dictionary<string, BehaviorSpec>
        {
            ["walk"] = new(walkWeight, Speed: 60, MinSeconds: 1.5, MaxSeconds: 4),
        },
        Idle: new IdleSpec(3, 8));

    /// <summary>Returns the scripted values in order, then 0.5.</summary>
    private sealed class ScriptedRandom(params double[] values) : Random
    {
        private readonly Queue<double> _values = new(values);

        public override double NextDouble() =>
            _values.Count > 0 ? _values.Dequeue() : 0.5;
    }

    [Fact]
    public void NewEngine_StartsIdle()
    {
        PetEngine engine = new(Manifest(), new ScriptedRandom(0));

        Assert.Equal("idle", engine.AnimationName);
        Assert.Equal("front", engine.Direction);
        Assert.Equal(0, engine.X);
    }

    [Fact]
    public void IdleEnds_WalkStartsAndMoves()
    {
        // Scripted: idle 3 s, roll picks walk, direction right, walk 1.5 s.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0, 0.9, 0));
        engine.SetBounds(0, 1000);

        engine.Advance(3);

        Assert.Equal("walk", engine.AnimationName);
        Assert.Equal("right", engine.Direction);

        engine.Advance(1);

        Assert.Equal(60, engine.X, 3);
    }

    [Fact]
    public void WalkIntoEdge_TurnsAround()
    {
        // Scripted: idle 3 s, roll picks walk, direction left, walk 3.75 s.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0, 0, 0.9));
        engine.SetBounds(0, 1000);
        engine.SetPosition(100);

        engine.Advance(3);
        Assert.Equal("left", engine.Direction);

        engine.Advance(1);
        Assert.Equal(40, engine.X, 3);

        engine.Advance(1);

        Assert.Equal(0, engine.X, 3);
        Assert.Equal("right", engine.Direction);
        Assert.Equal("walk", engine.AnimationName);
    }

    [Fact]
    public void WalkEnds_ReturnsToIdle()
    {
        // Scripted: idle 3 s, roll picks walk, direction right, walk 1.5 s.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0, 0.9, 0));
        engine.SetBounds(0, 1000);

        engine.Advance(3);
        engine.Advance(1.5);

        Assert.Equal("idle", engine.AnimationName);
        Assert.Equal("front", engine.Direction);
    }

    [Fact]
    public void Hold_StopsActionAndMovement()
    {
        // Scripted: idle 3 s, roll picks walk, direction right, walk 3.75 s.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0, 0.9, 0.9));
        engine.SetBounds(0, 1000);
        engine.Advance(3);
        engine.Advance(1);
        engine.Hold();

        engine.Advance(10);

        Assert.True(engine.Held);
        Assert.Equal("idle", engine.AnimationName);
        Assert.Equal(60, engine.X, 3);
    }

    [Fact]
    public void Release_ResumesLife()
    {
        PetEngine engine = new(Manifest(), new ScriptedRandom(0));
        engine.SetBounds(0, 1000);
        engine.Hold();
        engine.Advance(10);

        engine.Release();

        Assert.False(engine.Held);
        Assert.Equal("idle", engine.AnimationName);

        // The unscripted values are 0.5: idle 5.5 s, then the walk roll wins.
        engine.Advance(5.5);
        Assert.Equal("walk", engine.AnimationName);
    }

    [Fact]
    public void Pause_StopsActionUntilResumed()
    {
        // Scripted: idle 3 s, roll picks walk, direction right, walk 3.75 s.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0, 0.9, 0.9));
        engine.SetBounds(0, 1000);
        engine.Advance(3);
        engine.Paused = true;

        engine.Advance(100);

        Assert.Equal("idle", engine.AnimationName);
        Assert.Equal(0, engine.X, 3);

        // The unscripted values are 0.5: idle 5.5 s, then the walk roll wins.
        engine.Paused = false;
        engine.Advance(5.5);
        Assert.Equal("walk", engine.AnimationName);
    }

    [Fact]
    public void Activity_ShortensIdle()
    {
        // Scripted: idle 3 s at construction, idle 3 s at release.
        PetEngine engine = new(Manifest(), new ScriptedRandom(0, 0));
        engine.SetBounds(0, 1000);
        engine.Activity = 2;
        engine.Release();

        // The scaled idle is 1.5 s; the unscripted roll picks walk.
        engine.Advance(1.5);

        Assert.Equal("walk", engine.AnimationName);
    }

    [Fact]
    public void Activity_RejectsNegativeAndNotANumber()
    {
        PetEngine engine = new(Manifest(), new ScriptedRandom(0));

        Assert.Throws<ArgumentOutOfRangeException>(() => engine.Activity = -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => engine.Activity = double.NaN);
    }

    [Fact]
    public void Activity_Zero_KeepsThePetIdle()
    {
        PetEngine engine = new(Manifest(), new ScriptedRandom(0));
        engine.SetBounds(0, 1000);
        engine.Activity = 0;
        engine.Release();

        engine.Advance(1000);

        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void StationaryBehavior_PlaysInPlaceThenEndsInIdle()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["loaf"] = new("loaf.png", 2, 2, true, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["loaf"] = new(1, Speed: 0, MinSeconds: 2, MaxSeconds: 2),
            },
        };
        // Scripted: idle 3 s; the roll picks loaf; loaf is a fixed 2 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0));
        engine.SetBounds(0, 1000);

        engine.Advance(3);
        Assert.Equal("loaf", engine.AnimationName);
        Assert.Equal("front", engine.Direction);

        engine.Advance(1);
        Assert.Equal(0, engine.X, 3);

        engine.Advance(1);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void MovingBehavior_UsesTheManifestSpeed()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["run"] = new("run.png", 4, 12, true, ["right", "left"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["run"] = new(1, Speed: 140, MinSeconds: 1.5, MaxSeconds: 4),
            },
        };
        // Scripted: idle 3 s; the roll picks run; direction right; run 3.75 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0.9, 0.9));
        engine.SetBounds(0, 1000);

        engine.Advance(3);
        Assert.Equal("run", engine.AnimationName);

        engine.Advance(1);
        Assert.Equal(140, engine.X, 3);
    }

    [Fact]
    public void BehaviorWithThen_SwitchesWhenTheFirstAnimationEnds()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["spread"] = new("spread.png", 2, 2, false, ["front"]),
                ["lay"] = new("lay.png", 2, 2, true, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["spread"] = new(1, Speed: 0, MinSeconds: 5, MaxSeconds: 5, Then: "lay"),
            },
        };
        // Scripted: idle 3 s; the roll picks spread; spread is a fixed 5 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0));

        engine.Advance(3);
        Assert.Equal("spread", engine.AnimationName);

        // The 2-frame, 2 fps spread animation ends after 1 s.
        engine.Advance(1);
        Assert.Equal("lay", engine.AnimationName);

        engine.Advance(4);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void IdleAfterWalk_KeepsTheFacing()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front", "right", "left"]),
                ["walk"] = new("walk.png", 4, 8, true, ["right", "left"]),
            },
        };
        // Scripted: idle 3 s; the roll picks walk; direction left; walk 1.5 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0, 0));
        engine.SetBounds(0, 1000);
        engine.SetPosition(500);

        engine.Advance(3);
        Assert.Equal("left", engine.Direction);

        engine.Advance(1.5);

        Assert.Equal("idle", engine.AnimationName);
        Assert.Equal("left", engine.Direction);
    }

    [Fact]
    public void StationaryBehavior_PicksARandomRow()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["loaf"] = new("loaf.png", 2, 2, true, ["front", "left"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["loaf"] = new(1, Speed: 0, MinSeconds: 2, MaxSeconds: 2),
            },
        };
        // Scripted: idle 3 s; the roll picks loaf; the row roll picks index 1.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0.9));

        engine.Advance(3);

        Assert.Equal("loaf", engine.AnimationName);
        Assert.Equal("left", engine.Direction);
    }

    [Fact]
    public void Fidget_InterruptsIdleThenReturns()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["twitch"] = new("twitch.png", 2, 2, false, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>(),
            Fidgets = new Dictionary<string, FidgetSpec>
            {
                ["twitch"] = new(2, 2, ["idle"]),
            },
        };
        // Scripted: the twitch timer is a fixed 2 s; idle 3 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0));

        engine.Advance(2);
        Assert.Equal("twitch", engine.AnimationName);
        Assert.Equal("front", engine.Direction);

        // The 2-frame, 2 fps twitch ends after 1 s.
        engine.Advance(1);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void FidgetEnd_RestartsTheOtherExpiredTimers()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["twitch"] = new("twitch.png", 2, 2, false, ["front"]),
                ["blink"] = new("blink.png", 2, 2, false, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>(),
            Fidgets = new Dictionary<string, FidgetSpec>
            {
                ["twitch"] = new(2, 20, ["idle"]),
                ["blink"] = new(2.5, 25, ["idle"]),
            },
        };
        // Scripted: the twitch timer rolls 2 s, the blink timer 2.5 s,
        // idle 3 s. At 3 s both timers are expired; the twitch is more
        // overdue and wins.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0));

        engine.Advance(3);
        Assert.Equal("twitch", engine.AnimationName);

        // The 2-frame, 2 fps twitch ends after 1 s. The expired blink
        // timer restarts to an unscripted 13.75 s instead of firing.
        engine.Advance(1);
        Assert.Equal("idle", engine.AnimationName);

        engine.Advance(0.2);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void Fidget_SkipsAnUnsupportedFacing()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["twitch"] = new("twitch.png", 2, 2, false, ["left"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>(),
            Fidgets = new Dictionary<string, FidgetSpec>
            {
                ["twitch"] = new(2, 2, ["idle"]),
            },
        };
        // Scripted: the twitch timer is a fixed 2 s; idle 3 s. The pet
        // faces front, and the twitch has no front row.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0));

        engine.Advance(2);

        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void Fidget_InterruptsAListedBehaviorThenResumesIt()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["loaf"] = new("loaf.png", 2, 2, true, ["front"]),
                ["blink"] = new("blink.png", 2, 2, false, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["loaf"] = new(1, Speed: 0, MinSeconds: 10, MaxSeconds: 10),
            },
            Fidgets = new Dictionary<string, FidgetSpec>
            {
                ["blink"] = new(4, 40, ["loaf"]),
            },
        };
        // Scripted: the first blink timer rolls 4 s; idle 3 s; the roll
        // picks loaf. The timer resets to an unscripted 22 s.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0));

        engine.Advance(3);
        Assert.Equal("loaf", engine.AnimationName);

        // The blink timer expires 1 s into the loaf.
        engine.Advance(1);
        Assert.Equal("blink", engine.AnimationName);

        // The 2-frame, 2 fps blink ends after 1 s, and the loaf resumes.
        engine.Advance(1);
        Assert.Equal("loaf", engine.AnimationName);

        // The 10 s loaf duration ran through the blink.
        engine.Advance(8);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void State_HoldsTheBehaviorThroughAFidget()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["loaf"] = new("loaf.png", 2, 2, true, ["front"]),
                ["blink"] = new("blink.png", 2, 2, false, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["loaf"] = new(1, Speed: 0, MinSeconds: 10, MaxSeconds: 10),
            },
            Fidgets = new Dictionary<string, FidgetSpec>
            {
                ["blink"] = new(4, 40, ["loaf"]),
            },
        };
        // Scripted: the blink timer rolls 4 s; idle 3 s; the roll picks loaf.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0));

        Assert.Equal("idle", engine.State);

        engine.Advance(3);
        Assert.Equal("loaf", engine.State);

        // The blink fires 1 s into the loaf. The state stays loaf.
        engine.Advance(1);
        Assert.Equal("blink", engine.AnimationName);
        Assert.Equal("loaf", engine.State);

        // The 2-frame, 2 fps blink ends after 1 s. The state stays loaf.
        engine.Advance(1);
        Assert.Equal("loaf", engine.State);

        // The 10 s loaf ends, and the state returns to idle.
        engine.Advance(8);
        Assert.Equal("idle", engine.State);
    }

    [Fact]
    public void NonLoopingBehavior_EndsWithItsClip()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["stretch"] = new("stretch.png", 2, 2, false, ["front"]),
            },
            Behaviors = new Dictionary<string, BehaviorSpec>
            {
                ["stretch"] = new(1, Speed: 0, MinSeconds: 5, MaxSeconds: 5),
            },
        };
        // Scripted: idle 3 s; the roll picks stretch.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0));

        engine.Advance(3);
        Assert.Equal("stretch", engine.AnimationName);

        // The 2-frame, 2 fps stretch ends after 1 s, before the 5 s hold.
        engine.Advance(1);
        Assert.Equal("idle", engine.AnimationName);
    }

    [Fact]
    public void MirroredSide_FacesTheGeneratedDirection()
    {
        CharacterManifest manifest = Manifest() with
        {
            Animations = new Dictionary<string, AnimationSpec>
            {
                ["idle"] = new("idle.png", 2, 2, true, ["front"]),
                ["walk"] = new("walk.png", 4, 8, true, ["left"], "right"),
            },
        };
        // Scripted: idle 3 s; the roll picks walk; the side roll picks right.
        PetEngine engine = new(manifest, new ScriptedRandom(0, 0, 0.9));
        engine.SetBounds(0, 1000);

        engine.Advance(3);

        Assert.Equal("walk", engine.AnimationName);
        Assert.Equal("right", engine.Direction);
    }

    [Fact]
    public void NoBehaviors_StaysIdle()
    {
        CharacterManifest manifest = Manifest() with
        {
            Behaviors = new Dictionary<string, BehaviorSpec>(),
        };
        PetEngine engine = new(manifest, new ScriptedRandom(0));

        engine.Advance(3);

        Assert.Equal("idle", engine.AnimationName);
    }
}
