using System.Buffers.Binary;
using Bunlay.Core.Characters;

namespace Bunlay.Core.Tests;

public sealed class ManifestLoaderTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "bunlay-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A locked temp folder is not a test failure.
        }
    }

    [Fact]
    public void Load_ValidCharacter_ReturnsAllValues()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "displaySize": 100,
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 2, "fps": 2,
                          "loop": true, "directions": ["front"] },
                "walk": { "sheet": "sprites/walk.png", "frames": 4, "fps": 8,
                          "directions": ["right", "left"] }
              },
              "behaviors": {
                "walk": { "weight": 0.3, "speed": 60,
                          "minSeconds": 2, "maxSeconds": 5 }
              }
            }
            """,
            ("sprites/idle.png", 16, 8),
            ("sprites/walk.png", 32, 16));

        CharacterManifest manifest = ManifestLoader.Load(dir);

        Assert.Equal("fixture", manifest.Name);
        Assert.Equal(8, manifest.FrameWidth);
        Assert.Equal(8, manifest.FrameHeight);
        Assert.Equal(100, manifest.DisplaySize);
        Assert.Equal(2, manifest.Animations.Count);
        AnimationSpec walk = manifest.Animations["walk"];
        Assert.Equal(4, walk.Frames);
        Assert.Equal(8, walk.Fps);
        Assert.True(walk.Loop);
        Assert.Equal(["right", "left"], walk.Directions);
        Assert.Null(walk.MirroredDirection);
        Assert.True(Path.IsPathRooted(walk.Sheet));
        BehaviorSpec behavior = manifest.Behaviors["walk"];
        Assert.Equal(0.3, behavior.Weight);
        Assert.Equal(60, behavior.Speed);
        Assert.Equal(2, behavior.MinSeconds);
        Assert.Equal(5, behavior.MaxSeconds);
    }

    [Fact]
    public void Load_OmittedBehaviorFields_UseDefaults()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "loaf": { "sheet": "sprites/loaf.png", "frames": 1, "fps": 1 }
              },
              "behaviors": { "loaf": { "weight": 1 } }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/loaf.png", 8, 8));

        BehaviorSpec behavior = ManifestLoader.Load(dir).Behaviors["loaf"];

        Assert.Equal(0, behavior.Speed);
        Assert.Equal(ManifestLoader.DefaultMinSeconds, behavior.MinSeconds);
        Assert.Equal(ManifestLoader.DefaultMaxSeconds, behavior.MaxSeconds);
    }

    [Fact]
    public void Load_BehaviorWithoutAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              },
              "behaviors": { "walk": { "weight": 1 } }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("no animation has this name", error.Message);
    }

    [Fact]
    public void Load_MovingBehaviorWithoutSideDirection_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "walk": { "sheet": "sprites/walk.png", "frames": 1, "fps": 1 }
              },
              "behaviors": { "walk": { "weight": 1, "speed": 60 } }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/walk.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("a moving behavior needs", error.Message);
    }

    [Fact]
    public void Load_ThenWithUnknownAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "spread": { "sheet": "sprites/spread.png", "frames": 2, "fps": 2,
                            "loop": false }
              },
              "behaviors": { "spread": { "weight": 1, "then": "lay" } }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/spread.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("then names the unknown animation \"lay\"", error.Message);
    }

    [Fact]
    public void Load_ThenOnLoopingAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "spread": { "sheet": "sprites/spread.png", "frames": 2, "fps": 2 }
              },
              "behaviors": { "spread": { "weight": 1, "then": "idle" } }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/spread.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("then requires a non-looping animation", error.Message);
    }

    [Fact]
    public void Load_MaxSecondsBelowMinSeconds_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              },
              "behaviors": {
                "idle": { "weight": 1, "minSeconds": 5, "maxSeconds": 2 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("maxSeconds must not be less than minSeconds", error.Message);
    }

    [Fact]
    public void Load_OmittedLoopAndDirections_UseDefaults()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        CharacterManifest manifest = ManifestLoader.Load(dir);
        AnimationSpec idle = manifest.Animations["idle"];

        Assert.True(idle.Loop);
        Assert.Equal(["front"], idle.Directions);
        Assert.Equal(8, manifest.DisplaySize);
        Assert.Equal(ManifestLoader.DefaultMinSeconds, manifest.Idle!.MinSeconds);
        Assert.Equal(ManifestLoader.DefaultMaxSeconds, manifest.Idle.MaxSeconds);
    }

    [Fact]
    public void Load_OneDrawnSide_SetsTheMirroredDirection()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "walk": { "sheet": "sprites/walk.png", "frames": 2, "fps": 8,
                          "directions": ["left"] }
              },
              "behaviors": {
                "walk": { "weight": 1, "speed": 60 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/walk.png", 16, 8));

        CharacterManifest manifest = ManifestLoader.Load(dir);
        AnimationSpec walk = manifest.Animations["walk"];

        Assert.Equal("right", walk.MirroredDirection);
        Assert.True(walk.Supports("right"));
        Assert.Equal(["left", "right"], walk.AllDirections);
        Assert.Null(manifest.Animations["idle"].MirroredDirection);
    }

    [Fact]
    public void Load_FidgetsAndIdleTiming_ReturnsTheValues()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "twitch": { "sheet": "sprites/twitch.png", "frames": 2, "fps": 4,
                            "loop": false }
              },
              "behaviors": {
                "idle": { "minSeconds": 10, "maxSeconds": 30 }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4, "behaviors": ["idle"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/twitch.png", 16, 8));

        CharacterManifest manifest = ManifestLoader.Load(dir);

        FidgetSpec twitch = manifest.Fidgets!["twitch"];
        Assert.Equal(2, twitch.MinSeconds);
        Assert.Equal(4, twitch.MaxSeconds);
        Assert.Equal(["idle"], twitch.Behaviors);
        Assert.Equal(10, manifest.Idle!.MinSeconds);
        Assert.Equal(30, manifest.Idle.MaxSeconds);
        Assert.False(manifest.Behaviors.ContainsKey("idle"));
    }

    [Fact]
    public void Load_IdleBehaviorWithWeight_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              },
              "behaviors": {
                "idle": { "weight": 1 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("only minSeconds and maxSeconds apply", error.Message);
    }

    [Fact]
    public void Load_FidgetWithoutBehaviors_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "twitch": { "sheet": "sprites/twitch.png", "frames": 2, "fps": 4,
                            "loop": false }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/twitch.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("must name at least 1 behavior", error.Message);
    }

    [Fact]
    public void Load_FidgetWithUnknownBehavior_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "twitch": { "sheet": "sprites/twitch.png", "frames": 2, "fps": 4,
                            "loop": false }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4, "behaviors": ["loaf"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/twitch.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("unknown behavior \"loaf\"", error.Message);
    }

    [Fact]
    public void Load_FidgetOnLoopingAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "twitch": { "sheet": "sprites/twitch.png", "frames": 2, "fps": 4 }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4, "behaviors": ["idle"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/twitch.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("must not loop", error.Message);
    }

    [Fact]
    public void Load_FidgetWithoutAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4, "behaviors": ["idle"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("no animation has this name", error.Message);
    }

    [Fact]
    public void Load_FidgetNameAlsoBehavior_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 },
                "twitch": { "sheet": "sprites/twitch.png", "frames": 2, "fps": 4,
                            "loop": false }
              },
              "behaviors": {
                "twitch": { "weight": 1 }
              },
              "fidgets": {
                "twitch": { "minSeconds": 2, "maxSeconds": 4, "behaviors": ["idle"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8),
            ("sprites/twitch.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("also a behavior", error.Message);
    }

    [Fact]
    public void Load_DisplaySizeBelowOne_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "displaySize": 0,
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("displaySize must be 1 or greater", error.Message);
    }

    [Fact]
    public void Load_MissingManifest_Throws()
    {
        Directory.CreateDirectory(_root);

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(_root));

        Assert.Contains("manifest.json is absent", error.Message);
    }

    [Fact]
    public void Load_UnsupportedFormatVersion_Throws()
    {
        string dir = CreateCharacter(
            """{ "formatVersion": 2, "name": "fixture", "frameSize": [8, 8] }""");

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("formatVersion is 2", error.Message);
    }

    [Fact]
    public void Load_MissingIdleAnimation_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "walk": { "sheet": "sprites/walk.png", "frames": 1, "fps": 1 }
              }
            }
            """,
            ("sprites/walk.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("\"idle\" is absent", error.Message);
    }

    [Fact]
    public void Load_WrongSheetSize_ThrowsWithBothSizes()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 4, "fps": 2 }
              }
            }
            """,
            ("sprites/idle.png", 16, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("16x8", error.Message);
        Assert.Contains("32x8", error.Message);
    }

    [Fact]
    public void Load_UnknownDirection_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1,
                          "directions": ["up"] }
              }
            }
            """,
            ("sprites/idle.png", 8, 8));

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("\"up\" is unknown", error.Message);
    }

    [Fact]
    public void Load_SheetOutsideCharacterFolder_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "../escape.png", "frames": 1, "fps": 1 }
              }
            }
            """);
        TestPng.Write(Path.Combine(_root, "escape.png"), 8, 8);

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("outside the character folder", error.Message);
    }

    [Fact]
    public void Load_NotAPngSheet_Throws()
    {
        string dir = CreateCharacter(
            """
            {
              "formatVersion": 1,
              "name": "fixture",
              "frameSize": [8, 8],
              "animations": {
                "idle": { "sheet": "sprites/idle.png", "frames": 1, "fps": 1 }
              }
            }
            """);
        string fake = Path.Combine(dir, "sprites", "idle.png");
        Directory.CreateDirectory(Path.GetDirectoryName(fake)!);
        File.WriteAllText(fake, "this is not a png, and it is long enough to pass the length check");

        ManifestException error = Assert.Throws<ManifestException>(
            () => ManifestLoader.Load(dir));

        Assert.Contains("is not a PNG file", error.Message);
    }

    private string CreateCharacter(
        string manifestJson, params (string RelativePath, int Width, int Height)[] sheets)
    {
        string dir = Path.Combine(_root, "character");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "manifest.json"), manifestJson);
        foreach ((string relativePath, int width, int height) in sheets)
        {
            string path = Path.Combine(dir, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            TestPng.Write(path, width, height);
        }
        return dir;
    }
}

/// <summary>Writes a minimal PNG: the signature and 1 IHDR chunk.</summary>
internal static class TestPng
{
    public static void Write(string path, int width, int height)
    {
        byte[] bytes = new byte[33];
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        signature.CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(8), 13);
        "IHDR"u8.CopyTo(bytes.AsSpan(12));
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), height);
        bytes[24] = 8;  // bit depth
        bytes[25] = 6;  // color type: RGBA
        File.WriteAllBytes(path, bytes);
    }
}
