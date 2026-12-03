using Bunlay.Core.Characters;
using Bunlay.Core.Engine;

namespace Bunlay.Core.Tests;

public sealed class PetEngineTests
{
    private static CharacterManifest Manifest(double walkWeight = 0.3) => new(
        1, "fixture", 8, 8,
        new Dictionary<string, AnimationSpec>
        {
            ["idle"] = new("idle.png", 2, 2, true, ["front"]),
            ["walk"] = new("walk.png", 4, 8, true, ["right", "left"]),
        },
        new Dictionary<string, BehaviorSpec> { ["walk"] = new(walkWeight) });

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
